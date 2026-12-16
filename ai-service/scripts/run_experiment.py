"""
Script CLI đánh giá mô hình Baseline / LLM trên tập test thực tế của VN-MSASar v3 (restaurant + vi).
Tính đầy đủ chỉ số theo kế hoạch (Mục 2.4):
  - Aspect Detection: Precision, Recall, Micro-F1, Macro-F1, Exact Match
  - Sentiment Classification: Accuracy, Macro-F1, Confusion Matrix (trên cặp câu-khía cạnh khớp hoặc toàn bộ)
  - Hiệu năng vận hành: Avg Latency (ms), Error Rate, Total API Cost
  - Lưu kèm danh sách dự đoán chi tiết từng mẫu (ExperimentPredictions) lên Backend API.

Cách chạy:
  python scripts/run_experiment.py --method Baseline --split test --name "Baseline TF-IDF+LR trên tập test VN-MSASar v3" --post-url http://localhost:5050/api/experiments/import --username admin --password Admin@123
"""
import argparse
import json
from pathlib import Path
from typing import Dict, List

import httpx
import pandas as pd
from sklearn.metrics import accuracy_score, confusion_matrix, f1_score, precision_score, recall_score
from sklearn.preprocessing import MultiLabelBinarizer

import sys
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from app.baseline import DEFAULT_ASPECTS, baseline_analyzer
from app.llm_client import llm_analyzer
from app.schemas import AspectDefinition
from app.text_utils import map_vn_msasar_sentiment


def load_eval_samples(csv_path: Path, split_name: str, exclude_other: bool, limit: int | None):
    df = pd.read_csv(csv_path)
    if "aspect_code" not in df.columns:
        df["aspect_code"] = df["aspect"].astype(str).str.strip().str.upper()
    if "sentiment_label" not in df.columns:
        df["sentiment_label"] = df["sentiment"].apply(lambda v: map_vn_msasar_sentiment(float(v)))

    sub = df[df["split"] == split_name].copy()
    if exclude_other and "source" in sub.columns:
        sub = sub[sub["source"] != "other"].copy()

    samples = []
    for idx, (sentence, grp) in enumerate(sub.groupby("sentence", sort=False), start=1):
        rev_id = str(grp["review_id"].iloc[0])
        true_labels = [
            {"aspect": str(r.aspect_code), "sentiment": str(r.sentiment_label)}
            for r in grp.itertuples()
        ]
        samples.append((f"{rev_id}#S{idx}", str(sentence), true_labels))
        if limit and len(samples) >= limit:
            break
    return samples


