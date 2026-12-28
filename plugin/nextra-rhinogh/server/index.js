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
const VERSION = "0.2.25";

// the tool registry next to this file: a copy of the bridge without it cannot work, so say so and stop
let REGISTRY;
try { REGISTRY = require("./tools.json"); }
catch (e) {
  fs.writeSync(2, "nextra bridge: cannot load tools.json (it must be in the same folder as index.js): " + e.message.split("\n")[0] + "\n");
  process.exit(1);
}

// name, description, inputSchema and MCP annotations of every tool live in tools.json; `permission` (read | write)
// is for this bridge only and is not sent over MCP. Ask mode lists the read tools.
const TOOLS = REGISTRY
  .filter(t => MODE !== "ask" || t.permission === "read")
  .map(({ permission, ...tool }) => tool);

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
        instructions: "Several Rhino windows? query {scope:'instances'} then pass instance:'file.3dm' once (sticky); the bridge never talks to an unbound instance. Rhino 8 + Grasshopper via 8 tools. Start with memory {action:'list'}: obey the user's preferences, and save a lasting one (\"remember …\", \"always …\") with save_pref on your own. Then query (exact numbers for positions); use view on your own when the request is about how things look or what is on the screen, and after building a form. A new form that is parametric, or whose sizes, counts or shape are not decided: use parametric on your own (made once, the person then moves sliders); not for exact, simple or existing things. After building or changing a frame / structure: query {scope:'structure'} (missing columns, loose ends, odd levels, duplicates), then view once. Grasshopper edits use shorthand (query {scope:'docs', filter:'shorthand'}). Prefer shorthand > library script > free code.",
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
