// The MCP server of the marketplace plug-in "nextra-fem" (RhinoGh/tools/make_fem_plugin.py copies this file there).
// It starts nextra-fem.exe of the installed Nextra.fem, so the app's settings never hold a version number.
// Without it (Mac, or Nextra.fem not installed) it answers as a server with one tool that says what to do.
'use strict';
const fs = require('fs');
const os = require('os');
const path = require('path');
const { spawn } = require('child_process');

function packageRoot() {
  if (process.env.NEXTRA_FEM_PACKAGE) return process.env.NEXTRA_FEM_PACKAGE;
  const base = process.platform === 'darwin'
    ? path.join(os.homedir(), 'Library', 'Application Support')
    : process.env.APPDATA || path.join(os.homedir(), 'AppData', 'Roaming');
  return path.join(base, 'McNeel', 'Rhinoceros', 'packages', '8.0', 'nextra-fem');
}

// the version Rhino loads (manifest.txt), else the newest one that has the program
function program() {
  if (process.platform !== 'win32') return null;
  const root = packageRoot();
  const exe = (v) => path.join(root, v, 'headless', 'nextra-fem.exe');
  try {
    const active = fs.readFileSync(path.join(root, 'manifest.txt'), 'utf8').replace(/^\uFEFF/, '').trim();
    if (active && fs.existsSync(exe(active))) return exe(active);
  } catch (e) { /* no record */ }
  let versions = [];
  try { versions = fs.readdirSync(root); } catch (e) { return null; }
  versions.sort((a, b) => b.localeCompare(a, undefined, { numeric: true }));
  const v = versions.find((x) => fs.existsSync(exe(x)));
  return v ? exe(v) : null;
}

const WHY = process.platform !== 'win32'
  ? 'The headless Nextra.fem server runs on Windows only. Work in the open Grasshopper with the nextra-rhinogh tools and the script nextra_fem.'
  : 'Nextra.fem is not installed: in Rhino run PackageManager, install nextra-fem, then start a new session.';

function explain() {
  const send = (id, result) => process.stdout.write(JSON.stringify({ jsonrpc: '2.0', id, result }) + '\n');
  const answer = (line) => {
    let m;
    try { m = JSON.parse(line); } catch (e) { return; }
    if (!m || m.id === undefined || !m.method) return;
    if (m.method === 'initialize') send(m.id, { protocolVersion: (m.params && m.params.protocolVersion) || '2025-06-18', capabilities: { tools: {} }, serverInfo: { name: 'nextra-fem', version: '0' }, instructions: WHY });
    else if (m.method === 'ping') send(m.id, {});
    else if (m.method === 'tools/list') send(m.id, { tools: [{ name: 'fem_status', description: 'Why the headless Nextra.fem tools are not available here.', inputSchema: { type: 'object', properties: {} }, annotations: { readOnlyHint: true, openWorldHint: false } }] });
    else if (m.method === 'tools/call') send(m.id, { content: [{ type: 'text', text: WHY }], isError: true });
    else process.stdout.write(JSON.stringify({ jsonrpc: '2.0', id: m.id, error: { code: -32601, message: 'method not found: ' + m.method } }) + '\n');
  };
  let rest = '';
  process.stdin.setEncoding('utf8');
  process.stdin.on('data', (chunk) => {
    const lines = (rest + chunk).split('\n');
    rest = lines.pop();
    lines.forEach(answer);
  });
}

const exe = program();
if (!exe) explain();
else {
  const child = spawn(exe, ['mcp'], { stdio: 'inherit', windowsHide: true });
  child.on('error', (e) => { process.stderr.write('nextra-fem: ' + e.message + '\n'); process.exit(1); });
  child.on('exit', (code) => process.exit(code === null ? 1 : code));
  for (const s of ['SIGINT', 'SIGTERM']) process.on(s, () => child.kill());
}
