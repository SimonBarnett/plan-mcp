# FR: digest linkage checker

Depends-on: (none)

## Objective

A Plan digest lists each child by issue number, each child Depends-on points at that digest, and the only digest label is fr-digest.

LOCKED

## Success

| id | metric | target | how measured | fail-when |
|----|--------|--------|--------------|-----------|
| S1 | bad digest fixture | checker exit non-zero | `python tools/check_fr_digest_linkage.py docs/fixtures/fr-digest-linkage/bad-stamp.json` | exit 0 |
| S2 | valid digest fixture | checker exit 0 | `python tools/check_fr_digest_linkage.py docs/fixtures/fr-digest-linkage/ok-stamp.json` | non-zero exit |
| S3 | CAST IRON names the rule | skill text cites fr-digest and the checker | file content of `.grok/skills/visionary/SKILL.md` contains `check_fr_digest_linkage.py` and forbids a `digest` label | skill still allows prose-only Children |

LOCKED

## Shape

Primary: UNKNOWN

Skill-pack rule. No service, website, or app surface.

UNKNOWN

## Stack

Default: Python checker next to the existing `tools/check_fr_digest_*.py` scripts, plus the visionary skill markdown.

Why: seats already run those scripts. This gate reads a JSON stamp and issue body text.

Why-not: a webhook or a new service would need tokens and a host. This check does not call GitHub.

LOCKED

## Architecture

The checker reads labels and body text the seat passes in. It does not call GitHub and does not hold a token.

Caption: the seat runs the linkage checker on a stamp file before it treats a digest as filed.

```mermaid
flowchart LR
  Seat[Plan seat] --> Skill[visionary skill]
  Skill --> Check[linkage checker]
  Check --> Stamp[stamp JSON]
```

LOCKED

## Screens

No UI. Mocks are not part of this slice.

## Gap

`check_fr_digest_children_stamp.py` counts any `#N` under a Children heading and expects children to already be in the stamp. A prose bullet list with a bare `digest` label can still be filed when that script is not run. This slice adds one command that fails that shape.

## Goal

Reject a digest stamp that uses the `digest` label, lists children as prose, or omits child `Depends-on` lines.

## Deliverables

- `tools/check_fr_digest_linkage.py`
- Fixtures under `docs/fixtures/fr-digest-linkage/`
- `tests/test_fr_digest_linkage.py`
- CAST IRON paragraph in `.grok/skills/visionary/SKILL.md`

## Testable

CI: `pytest tests/test_fr_digest_linkage.py`
