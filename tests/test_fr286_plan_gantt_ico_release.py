"""FR #286: a plan-v tag release uploads apps/plan_agent/assets/plan-gantt.ico."""
from pathlib import Path

WF = Path(__file__).resolve().parents[1] / ".github" / "workflows" / "build-plan-agent-launcher.yml"


def test_fr286_tag_job_uploads_ico():
    text = WF.read_text(encoding="utf-8")
    assert "release-icon:" in text
    assert "startsWith(github.ref_name, 'plan-v')" in text
    assert "apps/plan_agent/assets/plan-gantt.ico" in text
    assert "gh release upload" in text
