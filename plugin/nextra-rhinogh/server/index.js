#!/usr/bin/env node
// NextraRhinoGh MCP bridge: stdio JSON-RPC (MCP) <-> Rhino server (127.0.0.1, token auth).
// Zero dependencies so it runs on the Node that ships with Claude Desktop (.mcpb) or any Node >= 18.
// NEXTRA_MODE=ask exposes only view + query (read-only).
"use strict";
const fs = require("fs");
const path = require("path");
const http = require("http");
const readline = require("readline");

// Windows: %APPDATA% (always set there, so the lines below never change Windows). macOS: the Mac plug-in writes to
// ~/Library/Application Support (fixed path in the host, same as .NET 8's ApplicationData on macOS). Other: ~/.config.
const APPDIR = path.join(process.env.APPDATA || (process.platform === "darwin"
  ? path.join(require("os").homedir(), "Library", "Application Support")
  : path.join(require("os").homedir(), ".config")), "NextraRhinoGh");
const MODE = (process.env.NEXTRA_MODE || "full").toLowerCase();
const VERSION = "0.2.18";

const TOOLS = [
  {
    name: "view",
    description: "Image of Rhino or the GH canvas with an 8x8 grid (A-H x 1-8) and short handle tags (r12 / g4). Region-first: crowded overviews return per-cell counts instead of tags; then pass focus:'C3:E5'. Viewport is restored after capture.",
    inputSchema: { type: "object", properties: {
      target: { type: "string", enum: ["rhino", "gh", "gh_preview"], description: "default rhino; gh_preview = unbaked GH geometry in Rhino" },
      focus: { type: "string", description: "cells 'C3:E5' of the last image | handles 'r3 r7' / 'g12' | filter 'layer:Walls' 'group:Inputs'" },
      view: { type: "string", description: "current|top|front|right|left|back|persp|iso|<named view>" },
      mode: { type: "string", description: "display mode, default shaded ('current' keeps)" },
      tags: { type: "string", enum: ["auto", "on", "off"] },
      isolate: { type: "boolean", description: "hide everything except focus" },
      size: { type: "array", items: { type: "number" }, description: "[w,h] px, default 800x600" },
    } },
  },
  {
    name: "query",
    description: "Text answers, cheapest first. rhino: level summary→list(one line + oriented box per object)→detail→verts. gh: summary→list(shorthand)→detail(state,code,data)→data. components: search installed GH components with ports. api: search RhinoCommon / GH SDK / rhinoscriptsyntax reference. docs: skill docs + user's workflows. library: saved scripts. structure: a frame checked from its numbers (columns with no column below, member ends touching nothing, beams on a level of their own, duplicates; filter optional). status: busy/dialog state (works while Rhino is blocked).",
    inputSchema: { type: "object", properties: {
      scope: { type: "string", enum: ["rhino", "gh", "structure", "components", "api", "docs", "library", "status", "instances"] },
      instance: { type: "string", description: "bind this session to the Rhino that has this file open (or pid); also accepted by every tool; sticky" },
      filter: { type: "string", description: "rhino: 'r3 r4' 'layer:X type:curve name:C* sel cells:C3:E5 bbox:x0,y0,z0,x1,y1,z1'; gh: 'g12 group:X type:Loft errors sel near:g12:2 cells:..'; components: 'extrude' '@Karamba3D'; api: 'loft curves' 'Brep.CreateFromLoft' 'rs.AddLoftSrf'; docs: 'shorthand' 'workflows/x'" },
      level: { type: "string", enum: ["summary", "list", "detail", "verts", "data"] },
      limit: { type: "integer" }, offset: { type: "integer" },
      name: { type: "string", description: "library: script name to read" },
      dismiss_dialog: { type: "boolean", description: "status only: cancel the modal dialog blocking Rhino" },
    } },
  },
  {
    name: "run",
    description: "Run Python 3 (default) or C# in Rhino. Helpers: doc, rg, h('r3'|'g5') → object, handle(obj), ghdoc(), args. Returns stdout, Rhino delta (+added ~modified -deleted with handles), GH delta, errors with the failing lines, checkpoint id. Fix with patch instead of resending code.",
    inputSchema: { type: "object", properties: {
      lang: { type: "string", enum: ["py", "cs"] },
      code: { type: "string" },
      patch: { type: "array", items: { type: "object", properties: { find: { type: "string" }, replace: { type: "string" } }, required: ["find", "replace"] }, description: "edits applied to the previous code of this lang" },
      file: { type: "string" }, lib: { type: "string", description: "library script name" },
      args: { type: "object" }, save_as: { type: "string", description: "save to library on success" },
      label: { type: "string" },
    } },
  },
  {
    name: "gh_edit",
    description: "Edit the Grasshopper canvas with shorthand diffs (grammar: query scope:'docs' filter:'shorthand'). Lines apply independently; failures come back per line with valid ports/alternatives. Also: script edits, open/new/save, bake, layout:'tidy'. Auto layout + checkpoint + solve; returns ids, errors, results.",
    inputSchema: { type: "object", properties: {
      ops: { type: "string", description: "shorthand lines, e.g. 'n = Number Slider {v=5, r=1..10, int}\\nc = Circle (R=n)'" },
      script: { type: "object", description: "{handle, code | patch:[{find,replace}] | file | mirror:true | from_mirror:true}" },
      layout: { type: "string", description: "auto (default) | tidy | tidy:<filter> | none" },
      open: { type: "string" }, new: { type: "boolean" }, save: { type: "string", description: ".gh/.ghx, or .ghs = the definition as shorthand text (readable, diffable; open builds it)" },
      bake: { type: "array", items: { type: "string" }, description: "handles (g5 or g5.Port) to bake" }, layer: { type: "string" },
      solve: { type: "boolean" }, atomic: { type: "boolean" }, echo: { type: "boolean" }, show: { type: "boolean" },
    } },
  },
  {
    name: "ops",
    description: "Typed edit menu, checked, one undo step: list | elements | run {fn,args,targets} or {calls:[..]} (target \"$2\" = call 2's objects). Prefer over code for plain edits.",
    inputSchema: { type: "object", properties: {
      action: { type: "string", enum: ["list", "elements", "run"] },
      fn: { type: "string" }, args: { type: "object" }, targets: { type: "array", items: { type: "string" } }, calls: { type: "array" },
    } },
  },
  {
    name: "undo",
    description: "Revert to before a checkpoint (from run / gh_edit replies) or the last N steps. Rhino objects and layer changes are restored; GH document from its archive.",
    inputSchema: { type: "object", properties: { checkpoint: { type: "string" }, steps: { type: "integer" }, list: { type: "boolean" } } },
  },
  {
    name: "memory",
    description: "User memory in a persistent folder outside the plug-in. list (compact preferences, workflow triggers, learned rules and library; call at session start; includes folder path) | save_pref {text:'key: value'} (lasting preferences; same key replaces) | save_workflow {name, when, text} (short verified reusable procedure; read existing first) | save_guide {name=plug-in category, text} (user-specific plug-in rules; read existing first) | log_mistake {text, fix} | compact (show proposal to user, then set_rules) | save_script {name, code, doc} | read_script {name}. Read full workflows and guides through query docs only when needed.",
    inputSchema: { type: "object", properties: {
      action: { type: "string", enum: ["list", "save_pref", "set_prefs", "log_mistake", "compact", "set_rules", "save_script", "read_script", "delete_script", "save_workflow", "save_guide"] },
      text: { type: "string" }, fix: { type: "string" }, name: { type: "string" }, code: { type: "string" }, doc: { type: "string" }, lang: { type: "string" }, when: { type: "string" },
    } },
  },
].filter(t => MODE !== "ask" || t.name === "view" || t.name === "query");

