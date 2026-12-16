from typing import List, Literal, Optional
from pydantic import BaseModel, Field

SentimentType = Literal["Negative", "Neutral", "Positive"]
MethodType = Literal["Baseline", "LLM"]
AnalysisStatusType = Literal["Completed", "CompletedEmpty", "Failed"]


class AspectDefinition(BaseModel):
    aspect_code: str
    aspect_name: str
    description: Optional[str] = None


class AnalyzeRequest(BaseModel):
    review_id: Optional[int] = None
    text: str = Field(..., min_length=1)
    method: MethodType = "Baseline"
    allowed_aspects: List[AspectDefinition] = Field(default_factory=list)


class AspectSentimentItem(BaseModel):
    sentence_index: int = 0
    sentence_text: str = ""
    aspect_code: str
    sentiment: SentimentType
    confidence: Optional[float] = None
    evidence_text: Optional[str] = None


class AnalyzeResponse(BaseModel):
    review_id: Optional[int] = None
    method: MethodType
    model_version: str
    prompt_version: Optional[str] = None
    status: AnalysisStatusType
    sentence_count: int = 0
    sentences: List[str] = Field(default_factory=list)
    items: List[AspectSentimentItem] = Field(default_factory=list)
    latency_ms: int = 0
    estimated_cost: Optional[float] = None
    raw_response: Optional[str] = None
    error_message: Optional[str] = None


class BatchAnalyzeRequest(BaseModel):
    method: MethodType = "Baseline"
    allowed_aspects: List[AspectDefinition] = Field(default_factory=list)
    reviews: List[AnalyzeRequest] = Field(default_factory=list)


class BatchAnalyzeResponse(BaseModel):
    total: int
    succeeded: int
    empty_count: int
    failed: int
    results: List[AnalyzeResponse]


class ServiceStatusResponse(BaseModel):
    service: str = "restaurant-ai-service"
    status: str = "ok"
    baseline_ready: bool
    baseline_version: str
    llm_provider: str
    llm_model: str
    llm_api_key_configured: bool
    allow_mock_fallback: bool
    prompt_version: str
