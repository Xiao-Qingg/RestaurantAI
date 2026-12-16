import json
import time
from pathlib import Path
from typing import Dict, List, Optional, Tuple

import joblib
import numpy as np
from sklearn.feature_extraction.text import TfidfVectorizer
from sklearn.linear_model import LogisticRegression
from sklearn.multiclass import OneVsRestClassifier
from sklearn.preprocessing import MultiLabelBinarizer

from .config import settings
from .schemas import AnalyzeResponse, AspectDefinition, AspectSentimentItem
from .text_utils import split_sentences

# Taxonomy 9 khía cạnh gốc từ VN-MSASar v3 (restaurant + vi)
DEFAULT_ASPECTS = [
    "FOOD",
    "SERVICE",
    "PRICE",
    "OVERALL",
    "AMBIANCE",
    "LOCATION",
    "CLEANLINESS",
    "AMENITIES",
    "ROOM",
]

BOOTSTRAP_SAMPLES: List[Tuple[str, List[Tuple[str, str]]]] = [
    ("Món ăn rất ngon, thịt nướng mềm và đậm đà.", [("FOOD", "Positive")]),
    ("Đồ ăn bị nguội, nêm nếm quá mặn, không ngon chút nào.", [("FOOD", "Negative")]),
    ("Hương vị món ăn bình thường, tạm ổn.", [("FOOD", "Neutral")]),
    ("Nhân viên phục vụ rất nhiệt tình, lễ phép và lên món nhanh.", [("SERVICE", "Positive")]),
    ("Phục vụ quá chậm, gọi đồ chờ hơn 40 phút, thái độ nhân viên khó chịu.", [("SERVICE", "Negative")]),
    ("Giá cả hợp lý, rất đáng tiền so với chất lượng.", [("PRICE", "Positive")]),
    ("Giá quá đắt, bill cao không tương xứng.", [("PRICE", "Negative")]),
    ("Không gian rộng rãi, thoáng mát, trang trí đẹp và ấm cúng.", [("AMBIANCE", "Positive")]),
    ("Quán chật chội, rất ồn ào và nóng bí.", [("AMBIANCE", "Negative")]),
    ("Bàn ghế sạch sẽ, chén đũa gọn gàng, nhà vệ sinh rất sạch.", [("CLEANLINESS", "Positive")]),
    ("Quán bẩn, bàn còn dính dầu mỡ và có mùi khó chịu.", [("CLEANLINESS", "Negative")]),
    ("Vị trí mặt tiền dễ tìm, gần trung tâm.", [("LOCATION", "Positive")]),
    ("Quán nằm trong hẻm sâu rất khó tìm.", [("LOCATION", "Negative")]),
    ("Có bãi gửi xe rộng, wifi mạnh, máy lạnh mát.", [("AMENITIES", "Positive")]),
    ("Phòng riêng yên tĩnh, phù hợp gia đình.", [("ROOM", "Positive")]),
    ("Trải nghiệm tuyệt vời, chắc chắn sẽ quay lại ủng hộ nhà hàng.", [("OVERALL", "Positive")]),
    ("Rất thất vọng, không bao giờ quay lại quán này nữa.", [("OVERALL", "Negative")]),
]