// ---- instance binding (no cross-talk between Rhino instances) ----
// Every Rhino publishes server-<pid>.json {port, token, pid, started, file, path}. A session is bound to ONE instance:
// NEXTRA_FILE="house.3dm" (or NEXTRA_PID) in the MCP config, or `instance:"house.3dm"` on any call (sticky afterwards).
// Several instances and no binding → refuse and list them; a chosen instance gone → error, never another Rhino.
// An instance the bridge picked itself (only one was open) is followed when Rhino restarts with the same file.
function alive(pid) { try { process.kill(pid, 0); return true; } catch (e) { return e.code === "EPERM"; } }
function instances() {
  const out = [];
  try {
    for (const f of fs.readdirSync(APPDIR)) {
      if (!/^server-\d+\.json$/.test(f)) continue;
      try { const c = JSON.parse(fs.readFileSync(path.join(APPDIR, f), "utf8")); if (alive(c.pid)) out.push(c); } catch {}
    }
  } catch {}
  out.sort((a, b) => String(b.started).localeCompare(String(a.started)));
  // Files left by a killed Rhino survive, and Windows reuses their pids for other programs. Two live servers never share
  // a port, so per port only the newest file can be real.
  const seen = new Set();
  return out.filter(c => !seen.has(c.port) && seen.add(c.port));
}
let BOUND = process.env.NEXTRA_PID ? { pid: process.env.NEXTRA_PID } : process.env.NEXTRA_FILE ? { file: process.env.NEXTRA_FILE } : null;
const fileMatch = (c, f) => { f = String(f).toLowerCase(); return String(c.file || "").toLowerCase() === f || String(c.file || "").toLowerCase().includes(f) || String(c.path || "").toLowerCase().includes(f); };
const describe = list => list.map(c => `pid ${c.pid}: ${c.file || "untitled"}${c.path ? " (" + c.path + ")" : ""}`).join("; ");
function serverInfo() {
  const all = instances();
  if (all.length === 0) throw new Error("no running Rhino with NextraRhinoGh");
  if (BOUND && BOUND.auto && !all.some(c => String(c.pid) === String(BOUND.pid))) {   // auto-picked Rhino restarted with the same file: follow it
    const same = all.filter(c => String(c.file || "") === String(BOUND.file || ""));
    if (same.length === 1) BOUND = { pid: same[0].pid, file: same[0].file, auto: true };
  }
  if (BOUND) {
    const hit = all.filter(c => BOUND.pid ? String(c.pid) === String(BOUND.pid) : fileMatch(c, BOUND.file));
    if (hit.length === 1) { BOUND = { pid: hit[0].pid, file: hit[0].file, auto: BOUND.auto }; return hit[0]; }
    if (hit.length > 1) throw new Error(`"${BOUND.file}" matches several Rhino instances (${describe(hit)}); pass instance:"<pid>"`);
    throw new Error(`bound Rhino (${BOUND.file || "pid " + BOUND.pid}) is not running. Open instances: ${describe(all)}. Pass instance:"<file or pid>" to rebind.`);
  }
  if (all.length === 1) { BOUND = { pid: all[0].pid, file: all[0].file, auto: true }; return all[0]; }
  throw new Error(`${all.length} Rhino instances are open — choose one with instance:"<file name or pid>" (sticky for this session): ${describe(all)}`);
}

