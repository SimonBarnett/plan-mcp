"""S1/S2: prose children plus a digest label fail; a linked fr-digest passes."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CHECK = ROOT / "tools" / "check_fr_digest_linkage.py"
FIXTURE = ROOT / "docs" / "fixtures" / "fr-digest-linkage"


def _run(stamp: str) -> subprocess.CompletedProcess[str]:
    return subprocess.run(
        [sys.executable, str(CHECK), str(FIXTURE / stamp)],
        cwd=ROOT,
        capture_output=True,
        text=True,
        check=False,
    )


def test_s1_prose_children_and_digest_label_fail() -> None:
    proc = _run("bad-stamp.json")
    assert proc.returncode != 0
    blob = proc.stderr
    assert "label digest is not valid" in blob
    assert "prose bullets" in blob
    assert "no child bodies" in blob


def test_s2_fr_digest_children_table_and_depends_on_pass() -> None:
    proc = _run("ok-stamp.json")
    assert proc.returncode == 0, proc.stderr
    assert "ok " in proc.stdout
