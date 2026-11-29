#!/usr/bin/env python3
"""Digest linkage gate: fr-digest label, Children table of #N, child Depends-on.

Fail-when (S1): labels include bare digest, Children are prose bullets with no
#N table rows, or a child body does not Depends-on the digest number.
Pass (S2): label fr-digest only, a markdown Children table of #N, each child
Depends-on that digest. Does not call GitHub.
"""
from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path
from typing import Any

_DEPENDS_LINE = re.compile(
    r"(?im)^\s*\*{0,2}Depends-on\*{0,2}:\*{0,2}\s*(.+?)\s*$"
)
_CHILD_ROW = re.compile(r"(?m)^\|\s*#(\d+)\s*\|")
_CHILDREN_HEAD = re.compile(r"(?im)^##\s*Children\s*$")


def _labels(data: dict[str, Any]) -> set[str]:
    raw = data.get("labels") or []
    if isinstance(raw, str):
        raw = [p.strip() for p in raw.split(",") if p.strip()]
    out: set[str] = set()
    for item in raw:
        if isinstance(item, dict):
            name = str(item.get("name") or "").strip().lower()
        else:
            name = str(item).strip().lower()
        if name:
            out.add(name)
    return out


def depends_on_includes(text: str, digest_number: int) -> bool:
    needle = f"#{int(digest_number)}"
    for val in (m.group(1) or "" for m in _DEPENDS_LINE.finditer(text or "")):
        parts = [p.strip() for p in re.split(r"[,;\s]+", val) if p.strip()]
        for part in parts:
            if part == needle or part.endswith(needle):
                return True
    return False


def children_table_numbers(body: str) -> list[int]:
    """Issue numbers from Children-table rows only. Prose bullets do not count."""
    text = body or ""
    head = _CHILDREN_HEAD.search(text)
    block = text[head.end() :] if head else text
    return [int(m.group(1)) for m in _CHILD_ROW.finditer(block)]


def check_stamp(data: dict[str, Any]) -> list[str]:
    errs: list[str] = []
    if not isinstance(data, dict):
        return ["stamp root must be an object"]
    digest = data.get("digest") or {}
    if not isinstance(digest, dict):
        return ["digest must be an object"]
    try:
        digest_number = int(digest.get("number"))
    except (TypeError, ValueError):
        errs.append("digest missing integer number")
        return errs

    labels = _labels(digest)
    if "digest" in labels:
        errs.append("label digest is not valid; use fr-digest only")
    if "fr-digest" not in labels:
        errs.append("label fr-digest is missing")

    body = str(digest.get("body") or "")
    listed = children_table_numbers(body)
    if not listed:
        errs.append(
            "Children table has no #N rows; prose bullets are not a Children table"
        )

    children = data.get("children") or []
    if not children:
        errs.append("no child bodies; each child must Depends-on the digest")
    seen: list[int] = []
    for i, child in enumerate(children):
        if not isinstance(child, dict):
            errs.append(f"child[{i}] must be an object")
            continue
        try:
            num = int(child.get("number"))
        except (TypeError, ValueError):
            errs.append(f"child[{i}] missing integer number")
            continue
        seen.append(num)
        if not depends_on_includes(str(child.get("body") or ""), digest_number):
            errs.append(
                f"child #{num} lacks Depends-on: #{digest_number}"
            )
        if num not in listed:
            errs.append(f"digest Children table missing #{num}")

    for num in listed:
        if num not in seen:
            errs.append(f"Children table lists #{num} with no child body")
    return errs


def load_stamp(path: Path) -> dict[str, Any]:
    text = path.read_text(encoding="utf-8")
    if text.startswith("\ufeff"):
        raise ValueError(f"{path}: UTF-8 BOM")
    data = json.loads(text)
    if not isinstance(data, dict):
        raise ValueError(f"{path}: stamp root must be a JSON object")
    digest = data.get("digest")
    if isinstance(digest, dict) and digest.get("body_file") and not digest.get("body"):
        digest["body"] = (path.parent / str(digest["body_file"])).read_text(encoding="utf-8")
    for child in data.get("children") or []:
        if isinstance(child, dict) and child.get("body_file") and not child.get("body"):
            child["body"] = (path.parent / str(child["body_file"])).read_text(encoding="utf-8")
    return data


def main(argv: list[str] | None = None) -> int:
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("path", nargs="+", help="linkage stamp JSON files")
    args = p.parse_args(argv)
    failed = 0
    for raw in args.path:
        path = Path(raw)
        try:
            data = load_stamp(path)
        except (OSError, ValueError, json.JSONDecodeError) as exc:
            print(f"FAIL {path}: {exc}", file=sys.stderr)
            failed += 1
            continue
        errs = check_stamp(data)
        if errs:
            failed += 1
            for e in errs:
                print(f"FAIL {path}: {e}", file=sys.stderr)
        else:
            print(f"ok {path}")
    return 1 if failed else 0


if __name__ == "__main__":
    raise SystemExit(main())
