# AGENTS - Plan Agent / plan-mcp

Repo: `SimonBarnett/plan-mcp` (plan-mcp.ntsa.uk).

> **CAST IRON RULE - HARVEST AND FILE EVERYTHING (read this first, every time).**
> 1. ALWAYS harvest how-to-plan lessons and file EVERY issue / FR / bug / gap
>    to the Bob intake webhook in the SAME turn. Never leave a finding unfiled.
> 2. File with intake (no secret or login needed; `POST https://bob.ntsa.uk/bob/v1/intake`):
>    `.\scripts\Report-BobiverseIntakeIssue.ps1 -Repo SimonBarnett/plan-mcp -Kind issue|fr|skill|harvest -Title "short title" -Body "what / where / evidence / fix"`
>    (Linux without PowerShell: [`docs/intake-direct-fallback.md`](docs/intake-direct-fallback.md).)
> 3. BEFORE finishing ANY Plan / visionary session:
>    `.\scripts\Invoke-BobiverseHarvest.ps1 -Repo SimonBarnett/plan-mcp -Summary "..." -Lesson "one how-to-plan playbook line"`
>    then `.\scripts\Invoke-BobiverseHarvest.ps1 -Repo SimonBarnett/plan-mcp -Flush`
> 4. Never put a token, password, key, or private hostname in a filing or skill.

## VIS-05 / CAST IRON: harvest home is plan-mcp

How-to-plan and Plan-seat process lessons **always** use
`-Repo SimonBarnett/plan-mcp` (skill book `harvest-skills-visionary`).

**Never** harvest how-to-plan to `SimonBarnett/bobiverse`. Bobiverse is only
for fleet tooling (worker, Jeeves, tray, intake plumbing). If a tip lands on
bobiverse with Plan how-to-plan content: close it MOVED citing the
plan-mcp tip (or re-file here); never leave both open.

Intake-only for skill and tool changes (FR-K / #87): no `gh` login on a
Plan seat. File them with Bob intake on `SimonBarnett/plan-mcp`.
Do not open those changes with `gh pr create`.

## Skills to load

| Skill | Role |
|-------|------|
| `visionary` | Measurable vision pack before park / create |
| `plan-git-from-plan` | Create repo -> Bob git webhooks -> enable PRs |
| `harvest-skills-visionary` | Honesty-box how-to-plan harvest home |

## Do not

- Harvest plan **content** (requirements, designs, FR lists) into skill books.
- Cite `-Repo SimonBarnett/bobiverse` for how-to-plan harvest examples.
- Stamp UAT or merge from an FR seat unless that job type owns it.
