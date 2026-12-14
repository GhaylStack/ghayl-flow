#!/usr/bin/env python3
"""Compare two private flow-snapshot.sql outputs without printing row values or hashes."""
import argparse
import json
from pathlib import Path
import re
import sys

REQUIRED = {("audit", "AuditRecords")} | {
    ("workflows", name) for name in
    ("Definitions", "Requests", "Purchases", "Decisions", "Attachments", "Delegations")
}
POPULATED = REQUIRED - {("workflows", "Attachments"), ("workflows", "Delegations")}


def read_snapshot(path):
    lines = path.read_text(encoding="utf-8").strip().split("\n")
    if lines[0] != "flow-snapshot-v1" or lines[-1] != "flow-snapshot-complete":
        raise ValueError("Incomplete snapshot")
    tables = {}
    for line in lines[1:-1]:
        row = json.loads(line)
        if (not isinstance(row, list) or len(row) != 5 or
                not all(isinstance(s, str) and s for s in row[:2]) or
                type(row[2]) is not int or row[2] < 0 or
                not all(isinstance(s, str) and re.fullmatch("[0-9a-f]{64}", s) for s in row[3:])):
            raise ValueError("Invalid table entry")
        key = tuple(row[:2])
        if key in tables:
            raise ValueError("Duplicate table")
        tables[key] = row[2:]
    if not REQUIRED.issubset(tables):
        raise ValueError("Missing Flow tables")
    return tables


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("restored", type=Path)
    args = parser.parse_args()
    try:
        if args.source.samefile(args.restored):
            raise ValueError("Same file")
        source = read_snapshot(args.source)
        target = read_snapshot(args.restored)
    except (OSError, ValueError):
        print("Use two distinct, complete Flow snapshot files.", file=sys.stderr)
        return 2
    if any(source[key][0] == 0 for key in POPULATED):
        print("The source needs a purchase, a workflow path, decision history and audit records.", file=sys.stderr)
        return 2
    differences = sorted(key for key in source.keys() | target.keys() if source.get(key) != target.get(key))
    if differences:
        for key in differences:
            print("Mismatch in", json.dumps(key), file=sys.stderr)
        return 1
    print(f"Matched {len(source)} tables and {sum(row[0] for row in source.values())} rows.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
