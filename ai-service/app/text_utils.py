import re
from typing import List


def normalize_text(text: str) -> str:
    """Chuẩn hóa nhẹ văn bản tiếng Việt phục vụ phân tích nhưng không làm mất ngữ nghĩa."""
    if not text:
        return ""
    cleaned = text.replace("\r\n", "\n").replace("\r", "\n")
    cleaned = re.sub(r"[ \t]+", " ", cleaned)
    cleaned = re.sub(r"\n{2,}", "\n", cleaned)
    return cleaned.strip()


def split_sentences(text: str) -> List[str]:
    """
    Tách đoạn đánh giá thành danh sách câu (Module 4: xử lý đánh giá dài nhiều ý).
    Tách theo xuống dòng và dấu kết thúc câu (. ! ? ;), giữ nguyên số thập phân (vd 8.5/10).
    """
    cleaned = normalize_text(text)
    if not cleaned:
        return []

    # Bảo vệ số thập phân hoặc mức giá 100.000
    protected = re.sub(r"(\d)\.(\d)", r"\1<DOT>\2", cleaned)
    # Tách theo xuống dòng hoặc dấu kết thúc câu
    raw_parts = re.split(r"(?:\n+|(?<=[.!?;])\s+)", protected)

    sentences: List[str] = []
    for part in raw_parts:
        s = part.replace("<DOT>", ".").strip(" -•\t\n")
        if len(s) >= 2:
            sentences.append(s)

    if not sentences and cleaned:
        sentences = [cleaned]
    return sentences


def map_vn_msasar_sentiment(score: float) -> str:
    """
    Ánh xạ nhãn cảm xúc từ VN-MSASar v3 (-3..+3) theo đúng kế hoạch:
    < 0 => Negative; == 0 => Neutral; > 0 => Positive.
    """
    if score < 0:
        return "Negative"
    if score > 0:
        return "Positive"
    return "Neutral"
