---
name: model-verification
description: Use after building or changing anything, and whenever the user asks to check a model, a frame or a definition for errors.
---
# Model verification

Do not report success before checking. Tool basics are in the main `nextra-rhinogh` skill.

## After every edit
- Read the reply: `run` gives a delta and errors; `gh_edit` gives `ok`, `partial` or `FAILED`, per-line errors, runtime errors and `results:`.
- Compare the counts and sizes with what was asked.
- Grasshopper: `query {scope:'gh', filter:'errors'}`.

## Structures
After building or changing a frame, and before adding to an existing one:
1. `query {scope:'structure'}` lists columns with no column below, member ends touching nothing, beams on a level of their own and duplicates, with handles and numbers.
2. `view {view:'front'}` or `'right'` once (`mode:'ghosted'` shows members behind others).
3. Fix what you made. Name problems that were there before and ask before changing them.

## Form
`view` once after building something whose look matters. Unbaked geometry: `view {target:'gh_preview', focus:'g27'}`.

## When wrong
- `undo {list:true}`, then `undo {checkpoint:'cN'}`. Undo covers Rhino objects, layers and the Grasshopper document, not files a script wrote or other document settings.
- The same error twice: change approach.
- A solved error: `memory {action:'log_mistake', text, fix}`.

## Example
Asked for a frame of 12 columns and the beams on them: the `run` delta should show 12 added linear vertical objects plus the beams; then `query {scope:'structure'}` should name no column without a column below it, no loose member end and no duplicate. Column tops without beams yet are expected to show as loose.
