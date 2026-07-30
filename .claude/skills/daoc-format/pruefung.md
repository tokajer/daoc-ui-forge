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
`WindowRenderer` (tabs, tab membership, content extent, title zone, overflow) and
`Core/Editing` (which tag a value is written into, drawing order, clipboard,
visibility, renaming and removing windows, the pick lists). Let it grow along with
every addition.

**Work in the app is not covered by this and must be driven by hand.** Two faults
of the property editor passed every test and every build and only showed on screen:
a `TextBox` that reports its initial value as a change, and a `ListBox` subclass
that draws nothing without `StyleKeyOverride` (SKILL §5b). Take a screenshot of the
running app against `ui-files/custom` and look at it.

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