def evaluate(csv_path: Path, method: str, name: str, split_name: str, exclude_other: bool, limit: int | None) -> dict:
    samples = load_eval_samples(csv_path, split_name, exclude_other, limit)
    allowed = [AspectDefinition(aspect_code=c, aspect_name=c) for c in DEFAULT_ASPECTS]

    mlb = MultiLabelBinarizer(classes=DEFAULT_ASPECTS)
    mlb.fit([DEFAULT_ASPECTS])

    y_true_aspects = []
    y_pred_aspects = []
    sent_true = []
    sent_pred = []

    latencies = []
    errors = 0
    total_cost = 0.0
    predictions_payload = []
    model_version = ""
    prompt_version = None

    for sample_key, text, true_labels in samples:
        if method == "LLM":
            res = llm_analyzer.analyze(text=text, allowed_aspects=allowed)
        else:
            res = baseline_analyzer.analyze(text=text, allowed_aspects=allowed)

        model_version = res.model_version
        prompt_version = res.prompt_version
        latencies.append(res.latency_ms)
        total_cost += float(res.estimated_cost or 0.0)
        if res.status == "Failed":
            errors += 1

        # Gom dự đoán ở mức câu (loại trùng aspect)
        pred_map: Dict[str, str] = {}
        for it in res.items:
            if it.aspect_code not in pred_map:
                pred_map[it.aspect_code] = it.sentiment
        pred_labels = [{"aspect": a, "sentiment": s} for a, s in pred_map.items()]

        true_asp_set = sorted({x["aspect"] for x in true_labels})
        pred_asp_set = sorted(pred_map.keys())
        y_true_aspects.append(true_asp_set)
        y_pred_aspects.append(pred_asp_set)

        true_map = {x["aspect"]: x["sentiment"] for x in true_labels}
        for asp, t_sent in true_map.items():
            if asp in pred_map:
                sent_true.append(t_sent)
                sent_pred.append(pred_map[asp])

        is_asp_exact = true_asp_set == pred_asp_set
        is_full_exact = sorted(true_map.items()) == sorted(pred_map.items())

        predictions_payload.append(
            {
                "sampleKey": sample_key,
                "reviewText": text,
                "trueLabelsJson": json.dumps(true_labels, ensure_ascii=False),
                "predictedLabelsJson": json.dumps(pred_labels, ensure_ascii=False),
                "isAspectExactMatch": is_asp_exact,
                "isFullExactMatch": is_full_exact,
                "latencyMs": res.latency_ms,
                "errorMessage": res.error_message,
            }
        )

    Y_true = mlb.transform(y_true_aspects)
    Y_pred = mlb.transform(y_pred_aspects)

    asp_precision = float(precision_score(Y_true, Y_pred, average="micro", zero_division=0))
    asp_recall = float(recall_score(Y_true, Y_pred, average="micro", zero_division=0))
    asp_micro_f1 = float(f1_score(Y_true, Y_pred, average="micro", zero_division=0))
    asp_macro_f1 = float(f1_score(Y_true, Y_pred, average="macro", zero_division=0))
    asp_exact = float(sum(1 for p in predictions_payload if p["isAspectExactMatch"]) / max(1, len(predictions_payload)))

    sent_labels_order = ["Negative", "Neutral", "Positive"]
    if sent_true:
        sent_acc = float(accuracy_score(sent_true, sent_pred))
        sent_macro_f1 = float(f1_score(sent_true, sent_pred, labels=sent_labels_order, average="macro", zero_division=0))
        cm = confusion_matrix(sent_true, sent_pred, labels=sent_labels_order).tolist()
    else:
        sent_acc = 0.0
        sent_macro_f1 = 0.0
        cm = [[0, 0, 0], [0, 0, 0], [0, 0, 0]]

    metrics = {
        "aspect": {
            "precision": round(asp_precision, 4),
            "recall": round(asp_recall, 4),
            "microF1": round(asp_micro_f1, 4),
            "macroF1": round(asp_macro_f1, 4),
            "exactMatch": round(asp_exact, 4),
        },
        "sentiment": {
            "accuracy": round(sent_acc, 4),
            "macroF1": round(sent_macro_f1, 4),
            "matchedPairs": len(sent_true),
            "labels": sent_labels_order,
            "confusionMatrix": cm,
        },
    }

    suffix = " (source!=other)" if exclude_other else " (full)"
    return {
        "name": name,
        "method": method,
        "modelVersion": model_version,
        "promptVersion": prompt_version,
        "datasetVersion": f"VN-MSASar-v3-restaurant-vi{suffix}",
        "splitName": split_name,
        "sampleCount": len(samples),
        "parametersJson": json.dumps({"taxonomy": DEFAULT_ASPECTS, "excludeOther": exclude_other}, ensure_ascii=False),
        "metricsJson": json.dumps(metrics, ensure_ascii=False),
        "avgLatencyMs": round(sum(latencies) / max(1, len(latencies)), 2),
        "errorRate": round(errors / max(1, len(samples)), 4),
        "totalApiCost": round(total_cost, 6),
        "notes": f"Đánh giá thực tế từ {csv_path.name} ({len(samples)} câu).",
        "predictions": predictions_payload,
    }


def main() -> None:
    parser = argparse.ArgumentParser(description="Đánh giá mô hình ABSA trên VN-MSASar v3 và lưu lên Backend")
    parser.add_argument("--csv", type=Path, default=Path(r"D:\DA\DATN\ai-service\data\vn_msasar_restaurant_vi.csv"))
    parser.add_argument("--method", choices=["Baseline", "LLM"], default="Baseline")
    parser.add_argument("--split", choices=["validation", "test"], default="test")
    parser.add_argument("--exclude-other", action="store_true", help="Loại nguồn 'other' (tập test tự nhiên)")
    parser.add_argument("--limit", type=int, default=None, help="Giới hạn số câu (dùng khi test LLM tiết kiệm quota)")
    parser.add_argument("--name", type=str, required=True)
    parser.add_argument("--post-url", type=str, default=None)
    parser.add_argument("--username", type=str, default="admin")
    parser.add_argument("--password", type=str, default="Admin@123")
    parser.add_argument("--login-url", type=str, default="http://localhost:5050/api/auth/login")
    parser.add_argument("--out-json", type=Path, default=None)
    args = parser.parse_args()

    payload = evaluate(args.csv, args.method, args.name, args.split, args.exclude_other, args.limit)
    if args.out_json:
        args.out_json.write_text(json.dumps(payload, ensure_ascii=False, indent=2), encoding="utf-8")

    if args.post_url:
        login_resp = httpx.post(args.login_url, json={"username": args.username, "password": args.password}, timeout=15)
        login_resp.raise_for_status()
        token = login_resp.json()["token"]
        resp = httpx.post(args.post_url, json=payload, headers={"Authorization": f"Bearer {token}"}, timeout=60)
        resp.raise_for_status()
        print("POST_BACKEND_OK:", resp.json())

    # In tóm tắt metric
    summary = {k: v for k, v in payload.items() if k != "predictions"}
    summary["savedPredictions"] = len(payload["predictions"])
    print(json.dumps(summary, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
