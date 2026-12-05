---
name: research-book
description: Turn archived multi-turn technical AI research into a readable, sequential Obsidian research/design book. Reclassify topics and interludes, maintain stable IDs and source history, edit the BODY for clarity and continuity (not just titles and links), and verify traceability, formatting, links and original file hashes. Use for Obsidian study-book publishing, long conversation synthesis, technical research restructuring, chapter reflow, and incremental revisions.
---

# Research Book — Obsidian 研究设计书编修 Skill

**Version: 2.0.0 · Language: Chinese editorial prose; preserve original API/code identifiers.**

## Purpose

Turn a long technical chat archive into **a book that can actually be read in order**, with primary narrative prose, coherent transitions, readable examples, figures/tables, source references, and an independent immutable archive. An index and `![[原文]]` embedding are NOT a finished book: they are only the scaffolding stage.

There are two distinct products:

1. **Archive** — faithful, time-ordered historical evidence. Preserve bytes, chronology, questions, corrections, errors, attachments and known gaps.
2. **Edited book** — a new, attributed editorial synthesis organized by technical dependency. It may restructure, rephrase, deduplicate and reformat *derived prose*, but it must never silently change technical meaning or fabricate history.

This Skill extends the prior `obsidian-research-book-weaver` workflow. The basic archive format, three identifiers, dual timeline/knowledge indexing, Obsidian Properties and `SourceFact/Analysis/Proposal/OpenQuestion` remain intact.

## 1. Three identities and four kinds of text

Keep independent:

- `uid` **stable** across renames and chapter reorder, e.g. `KV-N-0010`.
- `chapter_no` **editable reading order**, e.g. `03.02`.
- `turn_id` **historical turn identity**, e.g. `T008`; never invent missing IDs.

Every passage must be identifiable as one of:

- **SourceFact**: verified original/source or test observations, with a specific source pointer. Merely repeating a previous AI claim is not source verification.
- **Analysis**: reasoned interpretation; state uncertainty where appropriate.
- **Proposal**: architectural recommendation; cannot be silently promoted to `Approved`.
- **OpenQuestion**: unresolved, disputed, untested or source-missing information.

Keep original discussion copies in `90_原始档案/`. **Never edit, condense, re-encode or rewrite them**. The edited `01_研究设计书/` is clearly marked as editorial/derived. Preserve source titles/"专题"/"插播"/"修订"/round labels in `aliases`/`source_labels`.

## 2. Mandatory output — a finished chapter is NOT an embedded document

Every main-line **edited** chapter should normally read in this order (adapt to its subject rather than insert empty boilerplate):

1. **Question / relevance:** 2–5 sentences state the actual problem and why the reader needs it now.
2. **Core conclusion:** a short, grounded answer; explicitly distinguish chosen design vs proposal vs historical option.
3. **Mechanism & technical reasoning:** explain data flow, formulas, classes, event sequence, API semantics and exact edge cases in dependency order.
4. **Worked example or comparison:** use one running example, numeric calculation, real source-grounded case or diagram when useful; include units and assumptions.
5. **Trade-offs / boundaries:** do not erase rejected choices, contrary evidence or author changes of mind.
6. **Engineering interface & validation:** state who owns the behavior, what is to be implemented, and what tests are still pending.
7. **Provenance / further reading:** link to the unchanged originals and relevant optional sidebars, with source-mapping and chapter navigation.

**Do NOT put a full `![[原始研究文档]]` before the chapter's actual explanation**. Put source links at the bottom or as a collapsed `[!note]- 原始研究` callout; the book itself must make sense without opening embeds. One main chapter has one editorial narrative; raw documents remain accessible in the archive.

When the user asks to reformat **body text**, do BOTH:

- **Mechanical formatting:** restore sensible paragraphs, heading hierarchy, list indentation, table columns, fenced-code language, displayed math, note/caution placement, uniform terminology and source links.
- **Editorial restructure:** regroup content by concept, merge *truly redundant explanations*, write transitions, split overlong sections and relocate examples to the section they explain. Preserve unique details, assumptions, comparisons and tests. Label new connective interpretation as editorial.

Never use a blanket summarizer that drops exact numbers, formulas, preconditions, limitations, API names, code, experimental outcomes or user corrections. Never turn research into a definitive implementation contract without explicit approval.

## 3. Body-editing safety contract (mandatory)

