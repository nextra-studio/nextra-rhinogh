# From NextraAxisVM's panel (2026-12-03): what is shared, what is still to bring over

The AxisVM panel was rebuilt in RhinoGh's layout, and the user asked for both panels to look and behave the same.

## Now the same in both panels

- [x] Slim look: 12.5 px text, 26 px icon buttons, pill chips, one-line intros (the full text is in tooltips)
- [x] Replies as Markdown, with TeX-style maths drawn as MathML. One renderer is used in both: `nextra-assistant-rhino/src/md.ts`
      and the inline copy in AxisVM's `panel.html`. Input is escaped first, and tool output and the person's text stay plain.
- [x] Attach pictures and files: button, paste and drop, at most 6 files of 8 MB each. The CLI gets the full paths
      (`cliStart` `files: [{name, data}]` → `CliRunner.WriteFiles`).
- [x] Connection > CLI: model, Test (a one-word request, to check the CLI is installed AND signed in), "Look for CLIs again",
      and install / sign-in commands with Copy.
- [x] Settings > Nexiy: liveliness (Calm / Lively / Playful / Chaos), speed and, from now on in both, size.
      RhinoGh stores the size in pixels (16–64). AxisVM stores Small / Normal / Large in `%APPDATA%\NextraAxisVM\nexiy-prefs.txt`.

## AxisVM has it, RhinoGh not yet (candidates)

- [ ] **A Rhino-style command line for every typed function.** In AxisVM's Command mode, a function name followed by Enter
      starts a series of prompts:
      - one prompt per required input, each showing its format (`x,y,z (m)`, `l1 l4-l9 · sel`, `kind=fixed|pinned|roller`)
        with candidates;
      - the optional inputs on one line at the end;
      - Esc cancels, and the run is one undo step.

      It is built from the `ops` menu (slots: choice, number with unit, point(s), targets, catalogue). RhinoGh's OpsTool
      menu has the same shape, so the same prompt flow could drive Rhino and Grasshopper functions from the panel without a
      model (see AxisVM `addon/NextraAxisVM.Panel/panel.html`, `wizStart` … `wizRun`).
- [ ] Nexiy's acts in AxisVM also react to calls shorter than one marker check: a newer marker mtime counts as work.
      Check whether RhinoGh's bridge activity has the same blind spot.

- [x] Notifications when a run is done or Nexiy asks back, with an on/off switch (user request, 2026-12-03). AxisVM has it on
      Windows (NotifyIcon balloon, shown only while another window is in front). Rhino needs it on Windows and on Mac
      (NSUserNotification / UNUserNotificationCenter through Eto or a native call).
      Done in RhinoGh 75334e7 / release 0.2.15: Eto Notification on Windows and Mac, Settings > Nexiy "Notify me".
- [ ] LLM mode: the CLI model picked from a list (Codex's models cache, Claude Code's aliases, the provider's models API with a
      saved key) and the run shown live (thinking, tool calls, tool answers, the reply as it streams), as AxisVM's panel now
      does (`CliRunner.Models`, the `thinking` / `result` / `delta` events, `.card.live` in panel.html).
      RhinoGh already has the model menus with Load models (0.2.14); still to bring over: the live run view.

- [ ] The command line's second round in AxisVM (2026-12-03): a pick view in the panel, points one at a time (`x,y,z`,
      `@dx,dy,dz`, a node), the host's selection used before the command and live while a step waits, options as chips
      with `<defaults>`, Esc in layers, Enter repeats. In Rhino the viewport itself can be picked through RhinoCommon
      (GetPoint / GetObject), which is better than a pick view: use that when RhinoGh gets a command line.
- [x] Before the assistant is set up, AxisVM's panel opens on Nexiy's sliders (as RhinoGh does): now the same in both.

## Kept different on purpose

- RhinoGh's modes are Quick / LLM with Manual / Auto. AxisVM's are Command / Quick / LLM, because AxisVM's shorthand is typed
  by people as well as by AI apps.
- The colours: AxisVM is lime on dark ink; RhinoGh keeps its own theme.
