"""
Script tiền xử lý & khảo sát bộ dữ liệu VN-MSASar v3 (Mục 2.1 Kế hoạch đồ án).
- Đọc 3 file parquet từ D:\DA\DATN\vn_msa_sar_v3\data
- Lọc đúng place_type == 'restaurant' và language == 'vi'
- Ánh xạ sentiment (-3..+3) => Negative (<0), Neutral (=0), Positive (>0)
- Kiểm tra rò rỉ dữ liệu theo review_id giữa train/validation/test
- Xuất file CSV chuẩn hóa & báo cáo JSON khảo sát dataset
"""
import argparse
import json
from pathlib import Path
import pandas as pd

import sys
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
from app.text_utils import map_vn_msasar_sentiment


def main() -> None:
    parser = argparse.ArgumentParser(description="Khảo sát và lọc VN-MSASar v3 (restaurant + vi)")
    parser.add_argument("--dataset-dir", type=Path, default=Path(r"D:\DA\DATN\vn_msa_sar_v3\data"))
    parser.add_argument("--out-csv", type=Path, default=Path(r"D:\DA\DATN\ai-service\data\vn_msasar_restaurant_vi.csv"))
    parser.add_argument("--out-report", type=Path, default=Path(r"D:\DA\DATN\docs\dataset_survey_vn_msasar_v3.json"))
    args = parser.parse_args()

    dfs = []
    for split in ["train", "validation", "test"]:
        df = pd.read_parquet(args.dataset_dir / f"{split}-00000-of-00001.parquet")
        df["split"] = split
        dfs.append(df)

    full = pd.concat(dfs, ignore_index=True)
    sub = full[(full["place_type"] == "restaurant") & (full["language"] == "vi")].copy()
    sub["aspect_code"] = sub["aspect"].astype(str).str.strip().str.upper()
    sub["sentiment_label"] = sub["sentiment"].apply(lambda v: map_vn_msasar_sentiment(float(v)))

    train_ids = set(sub[sub["split"] == "train"]["review_id"])
    val_ids = set(sub[sub["split"] == "validation"]["review_id"])
    test_ids = set(sub[sub["split"] == "test"]["review_id"])

    report = {
        "dataset": "phamluan/vn_msa_sar_v3",
        "filter": {"place_type": "restaurant", "language": "vi"},
        "total_raw_rows": int(len(full)),
        "filtered_rows": int(len(sub)),
        "unique_reviews": int(sub["review_id"].nunique()),
        "unique_sentences": int(sub["sentence"].nunique()),
        "splits": {
            sp: {
                "rows": int(len(sub[sub["split"] == sp])),
                "reviews": int(sub[sub["split"] == sp]["review_id"].nunique()),
                "sentences": int(sub[sub["split"] == sp]["sentence"].nunique()),
            }
            for sp in ["train", "validation", "test"]
        },
        "review_id_overlap": {
            "train_val": len(train_ids & val_ids),
            "train_test": len(train_ids & test_ids),
            "val_test": len(val_ids & test_ids),
        },
        "aspects": {str(k): int(v) for k, v in sub["aspect_code"].value_counts().items()},
        "sentiments": {str(k): int(v) for k, v in sub["sentiment_label"].value_counts().items()},
        "raw_sentiment_scores": {str(k): int(v) for k, v in sub["sentiment"].value_counts().sort_index().items()},
        "sources": {str(k): int(v) for k, v in sub["source"].value_counts().items()},
        "sarcasm": {str(k): int(v) for k, v in sub["sarcasm"].value_counts().items()},
    }

    args.out_csv.parent.mkdir(parents=True, exist_ok=True)
    sub.to_csv(args.out_csv, index=False, encoding="utf-8-sig")

    args.out_report.parent.mkdir(parents=True, exist_ok=True)
    args.out_report.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")

    print(json.dumps(report, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
