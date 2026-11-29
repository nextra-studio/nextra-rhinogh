"""
what: One sentence: what this function does to the model (e.g. "the centre line of each selected column or beam").
args:
  ids: list of object handles (r12) or ids; default: the selected objects
  size: number, in model units; default 100
  side: choice top | bottom; default bottom
returns: what it makes or changes, and what it prints (e.g. "12 lines on layer Axes; prints the count")
cost: light (under 1 s for 100 objects) | medium (seconds) | heavy (tens of seconds or more; say why)
pros: why use this function instead of plain code (more exact, handles odd shapes, tested on real models …)
cons: what it cannot do or where it goes wrong (only closed solids, slow on meshes, changes the originals …)
when: the requests it is for ("centre lines for an analysis model"); and not for ("lines that are already drawn")
"""
# How this file is used
# - Put it in the folder you chose in the assistant's Settings > Skills > Your own functions (one function per file; the file
#   name, without .py, is the function's name). Sub-folders are fine.
# - The assistant reads ONLY the header above (what / args / returns / cost / pros / cons / when) to decide whether to use it,
#   and calls it with `args` filled in. Keep the header short and honest, above all `cost`: heavy functions are used only
#   when a request needs exactly them.
# - The same folder works for Claude / Codex through the bridge (config `library_dirs`): run {lib:'<name>', args:{…}}.
#
# What is there for you when it runs (Rhino 8, Python 3):
#   args      the arguments as a dict (from the header's `args`; missing ones are not there: use args.get(name, default))
#   doc       the active Rhino document (scriptcontext.doc); rg = Rhino.Geometry; Rhino, System, sc
#   h("r12")  the Rhino object for a handle; handle(obj) -> its handle ("r12")
#   print     what you print is what the assistant reads back: print a short result, not every object
# Everything the function changes is one undo step (the assistant's Undo, or Ctrl+Z in Rhino).
#
# Good to know
# - Refuse arguments you do not take, naming the ones you do: the assistant then corrects itself instead of guessing.
# - Helper modules next to your functions: name them with a leading "_" (not listed), add the folder to sys.path from __file__
#   (set for library runs), and drop the old copy before importing, because Rhino keeps imported modules between runs:
#       import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.modules.pop("_helpers", None)
# - A long job: say so in `cost` (heavy) and print the time it took; work on the objects you were given, not on everything
#   visible. Time limit: a run is stopped after 120 s (config `run_guard_s`); a function whose cost is heavy gets 900 s
#   (config `run_guard_heavy_s`; 0 = no limit).

import Rhino
import scriptcontext as sc


def _objects(ids):
    """the objects to work on: the ones named, else the selection"""
    if ids:
        return [h(i) for i in ids]
    return list(sc.doc.Objects.GetSelectedObjects(False, False))


obs = _objects(args.get("ids"))
size = float(args.get("size", 100))
side = args.get("side", "bottom")
if not obs:
    raise Exception("select the objects first, or name them (ids)")

made = 0
for o in obs:
    bb = o.Geometry.GetBoundingBox(True)
    # … the work: make or change geometry here …
    made += 1

sc.doc.Views.Redraw()
print("done: {} object(s), size {}, side {}".format(made, size, side))
