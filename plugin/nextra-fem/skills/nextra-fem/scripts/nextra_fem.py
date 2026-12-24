"""Nextra.fem: args {call: status|search|describe|build|edit|sweep|graph|library|check|results|view|open, ...} - see workflow nextra-fem"""
# installed by Nextra.fem; a newer plug-in replaces this file. Copy it under another name to change it.
# args by call:
#   status                              -> units, design code, Grasshopper open?, models built
#   search {words, kind?, limit?}       -> components, sections, materials, load categories, api calls, pages (one line each)
#   describe {name, mode?}              -> one component (inputs, outputs, menu items) / section / material / category / page
#   build {spec}                        -> a whole structure as a Grasshopper definition, solved; spec: describe {name:"build"}
#   edit {name?, set, add?, remove?}    -> change a part of a built model: set {"members.B.section": "IPE 300"}
#   sweep {base, vary | table, out?}    -> many variants, one row of results each
#   graph {name, nodes, read}           -> any component by name in a definition that is not on the canvas
#   library {kind?, add?, set?}         -> own sections, materials, factors; a preview until confirm: true (ask the person)
#   check {group?}                      -> plausible? messages with advice, equilibrium, displacements, utilisation
#   view {file, case?, result?, from?}  -> .html (3D view for a browser) or .png
#   open {file, set?, name?}            -> solve a saved .gh file, sliders changed by name
#   group "canvas" = the definition that is open now, also one made by hand
#   results {group?, what?, case?, member?} -> summary | members | forces | reactions | displacements | log
import json

import System


def _api():
    """FemApi from the loaded Nextra.fem.gha (Grasshopper loads it; open Grasshopper first)."""
    for a in System.AppDomain.CurrentDomain.GetAssemblies():
        if a.GetName().Name == "Nextra.fem":
            t = a.GetType("Nextra.fem.Api.FemApi")
            if t is not None:
                return t
    return None


a = dict(args or {})  # noqa: F821  (rhinogh gives args)
call = str(a.pop("call", "status"))
api = _api()
if api is None:
    import Rhino
    Rhino.RhinoApp.RunScript("_-Grasshopper _Window _Show _Enter", False)   # loads Grasshopper and its plug-ins
    api = _api()


def _call(name, *xs):
    m = api.GetMethod(name)
    ps = list(m.GetParameters())
    vals = list(xs) + [p.DefaultValue for p in ps[len(xs):]]
    return m.Invoke(None, System.Array[System.Object](vals))


if api is None:
    out = json.dumps({"error": "E_PLUGIN", "why": "Nextra.fem is not loaded (no Nextra.fem.gha in this Rhino)",
                      "fix": "open Grasshopper (_Grasshopper); install Nextra.fem with the Package Manager"})
elif call == "status":
    out = _call("Status")
elif call == "search":
    out = _call("Search", str(a.get("words", "")), a.get("kind"), int(a.get("limit", 8)))
elif call == "describe":
    out = _call("Describe", str(a.get("name", "")), a.get("mode"))
elif call == "build":
    spec = a.get("spec", a)
    out = _call("Build", spec if isinstance(spec, str) else json.dumps(spec))
elif call in ("edit", "sweep", "graph", "library", "results", "check", "view", "open"):
    out = _call(call.capitalize(), json.dumps(a))
else:
    out = json.dumps({"error": "E_QUERY", "got": call, "why": "unknown call",
                      "allowed": "status, search, describe, build, edit, sweep, graph, library, check, results, view, open", "fix": "use one of allowed"})
print(out)
