# Direct Bob intake (no PowerShell helpers)

Plan seats prefer the vendored helpers under `scripts/`:

- `Report-BobiverseIntakeIssue.ps1` — one issue / FR / skill / harvest filing
- `Invoke-BobiverseHarvest.ps1` — session summary + lesson + `-Flush`

When PowerShell is unavailable (typical Linux cloud seats), POST the same JSON
shape to the open intake endpoint. No secret is required unless the host sets
`BOB_INTAKE_KEY` (optional `X-Bob-Intake-Key` header).

**URL:** `https://bob.ntsa.uk/bob/v1/intake`

**Example (issue):**

```bash
curl -fsS -X POST 'https://bob.ntsa.uk/bob/v1/intake' \
  -H 'Content-Type: application/json; charset=utf-8' \
  -d '{
    "kind": "issue",
    "repo": "SimonBarnett/plan-mcp",
    "title": "short title",
    "body": "what / where / evidence / fix",
    "idempotency_key": "manual-example-001",
    "source": {
      "machine": "redqueen-cursor1",
      "agent": "curl-intake",
      "skill_book": "harvest-skills-visionary",
      "version": ""
    }
  }'
```

**Example (session harvest):**

```bash
curl -fsS -X POST 'https://bob.ntsa.uk/bob/v1/intake' \
  -H 'Content-Type: application/json; charset=utf-8' \
  -d '{
    "kind": "harvest",
    "repo": "SimonBarnett/plan-mcp",
    "title": "harvest: session summary",
    "body": "Summary\n---\nOne how-to-plan lesson line\n",
    "idempotency_key": "manual-harvest-001",
    "source": {
      "machine": "redqueen-cursor1",
      "agent": "curl-intake",
      "skill_book": "harvest-skills-visionary",
      "version": ""
    }
  }'
```

Allowed `kind` values: `issue`, `fr`, `skill`, `harvest`. Titles must be non-empty
and at most 200 characters. Reuse the same `idempotency_key` when retrying after a
network error so intake does not duplicate the filing.

Plan how-to-plan lessons always use `repo`: `SimonBarnett/plan-mcp` and
`skill_book`: `harvest-skills-visionary`. Never route Plan process harvest to
`SimonBarnett/bobiverse`.