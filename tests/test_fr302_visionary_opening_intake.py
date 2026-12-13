"""FR #302: visionary opening intake is MCP-only, then one start card."""
from __future__ import annotations

import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SKILL = ROOT / ".grok" / "skills" / "visionary" / "SKILL.md"
CATALOG = ROOT / "apps" / "mcp-catalog" / "catalog" / "visionary" / "SKILL.md"
BUILD = ROOT / "tools" / "build-skill-dag.py"
WORKFLOW = ROOT / ".github" / "workflows" / "vision-pack.yml"


def _opening_section(text: str) -> str:
    m = re.search(
        r"### CAST IRON — opening intake.*?\n(.*?)(?=\n### |\n## )",
        text,
        re.S,
    )
    assert m, "missing CAST IRON opening intake section"
    return m.group(1)


def test_fr302_visionary_opening_intake_mcp_one_card():
    text = SKILL.read_text(encoding="utf-8")
    opening = _opening_section(text)
    low = opening.lower()

    assert "mcp only" in low or "mcp catalogs" in low
    assert "plan-mcp.ntsa.uk/mcp" in opening
    assert "list_catalog" in opening and "get_skill" in opening
    assert "local clone" in low or "skill.md on disk" in low
    assert "one card" in low
    assert "fr digest" in low
    assert "do not suggest repos" in low or "wait for the operator to type" in low
    assert "no further multiple-choice cards until that brief" in low

    # Old intake asked three cards (intent, new/FR, shape) before the brief.
    assert "project shape" not in low
    assert "in this order" not in low
    assert not re.search(r"^\s*3\.\s+\*\*Project shape", opening, re.M)


def test_fr302_catalog_mirror_matches_grok_skill():
    assert SKILL.read_bytes() == CATALOG.read_bytes()


def test_fr302_build_skill_dag_check_ok():
    proc = subprocess.run(
        [sys.executable, str(BUILD), "--check"],
        cwd=str(ROOT),
        capture_output=True,
        text=True,
        check=False,
    )
    assert proc.returncode == 0, proc.stdout + proc.stderr


def test_fr302_mcp_catalog_dag_job_pins_opening_intake():
    yml = WORKFLOW.read_text(encoding="utf-8")
    assert "mcp-catalog-dag:" in yml
    assert "build-skill-dag.py --check" in yml
    assert "test_fr302_visionary_opening_intake" in yml