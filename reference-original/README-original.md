# DAoC UI Werkstatt (the HTML original)

Preview and editor for user-interface packages of *Dark Age of Camelot*.

The tool reads a UI package (XML, textures, fonts) and draws its windows the way
they look in the game, using the package's real textures and fonts. Windows and
templates can be edited and written back out.

The model is [DAoCEd](http://www.bradtownsend.com/daoced) by Brad Townsend.

> This is the user guide of the **original single-file HTML app**, kept as a
> record. The desktop version is described in the README at the repository root.

## Use

Open `daoc-ui-editor.html` in a browser — nothing else is needed. There is no
installation, no server and no external dependency. The file works entirely
offline; packages are read locally and never leave the machine.

A package can be loaded in two ways:

- a **folder**, by clicking or dragging (desktop browsers)
- a **ZIP file** (also on Android and iOS, where folder selection is missing)

Every XML file in the package's root directory is loaded. Subfolders such as `NF`,
`OF` or `Options` hold variants and stay out of it.

## What it can do

- Present windows faithfully: templates, textures (TGA/DDS), TrueType fonts, tabs,
  status effects, colour adapters
- Edit, add and delete elements, and move them in the drawing order
- Create and change templates, with a filterable picker across ~1000 entries
- Colours with a preview, a colour picker, hex entry and opacity
- Look at textures and see which template uses which slice
- An inspection report about missing templates and textures
- Write changes out individually or as a ZIP

## Layout

```
daoc-ui-editor.html    the entire program (one file)
docs/ARCHITEKTUR.md    structure, format quirks, notes for porting
tools/                 inspection scripts for development
```

## Inspection scripts

Sensibly run before changing the program (Node.js required):

```bash
node tools/features.js                      # 68 features, syntax, ids
node tools/check.js   /path/to/ui-package   # render coverage
node tools/audit.js   /path/to/ui-package   # XML fields never evaluated
```

`features.js` checks whether every function is still there. The reason it exists:
during a rebuild a function and all its call sites went missing without the syntax
check or the id check noticing.

`check.js` and `audit.js` need a UI package as an argument or in the environment
variable `DAOC_PKG`. For `check.js` the textures should be there as well,
otherwise everything counts as invisible.

## Limits

- Run-time behaviour is not simulated: adapters supply sample values, events are
  shown but not executed.
- Two functions from DAoCEd are impossible in a browser — loading straight from the
  game folder and creating TTF fonts. Both would be feasible in a desktop version;
  see `docs/ARCHITEKTUR.md`.
- Textures that refer to the game's Atlantis folder cannot be loaded as long as
  they are not in the package. The elements concerned are marked with hatching.

## Licence

See `LICENSE`. *Dark Age of Camelot* is a trademark of its respective owners; this
tool has no connection to them.
