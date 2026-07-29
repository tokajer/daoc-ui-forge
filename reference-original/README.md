# The original version (authoritative reference)

These files are the original single-file HTML app and its inspection scripts.
They are the **authoritative reference** for every behaviour of the desktop port.
While porting the rule is: look here first, then transfer.

- `daoc-ui-editor.html` — the complete original app (~3500 lines). It holds every
  format quirk, the decoders, the rendering and the reference data.
- `features.js`, `check.js`, `audit.js` — the original's Node inspection scripts.
  Their idea is replaced in the port by xUnit tests and by
  `tools/DaocUiWerkstatt.SmokeTest` (see
  `.claude/skills/daoc-format/pruefung.md`).
- `README-original.md` — the original user guide.

These files are **not** built and are not part of the application. They are
included so that the port can be compared against the original at any time,
without reconstructing from memory.
