
import pandas as pd
import os

dataset_folder = "dataset"

files = [
    "hemolysis_index_results.csv",
    "redraw_thresholds.csv",
    "redraw_costs.csv",
    "train.csv",
    "test.csv",
    "sample_submission.csv"
]

for file in files:

    file_path = os.path.join(dataset_folder, file)

    print("\n" + "=" * 70)
    print("FILE NAME:", file)
    print("=" * 70)

    try:
        df = pd.read_csv(file_path)

        print("\nFirst 5 Rows:")
        print(df.head(5).to_string(index=False))

        print("\nDataset Shape:", df.shape)

    except FileNotFoundError:
        print("File not found:", file_path)

    except Exception as e:
        print("Error:", e)
