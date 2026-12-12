"""FR #305: .bobiverse/build.yml packs Plan Agent release artifacts only."""
from __future__ import annotations

from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
RECIPE = ROOT / ".bobiverse" / "build.yml"
PACK = ROOT / "scripts" / "Pack-PlanAgentRelease.ps1"
SUITE = ROOT / "scripts" / "Invoke-PlanAgentLauncherBuildSuite.ps1"


def test_fr305_recipe_exists_and_targets_agent_pack_only():
    assert RECIPE.is_file(), "missing .bobiverse/build.yml on main breaks !build catalog row"
    text = RECIPE.read_text(encoding="utf-8-sig")
    assert "machine: flamingo" in text
    assert "Pack-PlanAgentRelease.ps1" in text
    assert "PlanAgent.exe" in text
    assert "PlanAgent.exe.sha256" in text
    assert "PlanAgent.msi" in text
    assert "PlanAgent.msi.sha256" in text
    assert "plan-agent-AGENTS.md" in text
    assert "PlanAgent.MANIFEST.json" in text
    assert "github-prerelease" in text
    assert 'tag: "plan-v{{version}}"' in text
    assert "test_fr305_bobiverse_build_yml.py" in text
    assert "Invoke-PlanAgentLauncherBuildSuite.ps1" in text
    assert "jeeves-{{version}}.msi" not in text
    assert "bob-{{version}}.msi" not in text
    assert "airc-{{version}}.msi" not in text
    assert "JeevesAgent.exe" not in text
    assert "Invoke-BobiverseReleasePack.ps1" not in text
    assert "PriorityAgent.exe" not in text


def test_fr305_pack_and_launcher_suite_scripts_present():
    assert PACK.is_file()
    pack_body = PACK.read_text(encoding="utf-8-sig")
    assert "PlanAgent.csproj" in pack_body
    assert "dotnet publish" in pack_body
    assert "build_plan_agent_msi.py" in pack_body
    assert "plan-agent-AGENTS.md" in pack_body
    assert "305" in pack_body
    assert SUITE.is_file()
    suite_body = SUITE.read_text(encoding="utf-8-sig")
    assert "PlanAgent.Tests" in suite_body
    assert "launcher/PlanAgent.csproj" in suite_body