import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]  # ml-service/

# ml-service/src for pipeline modules (e.g. `preprocessing.clean_data`), ml-service/ for the FastAPI `app` package.
for path in (ROOT / "src", ROOT):
    if str(path) not in sys.path:
        sys.path.insert(0, str(path))
