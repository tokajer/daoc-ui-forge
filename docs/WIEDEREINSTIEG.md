# Resume prompt

Should a chat or a coding session get lost: open a new chat, upload the
repository zip (or open the repository) and send the following text as the first
message. It brings Claude to exactly the state we were last in.

---

## To copy

```
We are working together on "TokaZerk DAoC UI Forge" — a desktop port (C#/.NET, Avalonia,
SkiaSharp) of an editor for Dark Age of Camelot user-interface packages. I have
uploaded the repository for you.

Please work like this:
1. Read CLAUDE.MD and FORTSCHRITT.md in the root first — it holds the current state, the next
   to-do and the open questions.
2. Then read .claude/skills/daoc-format/SKILL.md (goal, source, format rules,
   decisions) and pruefung.md.
3. The authoritative reference for every behaviour is the original app in
   reference-original/daoc-ui-editor.html (not in git, last in commit add32e9). When in doubt, look there instead of
   reconstructing from memory.

Stick to the principles: Core stays free of UI and testable, every ported unit
gets a test, and blocks of text are only ever replaced through a unique search
pattern. Code, comments and documentation are English.

Update FORTSCHRITT.md at the end of our session (items done, a new log entry, the
next step) and do not commit the changes.

Tell me briefly at the start where we stand according to FORTSCHRITT.md and what
the next sensible step is. Then we begin with it. Do no use Credits only only free token!
```

---

## Saving tokens

- Start a **new chat** for every larger stage (the drawing layer, say) and upload
  the repository again. The old conversation is not needed — `FORTSCHRITT.md` and
  the skill supply the context compactly.
- Do not have the whole original HTML read in when only one function is needed.
  Claude can look at just the relevant lines.
