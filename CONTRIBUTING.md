# Contributing

## First steps

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/DaocUiForge.App
```

## The most important rule

Before working on ingest, rendering, decoders or geometry, **read the skill**:
`.claude/skills/daoc-format/SKILL.md`. It holds the goal, the source and the
non-obvious quirks of the DAoC UI format that have already been rediscovered the
expensive way once.

The authoritative reference for every behaviour is the original HTML version,
`reference-original/daoc-ui-editor.html` (not in git any more, last in commit
add32e9). When in doubt, look there rather than reconstructing from
memory.

## Principles

- `DaocUiForge.Core` references **no** UI library. That separation keeps the
  format logic testable headless.
- Every ported unit gets a test that pins down its core case — before it counts
  as done.
- Never replace blocks of text by character position, always by a unique search
  pattern (a lesson from the original).
- Do not check real UI packages in (someone else's copyright). Keep local test
  packages in `testpackages/` (which is in `.gitignore`).

## Language

Code, comments and documentation are **English**. The interface is English as
well; German is planned as a second, selectable language, which is why
user-visible strings should stay easy to collect in one place.

## Style

`.editorconfig` applies: 4 spaces in C#, 2 in XML/JSON/YAML, file-scoped
namespaces, System usings first.
