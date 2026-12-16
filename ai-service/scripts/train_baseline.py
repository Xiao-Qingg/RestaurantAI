"""
Script CLI huấn luyện mô hình Baseline trên dữ liệu thực VN-MSASar v3 (restaurant + vi).
- Huấn luyện Aspect Detection (TF-IDF + One-vs-Rest Logistic Regression) trên tập train (gom theo sentence)
- Tinh chỉnh ngưỡng aspect_threshold tối ưu trên tập validation (tối đa Micro-F1, KHÔNG chạm tập test)
- Huấn luyện Sentiment Classification (TF-IDF + Logistic Regression) trên tập train cho từng cặp (sentence, aspect)
- Lưu artifact models/baseline_bundle.joblib
"""
import argparse
import json
from pathlib import Path
from typing import List, Tuple

import joblib
import numpy as np
import pandas as pd
from sklearn.feature_extraction.text import TfidfVectorizer
from sklearn.linear_model import LogisticRegression
from sklearn.metrics import accuracy_score, f1_score
from sklearn.multiclass import OneVsRestClassifier
from sklearn.preprocessing import MultiLabelBinarizer

import sys
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from app.baseline import DEFAULT_ASPECTS
from app.text_utils import map_vn_msasar_sentiment


def build_sentence_aspect_dataset(df: pd.DataFrame) -> Tuple[List[str], List[List[str]]]:
    grouped = df.groupby("sentence", sort=False)
    texts = []
    aspects = []
    for sent, grp in grouped:
        texts.append(str(sent))
        aspects.append(sorted(set(grp["aspect_code"].astype(str).tolist())))
    return texts, aspects


def main() -> None:
    parser = argparse.ArgumentParser(description="Huấn luyện Baseline ABSA trên VN-MSASar v3 (restaurant + vi)")
    parser.add_argument("--csv", type=Path, default=Path(r"D:\DA\DATN\ai-service\data\vn_msasar_restaurant_vi.csv"))
    parser.add_argument("--version", type=str, default="baseline-tfidf-lr-vnmsasar-v3.0")
    parser.add_argument("--out-dir", type=Path, default=Path(__file__).resolve().parent.parent / "models")
    args = parser.parse_args()

    df = pd.read_csv(args.csv)
    if "aspect_code" not in df.columns:
        df["aspect_code"] = df["aspect"].astype(str).str.strip().str.upper()
    if "sentiment_label" not in df.columns:
        df["sentiment_label"] = df["sentiment"].apply(lambda v: map_vn_msasar_sentiment(float(v)))

    train_df = df[df["split"] == "train"].copy()
    val_df = df[df["split"] == "validation"].copy()

    # 1. Aspect Detection (multi-label mức câu)
    train_texts, train_aspects = build_sentence_aspect_dataset(train_df)
    val_texts, val_aspects = build_sentence_aspect_dataset(val_df)

    all_aspects = [a for a in DEFAULT_ASPECTS if a in set(df["aspect_code"].unique())]
    mlb = MultiLabelBinarizer(classes=all_aspects)
    Y_train = mlb.fit_transform(train_aspects)
    Y_val = mlb.transform(val_aspects)

    aspect_vec = TfidfVectorizer(ngram_range=(1, 2), min_df=2, max_features=20000, sublinear_tf=True)
    X_train_a = aspect_vec.fit_transform(train_texts)
    X_val_a = aspect_vec.transform(val_texts)

    aspect_clf = OneVsRestClassifier(LogisticRegression(max_iter=1000, C=2.5, class_weight="balanced"))
    aspect_clf.fit(X_train_a, Y_train)

    # Dò ngưỡng tối ưu trên tập validation (tránh rò rỉ tập test)
    val_probs = aspect_clf.predict_proba(X_val_a)
    best_th = 0.50
    best_f1 = -1.0
    for th in np.arange(0.30, 0.76, 0.02):
        Y_val_pred = (val_probs >= th).astype(int)
        score = float(f1_score(Y_val, Y_val_pred, average="micro", zero_division=0))
        if score > best_f1:
            best_f1 = score
            best_th = round(float(th), 2)

    # 2. Sentiment Classification theo từng cặp (aspect_code, sentence)
    train_sent_texts = [f"[{r.aspect_code}] {r.sentence}" for r in train_df.itertuples()]
    train_sent_labels = train_df["sentiment_label"].astype(str).tolist()
    val_sent_texts = [f"[{r.aspect_code}] {r.sentence}" for r in val_df.itertuples()]
    val_sent_labels = val_df["sentiment_label"].astype(str).tolist()

    sent_vec = TfidfVectorizer(ngram_range=(1, 2), min_df=2, max_features=20000, sublinear_tf=True)
    X_train_s = sent_vec.fit_transform(train_sent_texts)
    X_val_s = sent_vec.transform(val_sent_texts)

    sent_clf = LogisticRegression(max_iter=1000, C=2.0, class_weight="balanced")
    sent_clf.fit(X_train_s, train_sent_labels)
    val_sent_pred = sent_clf.predict(X_val_s)
    val_sent_acc = float(accuracy_score(val_sent_labels, val_sent_pred))
    val_sent_f1 = float(f1_score(val_sent_labels, val_sent_pred, average="macro", zero_division=0))

    args.out_dir.mkdir(parents=True, exist_ok=True)
    out_path = args.out_dir / "baseline_bundle.joblib"
    bundle = {
        "model_version": args.version,
        "trained_on_dataset": True,
        "dataset": "phamluan/vn_msa_sar_v3 (restaurant + vi)",
        "aspect_vectorizer": aspect_vec,
        "aspect_classifier": aspect_clf,
        "aspect_mlb": mlb,
        "sentiment_vectorizer": sent_vec,
        "sentiment_classifier": sent_clf,
        "aspect_threshold": best_th,
    }
    joblib.dump(bundle, out_path)

    summary = {
        "model_version": args.version,
        "train_sentences": len(train_texts),
        "train_pairs": len(train_df),
        "val_sentences": len(val_texts),
        "val_pairs": len(val_df),
        "aspects": all_aspects,
        "best_val_threshold": best_th,
        "val_aspect_micro_f1": round(best_f1, 4),
        "val_sentiment_accuracy": round(val_sent_acc, 4),
        "val_sentiment_macro_f1": round(val_sent_f1, 4),
        "artifact": str(out_path),
    }
    print(json.dumps(summary, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
