from datetime import datetime, timezone
from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware

from .baseline import baseline_analyzer
from .config import settings
from .llm_client import llm_analyzer
from .schemas import (
    AnalyzeRequest,
    AnalyzeResponse,
    BatchAnalyzeRequest,
    BatchAnalyzeResponse,
    ServiceStatusResponse,
)

app = FastAPI(
    title="Restaurant Review AI Service",
    version="1.0.0",
    description="AI Service phân tích khía cạnh và cảm xúc (Baseline ML & LLM/API) cho đồ án quản lý nhà hàng.",
)

app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_methods=["*"],
    allow_headers=["*"],
)


@app.get("/health")
def health():
    return {
        "status": "ok",
        "service": "restaurant-ai-service",
        "baseline_ready": baseline_analyzer.is_ready,
        "baseline_version": baseline_analyzer.version,
        "timestamp_utc": datetime.now(timezone.utc).isoformat(),
    }


@app.get("/status", response_model=ServiceStatusResponse)
def get_status():
    """
    Endpoint phục vụ Module 8 (Cấu hình): chỉ trả về trạng thái kết nối & cấu hình từ biến môi trường,
    tuyệt đối không lộ API key.
    """
    return ServiceStatusResponse(
        baseline_ready=baseline_analyzer.is_ready,
        baseline_version=baseline_analyzer.version,
        llm_provider=settings.LLM_PROVIDER,
        llm_model=settings.active_llm_model,
        llm_api_key_configured=settings.is_llm_api_key_configured,
        allow_mock_fallback=settings.ALLOW_LLM_MOCK_FALLBACK,
        prompt_version=settings.PROMPT_VERSION,
    )


@app.post("/analyze", response_model=AnalyzeResponse)
def analyze_single(req: AnalyzeRequest):
    if req.method == "LLM":
        return llm_analyzer.analyze(
            text=req.text,
            allowed_aspects=req.allowed_aspects,
            review_id=req.review_id,
        )
    return baseline_analyzer.analyze(
        text=req.text,
        allowed_aspects=req.allowed_aspects,
        review_id=req.review_id,
    )


@app.post("/analyze-batch", response_model=BatchAnalyzeResponse)
def analyze_batch(req: BatchAnalyzeRequest):
    results = []
    succeeded = 0
    empty_count = 0
    failed = 0

    for item in req.reviews:
        aspects = item.allowed_aspects or req.allowed_aspects
        method = item.method or req.method
        if method == "LLM":
            res = llm_analyzer.analyze(text=item.text, allowed_aspects=aspects, review_id=item.review_id)
        else:
            res = baseline_analyzer.analyze(text=item.text, allowed_aspects=aspects, review_id=item.review_id)

        results.append(res)
        if res.status == "Completed":
            succeeded += 1
        elif res.status == "CompletedEmpty":
            empty_count += 1
        else:
            failed += 1

    return BatchAnalyzeResponse(
        total=len(results),
        succeeded=succeeded,
        empty_count=empty_count,
        failed=failed,
        results=results,
    )
