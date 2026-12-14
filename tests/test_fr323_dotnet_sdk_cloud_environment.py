"""FR #323: .NET 8 SDK on Linux cloud / build seats for launcher restore and test."""
from __future__ import annotations

import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ENV = ROOT / ".cursor" / "environment.json"
INSTALL = ROOT / "tools" / "install-dotnet-sdk.sh"
VERIFY = ROOT / "tools" / "verify-dotnet-launcher.sh"
GLOBAL_JSON = ROOT / "global.json"
WF = ROOT / ".github" / "workflows" / "build-plan-agent-launcher.yml"


def test_fr323_global_json_pins_sdk_8():
    assert GLOBAL_JSON.is_file()
    data = json.loads(GLOBAL_JSON.read_text(encoding="utf-8"))
    version = data["sdk"]["version"]
    assert version.startswith("8.0.")


def test_fr323_install_script_pins_dotnet_install():
    text = INSTALL.read_text(encoding="utf-8")
    assert "dotnet-install.sh" in text
    assert "DOTNET_SDK_VERSION" in text
    assert "builds.dotnet.microsoft.com" in text
    assert "/usr/local/bin/dotnet" in text


def test_fr323_cursor_environment_provisions_dotnet():
    assert ENV.is_file()
    data = json.loads(ENV.read_text(encoding="utf-8"))
    base = data["baseInstall"]
    assert "install-dotnet-sdk.sh" in base
    assert data["install"]
    assert "requirements-test.txt" in data["install"]
    assert data["start"] == ""


def test_fr323_verify_script_restores_and_tests():
    text = VERIFY.read_text(encoding="utf-8")
    assert "dotnet restore launcher/PlanAgent.csproj" in text
    assert "dotnet restore launcher.Tests/PlanAgent.Tests.csproj" in text
    assert "dotnet test launcher.Tests/PlanAgent.Tests.csproj" in text
    assert "VersionScriptTests" in text
    assert "command not found" in text


def test_fr323_ci_linux_restore_job():
    text = WF.read_text(encoding="utf-8")
    assert "linux-restore:" in text or "runs-on: ubuntu-latest" in text
    assert "verify-dotnet-launcher.sh" in text