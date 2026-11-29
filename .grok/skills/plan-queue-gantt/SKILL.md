---
name: plan-queue-gantt
description: >
  Shape digests and FRs as a GANTT before filing so many Bob seats can
  work in parallel. Use when creating FRs, an fr-digest, Depends-on
  lines, or when a Plan seat is about to chain every slice. Stamps and
  file-all stay in visionary. /plan-queue-gantt.
---

# Plan queue GANTT

Many seats say `!bored`. Jeeves offers **one** issue to **one** seat:
MRB, then UAT, then FIX, then FR, lowest number first.

A row is not offered when:

- it has label `fr-digest` (the digest is the chart, not a job)
- any issue on its `Depends-on:` line is still open
- its parent digest is still on `hold`

A fat issue occupies one seat. A false `Depends-on` chain leaves every
other seat idle behind a bar they do not need. Draw the chart **before**
`gh issue create`.

Stamp grammar, parent `hold`, and file-all live in `visionary` and
`docs/depends-on-grammar.md`. This skill only decides the arrows.

## Draw the chart

One bar is one Goal / Deliverables / Testable surface that a
non-frontier seat can finish in a single job. A day-long bundle is still
an omnibus when it already sits under a digest.

An arrow exists only when the later bar cannot be tested until the
earlier issue is **closed**. Bars with no arrow between them depend on
the digest, and on any shared predecessor, and not on each other.

```
digest D (not a job)
   |
   v
   A  ----+----> B
          +----> C
                 |
                 v
                 E
```

B and C are offered together once A closes. E waits on C. Chaining
A → B → C → E idles every agent behind B.

## File what you drew

On the approved turn, file the whole chart (visionary file-all). Do not
leave the parallel bars as drafts.

- Parent digest: `fr-digest` + `hold`, `Depends-on: (none)`, Children
  table. Not a job.
- Each child: `feature-request`, no `hold`, `Depends-on: #<digest>` plus
  only the real predecessor numbers.
- Each child Testable names a CI command. The digest does not.

## Do not

- Chain slices that can be tested independently.
- Put several independently testable surfaces in one child.
- Treat the digest issue as work for a seat.
- Copy a product's issue list or API design into this skill.
