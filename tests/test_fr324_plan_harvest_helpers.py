"""FR #324: vendored Plan-seat intake/harvest helpers under scripts/."""
from __future__ import annotations

from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "scripts"
REPORT = SCRIPTS / "Report-BobiverseIntakeIssue.ps1"
HARVEST = SCRIPTS / "Invoke-BobiverseHarvest.ps1"
FALLBACK = ROOT / "docs" / "intake-direct-fallback.md"


def test_fr324_helpers_present_in_repo():
    assert REPORT.is_file()
    assert HARVEST.is_file()
    assert (SCRIPTS / "SOURCE_SHA.txt").is_file()
    assert "bobiverse_source_sha=" in (SCRIPTS / "SOURCE_SHA.txt").read_text(encoding="utf-8")


def test_fr324_scripts_are_ascii():
    for path in (REPORT, HARVEST):
        raw = path.read_bytes()
        try:
            raw.decode("ascii")
        except UnicodeDecodeError as e:
            raise AssertionError(f"{path.name} has non-ASCII at {e.start}") from e


def test_fr324_plan_mcp_product_defaults():
    report = REPORT.read_text(encoding="utf-8")
    harvest = HARVEST.read_text(encoding="utf-8")
    assert "SimonBarnett/(skills-visionary|plan-mcp)" in report
    assert "SimonBarnett/plan-mcp" in harvest
    assert "harvest-skills-visionary" in harvest


def test_fr324_direct_intake_fallback_doc():
    text = FALLBACK.read_text(encoding="utf-8")
    assert "bob.ntsa.uk/bob/v1/intake" in text
    assert "SimonBarnett/plan-mcp" in text
    assert "harvest-skills-visionary" in text


def test_fr324_agents_references_scripts_path():
    agents = (ROOT / "AGENTS.md").read_text(encoding="utf-8")
    assert ".\\scripts\\Report-BobiverseIntakeIssue.ps1" in agents
    assert ".\\scripts\\Invoke-BobiverseHarvest.ps1" in agents