function post(urlPath, body, timeoutMs) {
  return new Promise((resolve, reject) => {
    let info;
    try { info = serverInfo(); } catch (e) { return reject(e); }
    const data = Buffer.from(JSON.stringify(body));
    const req = http.request({ host: "127.0.0.1", port: info.port, path: urlPath, method: "POST", timeout: timeoutMs,
      headers: { "Content-Type": "application/json", "Content-Length": data.length, "X-Nextra-Token": info.token } }, res => {
      const chunks = [];
      res.on("data", c => chunks.push(c));
      res.on("end", () => { try { resolve(JSON.parse(Buffer.concat(chunks).toString("utf8"))); } catch (e) { reject(e); } });
    });
    req.on("timeout", () => req.destroy(new Error("http timeout")));
    req.on("error", reject);
    req.end(data);
  });
}

const NOT_REACHABLE = "Rhino is not reachable. Ask the user to start Rhino 8 with the NextraRhinoGh plug-in (a green/amber dot sits at the bottom-right of the Rhino window; red = click it to restart; command NextraRhinoGh > On if it is off). Do not retry in a loop.";

async function callTool(name, args) {
  args = args || {};
  // Advertising fewer tools is not an access check: clients can call any name.
  if (!TOOLS.some(t => t.name === name) || (MODE === "ask" && args.dismiss_dialog)) {
    return { content: [{ type: "text", text: `Tool/action '${name}' is not available in ${MODE} mode.` }], isError: true };
  }
  if (args.instance !== undefined) {           // (re)bind this session to one Rhino instance
    const v = String(args.instance); delete args.instance;
    BOUND = /^\d+$/.test(v) ? { pid: v } : { file: v };
  }
  if (name === "query" && args.scope === "instances") {
    const all = instances();
    let cur = null, why = ""; try { cur = serverInfo(); } catch (e) { why = e.message; }
    return { content: [{ type: "text", text: (all.length ? describe(all) : "no Rhino with NextraRhinoGh running") + (cur ? `\nbound: pid ${cur.pid} ${cur.file}` : `\nnot bound${why ? ": " + why : ""}`) }] };
  }
  const timeout = Math.min(Math.max(Number(args && args.timeout) || 90, 5), 1800);
  if (args) delete args.timeout;
  let res;
  try { res = await post("/call", { tool: name, args: args || {}, timeout }, (timeout + 20) * 1000); }
  catch (e) {
    const msg = /instances|bound|matches/.test(e.message) ? e.message : NOT_REACHABLE + " (" + e.message + ")";
    return { content: [{ type: "text", text: msg }], isError: true };
  }
  let info = null; try { info = serverInfo(); } catch {}
  const content = [{ type: "text", text: (res.text || "") }];
  for (const img of res.images || []) {
    try { content.push({ type: "image", data: fs.readFileSync(img).toString("base64"), mimeType: "image/png" }); }
    catch (e) { content.push({ type: "text", text: "(image unreadable: " + img + ")" }); }
  }
  return { content, isError: res.ok === false };
}

