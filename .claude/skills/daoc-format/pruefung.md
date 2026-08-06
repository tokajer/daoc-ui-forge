# Inspection, and how to work while porting

A companion to `SKILL.md`. As in the original, everything is checked before it
ships — only now the checks run as xUnit tests rather than as Node scripts.

## Before every change

1. Read the original function concerned in `daoc-ui-editor.html`. The original is
   authoritative.
2. Port it, keeping to the format rules from `SKILL.md` §4.
3. Write or extend a test **before** the change counts as done.

## Checking

```bash
dotnet test
```

The suite covers: TGA/DDS decoders, TTF metrics, ingest (root filter, the `<n>`
short form, "the last template wins", `WindowId` not used as the id), reference
data, `ElementRenderer` (geometry rules from §4, states, report, pixel tests),
`WindowRenderer` (tabs, tab membership, content extent, title zone, overflow),
`Core/Editing` (which tag a value is written into, drawing order, clipboard,
visibility, renaming and removing windows, the pick lists) and `PackageWriter`
(byte-exact round trip, the encoding of a file against the one it declares,
indentation on structural edits, which files count as changed, ZIP export),
`InspectionReport` (which of the four template and texture cases lands in which
section) and the two catalogs (`TemplateCatalog`: the sorting, the filter, how a
field is classified by its shape, where a template is used, delete, replace and
**create** with the lookup tables kept straight; `TextureCatalog`: the use
counts, the slice geometry and **binding** one). Let it grow along with every
addition.

Since 2026-08-06 it also covers `UndoStack`: that a change deep in a document is
noticed without being declared (the promise the whole design rests on), that a
file comes back exactly, that a created window is undone together with its
include entry, and that the marks come back with the change that set them.

Several of the checks run against the **real** package (`RealPackageTests`):
every one of its XML files has to come back out of the writer unchanged, the
whole package has to survive a ZIP export and a reload, creating a template plus
binding a texture has to add its lines and move nothing else, every document has
to survive the round trip an undo puts it through, and nothing dot-prefixed may
be taken for a package file. All of them are silently skipped when no package is
there.

> The third earned its keep the day it was written. Every synthetic case
> indented with single line breaks and passed; the real file keeps two blank
> lines between its top-level entries, and the created template took them
> inwards as indentation (SKILL §5b). **A test against real files is worth
> writing even where a synthetic one already passes.**

**The suite runs on Linux here and on Windows in CI, and that difference has
already caught one fault** that every local run passed: `XNode.ToString()`
rewrites preserved line breaks to `Environment.NewLine`, so saving an LF package
on Windows changed every line of every file (SKILL §5b). When a change touches
writing, remember that the green run here is half the evidence.

**Work in the app is not covered by this and must be driven by hand.** Two faults
of the property editor passed every test and every build and only showed on screen:
a `TextBox` that reports its initial value as a change, and a `ListBox` subclass
that draws nothing without `StyleKeyOverride` (SKILL §5b). Take a screenshot of the
running app against `ui-files/custom` and look at it.

There is no way to click on this machine (see `FORTSCHRITT.md`, "open questions"),
so a pane that needs a click to reach cannot be seen. The command line is the way
in: `<package> [window] [--template=name] [--texture=name]` opens the app with
that pane showing and that entry picked.

## What is still to be rebuilt as a test

The original had three Node scripts. Their ideas transfer like this:

- **`features.js`** (68 features + syntax + ids): in C# the compiler takes over
  the syntax and id checking. "Every function is still there" is covered by a
  test per ported unit. When adding a render function, add a test that pins down
  its core case.
- **`check.js`** (render coverage against a real package): **done 2026-07-29**,
  in two parts. `tools/DaocUiWerkstatt.SmokeTest` is the tool for looking
  (numbers and a PNG per window), `RealPackageTests.cs` is the same thing in the
  test run. The test deliberately checks only package-independent promises — no
  exception, no unknown element type, every element box inside the image, at
  least 80 % of the element nodes drawn. Fixed counts would be meaningless with a
  different package. Reference values of the original with the package
  *TokaZerkUI*: 121 windows, 35 with empty elements, 111 empty elements (all
  checked and legitimate).
- **`audit.js`** (XML fields that are never evaluated): an optional test that
  reports which XML fields the renderer ignores — useful for finding gaps.

Do **not** check real UI packages into the repository (someone else's copyright).
For local integration tests use a folder `testpackages/`; it is in `.gitignore`.
Take the path from an environment variable (`DAOC_PKG`) so that the tests are
skipped cleanly without a package.

## Golden-image comparison (recommended for rendering)

The strongest protection against rendering regressions: capture a known-good
window as a PNG once, then compare pixel by pixel on every change. SkiaSharp can
write an `SKBitmap` straight out as PNG. Keep the tolerance small (a few colour
steps), otherwise faults slip through.