Read `references/body-editing.md` before editing any real source. In particular:

- Exact technical objects (code, CLI, math symbols/meaning, numeric units, source URLs, proper nouns, enum values, observed test results) are **protected**. Reflow may adjust surrounding Markdown, not their semantics.
- If you correct an error from an original, **show both the source wording and the proposed correction**, with justification, as an editorial note or erratum; leave source untouched.
- Mark invented explanations/examples as `编者示例（非历史来源）`; do not invent events, measured results, code execution or citations.
- Conflicting revisions belong in a `DecisionLedger`, with dates/source IDs; do not silently adopt the newer as "approved".
- A long original is not necessarily one chapter. Split by conceptual unit if dependencies justify it; use a many-to-many `EvidenceMap` so claims remain traceable.
- If original text is unavailable, use an explicit gap marker; never reconstruct supposedly verbatim dialogue from summaries.
- If user has sensitive nonproject material in a broader chat export, exclude it from the research book and document that exclusion without reproducing content.

## 4. Editorial quality standards

Use `references/chapter-design.md` and `templates/Chapter.md`. Baselines:

- One H1 per chapter, H2 for major argument steps, H3 for subsidiary mechanisms. Avoid a string of more than ~4 shallow one-sentence H2s.
- Paragraphs generally 2–6 sentences, one argument each; split mobile-unreadable walls of text. Don't add headings for every sentence.
- Tables for a real comparison or structured contract; prose for causality. Avoid repeating the same paragraph immediately after a table.
- Code fences specify language; separate *compilable source* from pseudocode and identify untested drafts. Keep code blocks complete.
- Display equations only when necessary; define variables next to first use; show dimensional consistency and source example assumptions.
- Use Obsidian callouts sparingly: `[!abstract]` for chapter gist, `[!warning]` for known technical risks, `[!note]-` for optional original sources. Do not use them to decorate every section.
- Navigation: stable `[[wiki links]]` for prerequisites, supplementary chapters, `previous` and `next`; `MOC` contains one recommended reading spine.
- Provide an **editorial note** when a source is reorganized out of historical order or a sidebar is promoted to the main spine.
- Check chapters in **two passes**: local correctness, then cross-chapter continuity. Resolve repetitive preambles and unexplained concepts; never erase distinct conclusions.

**Reference limit**: Do not rely on a precise line number if the source has no stable line markers. Instead record source file + exact original heading + quote/extract (short) + claim ID. Hash the source file; do not use source titles alone as evidence.

## 5. Workflow: nine gated phases

**G0 Scope & safeguards** — Read user-provided archive/Skill and source gap notes. Identify what is in/out. No web fact-check unless requested; current facts must be labelled separately from historical sources.

**G1 Inventory** — Verify ZIP CRC, enumerate all raw material and derived notes, record SHA-256, source status, version lineage, exclusions and missing ranges. Compare previous archive, report deltas.

**G2 Classification** — Create/extend `classification-map.json/csv`: each source → primary chapter/sidebar/appendix/unassigned. Historical labels retained; mark supersedes/duplicate/conflicting evidence.

**G3 Dependency plan** — Build a logical reading spine: foundations → internals → usage → failure modes → advanced mechanisms → engineering validation; use `templates/RewritePlan.md`. The outline must answer what a reader learns in each chapter and what prerequisites are needed.

**G4 Scaffold** — Create the Obsidian Vault, properties, UID, links, copy immutable originals; the `scripts/reweave_archive.py` utility generates a **scaffold only**, not a written book. Each scaffold must say `body_mode: scaffold`, `editorial_status: needs_rewrite`.

**G5 Body edit (NEW, required)** — Edit each chapter from its actual sources: build an evidence map, draft continuous prose in the target chapter structure, preserve protected details, condense repetitions, place charts and code appropriately, preserve historical changes. Add `body_mode: edited`, `editorial_status: needs_review`, `edited_from` and `evidence_map` to frontmatter; include chapter-specific omissions/known gaps. An AI is responsible for meaning; deterministic scripts only lint formatting.

**G6 Consistency & technical audit** — Review equations, time domains, units, interface ownership, code completeness, event order, named API semantics, contradicted designs and user corrections. Compare edited claims to source heading/excerpt. Note `not_verified_in_unity` explicitly when applicable. Check main narrative vs original for lost unique details.

