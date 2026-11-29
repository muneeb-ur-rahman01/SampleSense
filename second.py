
import pandas as pd
import os

dataset_folder = "dataset"

files = [
    "hemolysis_index_results.csv",
    "redraw_thresholds.csv",
    "redraw_costs.csv",
    "train.csv",
    "test.csv"
]

for file in files:

    file_path = os.path.join(dataset_folder, file)

    print("\n" + "=" * 80)
    print("FILE:", file)
    print("=" * 80)

    df = pd.read_csv(file_path)

    # Dataset dimensions
    print("\n1. Dataset Shape:")
    print(df.shape)

    # Column names
    print("\n2. Column Names:")
    print(df.columns.tolist())

    # Data types and non-null counts
    print("\n3. Dataset Information:")
    df.info()

    # Missing values
    print("\n4. Missing Values:")
    print(df.isnull().sum())

    # Duplicate records
    print("\n5. Duplicate Rows:")
    print(df.duplicated().sum())

    # Numerical statistics
    print("\n6. Numerical Statistics:")
    print(df.describe())

