# Plan-seat Bob intake helpers

Vendored from bobiverse `common/scripts/` (see `SOURCE_SHA.txt`). Plan CAST IRON
in `AGENTS.md` and `harvest-skills-visionary` call these from the repo root:

```powershell
.\scripts\Report-BobiverseIntakeIssue.ps1 -Repo SimonBarnett/plan-mcp -Kind issue -Title "..." -Body "..."
.\scripts\Invoke-BobiverseHarvest.ps1 -Repo SimonBarnett/plan-mcp -Summary "..." -Lesson "..."
.\scripts\Invoke-BobiverseHarvest.ps1 -Repo SimonBarnett/plan-mcp -Flush
```

`POST https://bob.ntsa.uk/bob/v1/intake` — no GitHub login required. On HTTP
failure, payloads queue under `%USERPROFILE%\.grok\bob\*-outbox` or local
`report-outbox` / `harvest-outbox`; `-Flush` retries with the same idempotency key.

Linux seats without PowerShell: see [`docs/intake-direct-fallback.md`](../docs/intake-direct-fallback.md).