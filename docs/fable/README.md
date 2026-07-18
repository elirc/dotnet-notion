# Fable: The NetNotion Engineering Curriculum

A hands-on program that takes a junior software engineer from "I can read this repo" to "I can be trusted to change it" — using NetNotion itself as the textbook, the gym, and the exam.

## Why this exists (and how it improves on `docs/upskill/`)

The original `docs/upskill/` plan sketched 47 files across 8 sections, all left as TODO stubs. This version makes three deliberate changes:

1. **Consolidated, not sprawling.** 47 files became 11. Each module merges what used to be a whole folder, because a junior engineer bounces off a wall of near-empty documents but will finish one dense, sequenced doc. Every module ends with a **checkpoint** — a concrete artifact you produce to prove you're done.
2. **Grounded in this codebase, not generic.** Every concept is taught through a real file in this repo, and every exercise targets real code. Several exercises are built around *genuine latent flaws that exist in the code today* (an idempotency key that is accepted but never used, a cache invalidation that silently does nothing, a debounce timer shared across all editor blocks). Finding real bugs teaches more than finding planted ones.
3. **AI-assisted engineering is part of the curriculum.** Module 09 covers how a senior engineer actually uses Claude Code to build and maintain a system like this — workflows, guardrails, and the difference between using AI as a tutor versus as a crutch.

## Who this is for

- **Primary:** a junior engineer (0–2 years) joining a team that works on .NET + React systems like this one.
- **Secondary:** a mid-level engineer switching stacks, or a mentor structuring someone's onboarding.

Prerequisites: you can write code in *some* language, you know what HTTP and SQL are, and you have the repo running locally (see the root [README](../../README.md) — `docker compose up -d`, run the API, run the client, log in as `demo@netnotion.local`).

## The path

Work the modules in order. Times assume ~2 focused hours per day.

| Module | What you'll be able to do afterward | Time |
|---|---|---|
| [00 — Fast Track](00-fast-track.md) | Run everything, trace one request end-to-end, make one safe change | 1 weekend |
| [01 — Codebase Map](01-codebase-map.md) | Navigate without search-and-pray; explain the system to someone else | 3–4 days |
| [02 — Stack Mental Models](02-stack-mental-models.md) | Predict what the framework does before you run it | 1 week |
| [03 — Architecture Tour](03-architecture-tour.md) | Know *why* the code is shaped this way, and where that shape leaks | 1 week |
| [04 — Code Reading Gym](04-code-reading-gym.md) | Read unfamiliar code fast and spot defects on sight | 1 week, then ongoing |
| [05 — Quality Engineering](05-quality-engineering.md) | Test, debug, and reason about performance and security here | 1 week |
| [06 — Practice Tickets](06-practice-tickets.md) | Ship real fixes and features, graduated by difficulty | 3–6 weeks |
| [07 — Collaboration](07-collaboration.md) | Write PRs people want to review; review PRs people learn from | ongoing |
| [08 — Reference](08-reference.md) | Cheatsheet, risk register, rubrics, verification log | as needed |
| [09 — Claude Code for Senior Engineers](09-claude-code-for-seniors.md) | Use AI the way a senior does: leveraged, verified, never blind | 2–3 days |

## Rules of the gym

- **Type everything yourself in modules 00–05.** Copy-paste teaches your clipboard, not you. (Module 09 explains when this rule relaxes.)
- **Predict before you run.** Every exercise asks you to write down what you expect *before* executing. The gap between prediction and reality is where learning lives.
- **Verify claims against code.** This curriculum was written against the repo at a point in time; code drifts. If a doc says `PermissionService` caches for 5 minutes and the code says 10, trust the code, then fix the doc. Log discrepancies in the [verification log](08-reference.md#verification-log).
- **Keep a lab notebook.** One markdown file, append-only. Every prediction, every surprise, every "TIL". This becomes your interview prep and your first-week gift to the next junior.

## The one-sentence summary of NetNotion

A Notion-style collaborative wiki: **React/TypeScript client** → **ASP.NET Core Web API** (controllers dispatch MediatR commands/queries through a validation pipeline) → **EF Core + PostgreSQL** (JSONB block content, `xmin` optimistic concurrency), with **Redis** for permission caching and **Hangfire** for background snapshots.

If you can expand every clause of that sentence into a paragraph with file paths, you've finished Module 01.
