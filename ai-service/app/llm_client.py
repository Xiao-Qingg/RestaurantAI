import hashlib
import json
import re
import time
from typing import Dict, List, Optional, Tuple

import httpx

from .baseline import baseline_analyzer
from .config import settings
from .schemas import AnalyzeResponse, AspectDefinition, AspectSentimentItem
from .text_utils import split_sentences

VALID_SENTIMENTS = {"Negative", "Neutral", "Positive"}


class LLMAnalyzer:
    """
    Adapter LLM/API hỗ trợ Gemini API, OpenAI-compatible API và Mock fallback.
    - Schema validation nghiêm ngặt: chỉ chấp nhận nhãn trong allowed_aspects và {Negative, Neutral, Positive}.
    - Hỗ trợ tách câu, xử lý kết quả rỗng (CompletedEmpty), retry có giới hạn, cache kết quả và ước lượng chi phí.
    """

    def __init__(self) -> None:
        self._cache: Dict[str, AnalyzeResponse] = {}

    def _build_prompt(self, sentences: List[str], allowed_aspects: List[AspectDefinition]) -> str:
        aspect_lines = "\n".join(
            f"- {a.aspect_code}: {a.aspect_name} ({a.description or ''})"
            for a in allowed_aspects
        )
        sent_lines = "\n".join(f"[{i}] {s}" for i, s in enumerate(sentences))
        return (
            "Bạn là hệ thống phân tích khía cạnh và cảm xúc (ABSA) cho đánh giá nhà hàng tiếng Việt.\n"
            "Chỉ được sử dụng các mã khía cạnh (aspect_code) hợp lệ sau:\n"
            f"{aspect_lines}\n\n"
            "Nhãn cảm xúc (sentiment) CHỈ được chọn trong 3 giá trị: Negative, Neutral, Positive.\n"
            "Nếu một câu hoặc toàn bộ đánh giá không nhắc đến khía cạnh nào trong danh sách, hãy trả về items là mảng rỗng [].\n"
            "KHÔNG tự tạo thêm mã khía cạnh ngoài danh sách.\n\n"
            "Các câu đánh giá cần phân tích:\n"
            f"{sent_lines}\n\n"
            "Hãy trả về DUY NHẤT một đối tượng JSON theo đúng định dạng:\n"
            '{"items": [{"sentence_index": 0, "aspect_code": "FOOD_QUALITY", "sentiment": "Positive", "confidence": 0.92, "evidence_text": "trích đoạn ngắn"}]}'
        )

    def _extract_json(self, raw_text: str) -> dict:
        text = raw_text.strip()
        # Gỡ markdown code fence nếu LLM trả về ```json ... ```
        fenced = re.search(r"```(?:json)?\s*(\{.*?\})\s*```", text, flags=re.DOTALL)
        if fenced:
            text = fenced.group(1)
        else:
            start = text.find("{")
            end = text.rfind("}")
            if start != -1 and end != -1 and end > start:
                text = text[start : end + 1]
        return json.loads(text)

    def _validate_items(
        self,
        parsed: dict,
        sentences: List[str],
        allowed_codes: set,
    ) -> List[AspectSentimentItem]:
        raw_items = parsed.get("items", [])
        if not isinstance(raw_items, list):
            raise ValueError("LLM JSON thiếu mảng 'items' hợp lệ.")

        valid: List[AspectSentimentItem] = []
        seen = set()
        for entry in raw_items:
            if not isinstance(entry, dict):
                continue
            code = str(entry.get("aspect_code", "")).strip()
            sentiment = str(entry.get("sentiment", "")).strip()
            if code not in allowed_codes or sentiment not in VALID_SENTIMENTS:
                # Loại bỏ nhãn ngoài taxonomy theo đúng nguyên tắc kế hoạch
                continue

            s_idx = int(entry.get("sentence_index", 0))
            if s_idx < 0 or s_idx >= len(sentences):
                s_idx = 0

            if (s_idx, code) in seen:
                continue
            seen.add((s_idx, code))

            conf_raw = entry.get("confidence")
            conf = None
            if isinstance(conf_raw, (int, float)):
                conf = round(max(0.0, min(1.0, float(conf_raw))), 4)

            evidence = str(entry.get("evidence_text") or sentences[s_idx])[:240]
            valid.append(
                AspectSentimentItem(
                    sentence_index=s_idx,
                    sentence_text=sentences[s_idx],
                    aspect_code=code,
                    sentiment=sentiment,  # type: ignore[arg-type]
                    confidence=conf,
                    evidence_text=evidence,
                )
            )
        return valid

    def _call_gemini(self, prompt: str) -> Tuple[str, float]:
        url = (
            f"https://generativelanguage.googleapis.com/v1beta/models/"
            f"{settings.GEMINI_MODEL}:generateContent"
        )
        headers = {
            "x-goog-api-key": settings.GEMINI_API_KEY,
            "Content-Type": "application/json",
        }
        payload = {
            "contents": [{"parts": [{"text": prompt}]}],
            "generationConfig": {
                "temperature": 0.1,
                "responseMimeType": "application/json",
            },
        }
        with httpx.Client(timeout=settings.LLM_TIMEOUT_SEC) as client:
            resp = client.post(url, headers=headers, json=payload)
            resp.raise_for_status()
            data = resp.json()

        candidates = data.get("candidates", [])
        if not candidates:
            raise ValueError("Gemini trả về phản hồi rỗng (không có candidates).")
        text = candidates[0]["content"]["parts"][0]["text"]
        # Ước lượng chi phí nhỏ (~$0.0001 / request với Flash)
        usage = data.get("usageMetadata", {})
        tokens = int(usage.get("totalTokenCount", 400))
        est_cost = round(tokens * 0.0000002, 6)
        return text, est_cost

    def _call_openai(self, prompt: str) -> Tuple[str, float]:
        url = f"{settings.OPENAI_BASE_URL}/chat/completions"
        headers = {
            "Authorization": f"Bearer {settings.OPENAI_API_KEY}",
            "Content-Type": "application/json",
        }
        payload = {
            "model": settings.OPENAI_MODEL,
            "temperature": 0.1,
            "response_format": {"type": "json_object"},
            "messages": [
                {"role": "system", "content": "Bạn là chuyên gia phân tích ABSA tiếng Việt, luôn trả JSON hợp lệ."},
                {"role": "user", "content": prompt},
            ],
        }
        with httpx.Client(timeout=settings.LLM_TIMEOUT_SEC) as client:
            resp = client.post(url, headers=headers, json=payload)
            resp.raise_for_status()
            data = resp.json()

        text = data["choices"][0]["message"]["content"]
        usage = data.get("usage", {})
        tokens = int(usage.get("total_tokens", 400))
        est_cost = round(tokens * 0.0000005, 6)
        return text, est_cost

    def _call_mock(self, text: str, allowed_aspects: List[AspectDefinition], review_id: Optional[int]) -> AnalyzeResponse:
        # Chế độ fallback mô phỏng cấu trúc LLM khi chưa cấu hình API key
        base = baseline_analyzer.analyze(text=text, allowed_aspects=allowed_aspects, review_id=review_id)
        items = [
            AspectSentimentItem(
                sentence_index=it.sentence_index,
                sentence_text=it.sentence_text,
                aspect_code=it.aspect_code,
                sentiment=it.sentiment,
                confidence=round(min(0.98, (it.confidence or 0.75) + 0.08), 4),
                evidence_text=it.evidence_text,
            )
            for it in base.items
        ]
        raw = json.dumps(
            {
                "mode": "mock_fallback",
                "note": "Chưa cấu hình API key thực; đang dùng chế độ mô phỏng LLM để kiểm thử luồng.",
                "items": [it.model_dump() for it in items],
            },
            ensure_ascii=False,
        )
        return AnalyzeResponse(
            review_id=review_id,
            method="LLM",
            model_version="llm-mock-fallback-v1",
            prompt_version=settings.PROMPT_VERSION,
            status="Completed" if items else "CompletedEmpty",
            sentence_count=base.sentence_count,
            sentences=base.sentences,
            items=items,
            latency_ms=max(15, base.latency_ms),
            estimated_cost=0.0,
            raw_response=raw,
        )

    def analyze(self, text: str, allowed_aspects: List[AspectDefinition], review_id: Optional[int] = None) -> AnalyzeResponse:
        start = time.perf_counter()
        sentences = split_sentences(text)
        if not sentences:
            return AnalyzeResponse(
                review_id=review_id,
                method="LLM",
                model_version=f"{settings.LLM_PROVIDER}:{settings.active_llm_model}",
                prompt_version=settings.PROMPT_VERSION,
                status="CompletedEmpty",
                sentence_count=0,
                sentences=[],
                items=[],
                latency_ms=int((time.perf_counter() - start) * 1000),
                estimated_cost=0.0,
            )

        # Kiểm tra cấu hình API key
        if settings.LLM_PROVIDER == "mock" or not settings.is_llm_api_key_configured:
            if settings.ALLOW_LLM_MOCK_FALLBACK or settings.LLM_PROVIDER == "mock":
                return self._call_mock(text, allowed_aspects, review_id)
            return AnalyzeResponse(
                review_id=review_id,
                method="LLM",
                model_version=f"{settings.LLM_PROVIDER}:{settings.active_llm_model}",
                prompt_version=settings.PROMPT_VERSION,
                status="Failed",
                sentence_count=len(sentences),
                sentences=sentences,
                items=[],
                latency_ms=int((time.perf_counter() - start) * 1000),
                error_message=f"Chưa cấu hình API key cho nhà cung cấp '{settings.LLM_PROVIDER}' trong biến môi trường.",
            )

        allowed_codes = {a.aspect_code for a in allowed_aspects}
        cache_key = hashlib.sha256(
            f"{settings.LLM_PROVIDER}|{settings.active_llm_model}|{settings.PROMPT_VERSION}|{sorted(allowed_codes)}|{text}".encode("utf-8")
        ).hexdigest()
        if cache_key in self._cache:
            cached = self._cache[cache_key].model_copy(deep=True)
            cached.review_id = review_id
            return cached

        prompt = self._build_prompt(sentences, allowed_aspects)
        last_error: Optional[str] = None
        raw_text: Optional[str] = None
        est_cost = 0.0

        for attempt in range(settings.LLM_MAX_RETRIES + 1):
            try:
                if settings.LLM_PROVIDER == "gemini":
                    raw_text, est_cost = self._call_gemini(prompt)
                elif settings.LLM_PROVIDER == "openai":
                    raw_text, est_cost = self._call_openai(prompt)
                else:
                    raise ValueError(f"LLM_PROVIDER không hỗ trợ: {settings.LLM_PROVIDER}")

                parsed = self._extract_json(raw_text)
                items = self._validate_items(parsed, sentences, allowed_codes)
                result = AnalyzeResponse(
                    review_id=review_id,
                    method="LLM",
                    model_version=f"{settings.LLM_PROVIDER}:{settings.active_llm_model}",
                    prompt_version=settings.PROMPT_VERSION,
                    status="Completed" if items else "CompletedEmpty",
                    sentence_count=len(sentences),
                    sentences=sentences,
                    items=items,
                    latency_ms=int((time.perf_counter() - start) * 1000),
                    estimated_cost=est_cost,
                    raw_response=raw_text,
                )
                self._cache[cache_key] = result
                return result
            except Exception as exc:
                last_error = f"Attempt {attempt + 1}: {exc}"
                if attempt < settings.LLM_MAX_RETRIES:
                    time.sleep(0.8 * (attempt + 1))

        return AnalyzeResponse(
            review_id=review_id,
            method="LLM",
            model_version=f"{settings.LLM_PROVIDER}:{settings.active_llm_model}",
            prompt_version=settings.PROMPT_VERSION,
            status="Failed",
            sentence_count=len(sentences),
            sentences=sentences,
            items=[],
            latency_ms=int((time.perf_counter() - start) * 1000),
            raw_response=raw_text,
            error_message=last_error or "Lỗi không xác định khi gọi LLM API.",
        )


llm_analyzer = LLMAnalyzer()