**G7 Obsidian / archive validation** — Run original vault validator and `scripts/audit_book.py`. Check source hashes, YAML, wikilinks, chapter previous/next, evidence-map coverage, no embed-only chapters marked edited, no duplicate UID, no unsafe ZIP paths. Human review remains necessary for semantics and rendered layout.

**G8 Handoff & maintenance** — Deliver updated Skill, editable Vault ZIP, `EvidenceMap`, chapter change log, validation JSON and exclusions/gaps statement. Report counts **accurately**: available original files ≠ full transcript; formatting audit ≠ Unity compile/test. For future additions, update map and edit affected chapters only, record supersession and compare prior chapter versions.

## 6. Working outputs and file naming

Use short, readable **English** name for the Skill directory and distributable file:

```
research-book/
├── SKILL.md                      # Standard skill entry; do not rename inside package
├── README.md
├── references/                   # Editorial rules, Obsidian model, source contract
├── templates/                    # Chapter, Sidebar, RewritePlan, EvidenceMap, log
├── scripts/                      # Archive scaffold + structural/editorial audits
├── tests/                        # Automated self-tests
└── examples/KineVance/           # Before/after chapter with source-map
```

Distributable names: `research-book-v2.zip`, optional `ResearchBookSkill.md` (copy of `SKILL.md`). **The mandatory entry file within an installable Skill remains exactly `SKILL.md`**.

Book chapter path may remain clear Chinese, e.g. `01_研究设计书/03_动作时间与空间运动/03-02_积分TimeWarp与AnimationMarker.md`. The old historical title remains in metadata.

### Core Properties

```yaml
---
uid: KV-N-0010
book: KineVance
chapter_no: "03.02"
order: 3020
kind: chapter
status: Proposed                # Never auto-promote to Approved
implementation_status: NotStarted
body_mode: edited               # scaffold | edited
editorial_status: needs_review  # needs_rewrite | needs_review | reviewed
source_labels: ["专题04", "TimeWarp"]
source_coverage: original_document_available
source_paths:
  - "90_原始档案/02_原始技术文档/Animancer_专题04_动画速率积分归一化与事件边界.md"
evidence_map: "99_编排元数据/EvidenceMap.csv"
previous: "[[...]]"
next: "[[...]]"
---
```

## 7. Validation and non-claims

- Use `python scripts/reweave_archive.py --archive old.zip --map map.json --output vault` to preserve and scaffold.
- AI then edits bodies and writes claim-to-source mapping. **The script does not rewrite semantics.**
- Use `python scripts/validate_vault.py vault`, then `python scripts/audit_book.py vault --source-map vault/99_编排元数据/EvidenceMap.csv --strict --report audit.json`.
- For the included demo, follow `examples/KineVance/README.md`; source-aware checks and tests are runnable offline with Python standard library.
- `--strict` rejects chapters whose body is still just a source embed or whose evidence map is missing; use non-strict mode to assess scaffolds during editing.
- Static checks **cannot prove** source fidelity, technically correct formulas, rendered Obsidian UX, or Unity runtime compatibility. Record human review and future tests explicitly.

## 8. Incremental editing / approval rules

- `uid`, source hashes and historical turn IDs are immutable; book titles/order and editorial text may change with an edit log.
- `Approved` requires explicit user sign-off documented by an approval source, independent of an AI's enthusiasm or repeated suggestion.
- If a new source contradicts an older recommendation, retain both, add comparison and current decision status; never erase older evidence.
- New material first enters archive or inbox, then evidence map and affected chapters; no unbounded rewriting of the whole book every iteration.
- New Skill versions preserve previous inputs, classification mappings and auditing ability. A prior archive remains a valid frozen snapshot.

## 9. Included references

Read as needed:

- `references/body-editing.md`: protected spans, semantic changes and typography.
- `references/chapter-design.md`: structure, information density, chapter transitions and examples.
- `references/source-traceability.md`: evidence map, statuses, revision/claim rules.
- `references/metadata-contract.md`: prior Obsidian YAML contract.
- `references/classification-method.md`: original sidebar/subject placement method.
- `references/obsidian-features.md`: Obsidian wiki-link/Properties specifics.
- `templates/Chapter.md`, `Sidebar.md`, `RewritePlan.md`, `EvidenceMap.csv`, `EditLog.md`, `ReviewChecklist.md`.
- `examples/KineVance/03-02_TimeWarp_edited.md`: actual researched example of an edited book chapter.
