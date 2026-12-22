"""Assign queries to dev/validation/test (60/20/20), keeping paraphrase groups together (SN-5)."""

import hashlib
import json
import sys
from collections import Counter, defaultdict
from pathlib import Path

QUERIES_PATH = Path(__file__).resolve().parent.parent / "data/evaluation/queries.json"
TARGETS = {"dev": 60, "validation": 20, "test": 20}
SEED = "sanaa-v1"


def stable_hash(group):
    return hashlib.sha256(f"{SEED}:{group}".encode()).hexdigest()


def assign_splits(queries):
    groups = defaultdict(list)
    for query in queries:
        groups[query["paraphrase_group"]].append(query)

    remaining = dict(TARGETS)
    # Larger groups first, so that single queries fill the last places exactly.
    for name in sorted(groups, key=lambda g: (-len(groups[g]), stable_hash(g))):
        split = max(remaining, key=lambda s: remaining[s] / TARGETS[s])
        for query in groups[name]:
            query["split"] = split
        remaining[split] -= len(groups[name])

    if any(remaining.values()):
        sys.exit(f"ERROR: cannot reach 60/20/20, remaining places: {remaining}")


def main():
    queries = json.loads(QUERIES_PATH.read_text(encoding="utf-8"))
    if any(query["split"] for query in queries):
        sys.exit("STOP: queries already have a split. Nothing was changed.")
    if len(queries) != sum(TARGETS.values()):
        sys.exit(f"ERROR: expected 100 queries, found {len(queries)}")

    assign_splits(queries)
    content = json.dumps(queries, ensure_ascii=False, indent=2) + "\n"
    QUERIES_PATH.write_text(content, encoding="utf-8", newline="\n")
    print(dict(Counter(query["split"] for query in queries)))


if __name__ == "__main__":
    main()