// heartbeat: keeps the status dot green while this bridge is alive
// Status consumes late results; a background heartbeat must never discard them.
setInterval(() => { post("/health", {}, 8000).catch(() => {}); }, 45000).unref();

function send(msg) { process.stdout.write(JSON.stringify(msg) + "\n"); }

const rl = readline.createInterface({ input: process.stdin });
rl.on("line", async line => {
  if (!line.trim()) return;
  let msg;
  try { msg = JSON.parse(line); } catch { return; }
  if (!msg || typeof msg !== "object" || Array.isArray(msg)) return;
  const { id, method, params } = msg;
  try {
    if (method === "initialize") {
      send({ jsonrpc: "2.0", id, result: {
        protocolVersion: (params && params.protocolVersion) || "2025-06-18",
        capabilities: { tools: {} },
        serverInfo: { name: "nextra-rhinogh", version: VERSION },
        instructions: "Several Rhino windows? query {scope:'instances'} then pass instance:'file.3dm' once (sticky); the bridge never talks to an unbound instance. Rhino 8 + Grasshopper via 6 tools. Start with memory {action:'list'}: obey the user's preferences, and save a lasting one (\"remember …\", \"always …\") with save_pref on your own. Then query (exact numbers for positions); use view on your own when the request is about how things look or what is on the screen, and after building a form. After building or changing a frame / structure: query {scope:'structure'} (missing columns, loose ends, odd levels, duplicates), then view once. Grasshopper edits use shorthand (query {scope:'docs', filter:'shorthand'}). Prefer shorthand > library script > free code.",
      } });
    } else if (method === "tools/list") {
      send({ jsonrpc: "2.0", id, result: { tools: TOOLS } });
    } else if (method === "tools/call") {
      const result = await callTool(params.name, params.arguments || {});
      send({ jsonrpc: "2.0", id, result });
    } else if (method === "ping") {
      send({ jsonrpc: "2.0", id, result: {} });
    } else if (id !== undefined) {
      send({ jsonrpc: "2.0", id, error: { code: -32601, message: "method not found: " + method } });
    }
  } catch (e) {
    if (id !== undefined) send({ jsonrpc: "2.0", id, error: { code: -32603, message: String(e && e.message || e) } });
  }
});
