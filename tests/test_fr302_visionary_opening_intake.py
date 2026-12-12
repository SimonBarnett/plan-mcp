# -*- coding: utf-8 -*-
"""FR #302: visionary opening intake is MCP-only, then one card, then typed brief."""
from __future__ import annotations

import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
BUILD = ROOT / "tools" / "build-skill-dag.py"
VISIONARY = ROOT / ".grok" / "skills" / "visionary" / "SKILL.md"
CATALOG = ROOT / "apps" / "mcp-catalog" / "catalog" / "visionary" / "SKILL.md"
LAUNCHER = ROOT / "launcher" / "Program.cs"


def _skill_text(path: Path) -> str:
    raw = path.read_bytes()
    assert not raw.startswith(b"\xef\xbb\xbf"), path
    return raw.decode("utf-8")


def _opening_intake_section(text: str) -> str:
    m = re.search(
        r"### CAST IRON — opening intake.*?(?=\n### |\n## )",
        text,
        re.DOTALL,
    )
    assert m, "missing CAST IRON opening intake section"
    return m.group(0)


def _assert_fr302_opening_rules(text: str, label: str) -> None:
    opening = _opening_intake_section(text)
    low = opening.lower()
    assert "mcp only" in low, label
    assert "load skills only from connected mcp" in low, label
    assert "one card" in low, label
    assert "fr digest" in low, label
    assert "do not suggest repos" in low or "do not suggest repo" in low, label
    assert "suggest repos only" in low or "suggest existing" in low, label
    assert "no further multiple-choice cards until that brief" in low, label
    # Fail when the skill regresses to three intake cards before the brief.
    assert "three card" not in low, label
    assert "3 card" not in low, label
    assert "shape" not in low.split("one card", 1)[0], label


def test_fr302_visionary_skill_opening_intake():
    _assert_fr302_opening_rules(_skill_text(VISIONARY), "visionary SKILL")


def test_fr302_catalog_mirror_matches_and_opening_intake():
    src = VISIONARY.read_bytes()
    dst = CATALOG.read_bytes()
    assert src == dst
    _assert_fr302_opening_rules(_skill_text(CATALOG), "catalog visionary")


def test_fr302_build_skill_dag_check():
    proc = subprocess.run(
        [sys.executable, str(BUILD), "--check"],
        cwd=str(ROOT),
        capture_output=True,
        text=True,
        check=False,
    )
    assert proc.returncode == 0, proc.stdout + proc.stderr


def test_fr302_launcher_opening_brief_one_card():
    text = LAUNCHER.read_text(encoding="utf-8")
    assert "OpeningBrief" in text
    m = re.search(r'internal const string OpeningBrief\s*=\s*(.+?);', text, re.DOTALL)
    assert m, "OpeningBrief constant"
    brief = m.group(1)
    assert "ONE multiple-choice card" in brief or "one multiple-choice card" in brief.lower()
    assert "FR digest" in brief or "fr digest" in brief.lower()
    assert "type the brief" in brief.lower() or "type the brief" in brief
    assert "No further cards until" in brief or "no further cards until" in brief.lower()