class BaselineAnalyzer:
    """
    Mô hình Baseline theo kế hoạch (Mục 2.2):
    - Aspect Detection: TF-IDF + One-vs-Rest Logistic Regression
    - Sentiment Classification: TF-IDF + Logistic Regression cho từng cặp (câu, khía cạnh)
    """

    def __init__(self, model_dir: Path):
        self.model_dir = model_dir
        self.bundle_path = model_dir / "baseline_bundle.joblib"
        self.bundle: Optional[dict] = None
        self._load_or_bootstrap()

    @property
    def version(self) -> str:
        if self.bundle:
            return str(self.bundle.get("model_version", "baseline-tfidf-lr-v1"))
        return "uninitialized"

    @property
    def is_ready(self) -> bool:
        return self.bundle is not None

    def _load_or_bootstrap(self) -> None:
        self.model_dir.mkdir(parents=True, exist_ok=True)
        if self.bundle_path.exists():
            self.bundle = joblib.load(self.bundle_path)
            return

        self.bundle = self._train_bootstrap()
        joblib.dump(self.bundle, self.bundle_path)

    def _train_bootstrap(self) -> dict:
        texts = [t for t, _ in BOOTSTRAP_SAMPLES]
        aspect_lists = [[a for a, _ in pairs] for _, pairs in BOOTSTRAP_SAMPLES]

        mlb = MultiLabelBinarizer(classes=DEFAULT_ASPECTS)
        Y_aspect = mlb.fit_transform(aspect_lists)

        aspect_vec = TfidfVectorizer(ngram_range=(1, 2), min_df=1, max_features=5000)
        X_aspect = aspect_vec.fit_transform(texts)
        aspect_clf = OneVsRestClassifier(LogisticRegression(max_iter=1000, C=3.0, class_weight="balanced"))
        aspect_clf.fit(X_aspect, Y_aspect)

        sent_texts: List[str] = []
        sent_labels: List[str] = []
        for text, pairs in BOOTSTRAP_SAMPLES:
            for asp, sent in pairs:
                sent_texts.append(f"[{asp}] {text}")
                sent_labels.append(sent)

        sent_vec = TfidfVectorizer(ngram_range=(1, 2), min_df=1, max_features=5000)
        X_sent = sent_vec.fit_transform(sent_texts)
        sent_clf = LogisticRegression(max_iter=1000, C=3.0, class_weight="balanced")
        sent_clf.fit(X_sent, sent_labels)

        return {
            "model_version": "baseline-tfidf-lr-bootstrap-v1.0",
            "trained_on_dataset": False,
            "aspect_vectorizer": aspect_vec,
            "aspect_classifier": aspect_clf,
            "aspect_mlb": mlb,
            "sentiment_vectorizer": sent_vec,
            "sentiment_classifier": sent_clf,
            "aspect_threshold": 0.45,
        }

    def reload(self) -> None:
        if self.bundle_path.exists():
            self.bundle = joblib.load(self.bundle_path)

    def analyze(self, text: str, allowed_aspects: List[AspectDefinition], review_id: Optional[int] = None) -> AnalyzeResponse:
        start = time.perf_counter()
        sentences = split_sentences(text)
        if not sentences:
            return AnalyzeResponse(
                review_id=review_id,
                method="Baseline",
                model_version=self.version,
                status="CompletedEmpty",
                sentence_count=0,
                sentences=[],
                items=[],
                latency_ms=int((time.perf_counter() - start) * 1000),
            )

        allowed_codes = [a.aspect_code.upper() for a in allowed_aspects] if allowed_aspects else list(DEFAULT_ASPECTS)
        allowed_set = set(allowed_codes)

        aspect_vec: TfidfVectorizer = self.bundle["aspect_vectorizer"]
        aspect_clf: OneVsRestClassifier = self.bundle["aspect_classifier"]
        mlb: MultiLabelBinarizer = self.bundle["aspect_mlb"]
        sent_vec: TfidfVectorizer = self.bundle["sentiment_vectorizer"]
        sent_clf: LogisticRegression = self.bundle["sentiment_classifier"]
        threshold: float = float(self.bundle.get("aspect_threshold", 0.50))

        items: List[AspectSentimentItem] = []
        seen_pairs = set()

        for idx, sent in enumerate(sentences):
            X_a = aspect_vec.transform([sent])
            probs = aspect_clf.predict_proba(X_a)[0]
            classes = list(mlb.classes_)

            detected: List[Tuple[str, float]] = []
            for code, prob in zip(classes, probs):
                if code not in allowed_set:
                    continue
                p_val = float(prob)
                if p_val >= threshold:
                    detected.append((code, round(p_val, 4)))

            for code, asp_conf in detected:
                if (idx, code) in seen_pairs:
                    continue
                seen_pairs.add((idx, code))

                X_s = sent_vec.transform([f"[{code}] {sent}"])
                s_probs = sent_clf.predict_proba(X_s)[0]
                best_idx = int(np.argmax(s_probs))
                pred_sentiment = str(sent_clf.classes_[best_idx])
                sent_conf = float(s_probs[best_idx])
                combined_conf = round((asp_conf + sent_conf) / 2.0, 4)

                items.append(
                    AspectSentimentItem(
                        sentence_index=idx,
                        sentence_text=sent,
                        aspect_code=code,
                        sentiment=pred_sentiment,  # type: ignore[arg-type]
                        confidence=combined_conf,
                        evidence_text=sent[:240],
                    )
                )

        latency_ms = int((time.perf_counter() - start) * 1000)
        status = "Completed" if items else "CompletedEmpty"
        raw = json.dumps(
            {
                "sentences": sentences,
                "detected_count": len(items),
                "threshold": threshold,
                "trained_on_dataset": bool(self.bundle.get("trained_on_dataset", False)),
            },
            ensure_ascii=False,
        )

        return AnalyzeResponse(
            review_id=review_id,
            method="Baseline",
            model_version=self.version,
            prompt_version=None,
            status=status,
            sentence_count=len(sentences),
            sentences=sentences,
            items=items,
            latency_ms=latency_ms,
            estimated_cost=0.0,
            raw_response=raw,
        )


baseline_analyzer = BaselineAnalyzer(settings.BASELINE_MODEL_DIR)
