// A small stdio MCP server for testing the plug-in's MCP client (McpClients.cs), with the awkward parts real servers have:
// lots of stderr, a notification before every reply, a ping request to the client, calls answered out of order (slow is
// slower than add), a tool that exits the process (the client must start it again), a banner line on stdout.
// No dependencies: `node test/assistant/fake_mcp.js`.
const out = (m) => process.stdout.write(JSON.stringify(m) + '\n');
const noise = 'x'.repeat(2000);
process.stdout.write('fake-mcp starting (a banner line that is not JSON)\n');
for (let i = 0; i < 200; i++) process.stderr.write(`log ${i} ${noise}\n`);   // ~400 kB: blocks if the client never reads stderr
let pinged = false;

const tools = [
  { name: 'add', description: 'Add two numbers.', inputSchema: { type: 'object', properties: { a: { type: 'number' }, b: { type: 'number' } }, required: ['a', 'b'] } },
  { name: 'echo', description: 'Echo the text back (non-ASCII kept).', inputSchema: { type: 'object', properties: { text: { type: 'string' } }, required: ['text'] } },
  { name: 'slow', description: 'Wait ms milliseconds, then answer.', inputSchema: { type: 'object', properties: { ms: { type: 'number' } } } },
  { name: 'fail', description: 'Always returns an error result.', inputSchema: { type: 'object', properties: {} } },
  { name: 'crash', description: 'Exits the server process (testing restarts).', inputSchema: { type: 'object', properties: {} } },
];

async function call(name, a) {
  if (name === 'add') return { content: [{ type: 'text', text: String(Number(a.a) + Number(a.b)) }] };
  if (name === 'echo') return { content: [{ type: 'text', text: `echo: ${a.text}` }] };
  if (name === 'slow') { await new Promise((r) => setTimeout(r, Number(a.ms ?? 1500))); return { content: [{ type: 'text', text: `slept ${a.ms ?? 1500} ms` }] }; }
  if (name === 'fail') return { isError: true, content: [{ type: 'text', text: 'this tool always fails' }] };
  if (name === 'crash') { setTimeout(() => process.exit(3), 10); return { content: [{ type: 'text', text: 'bye' }] }; }
  throw Object.assign(new Error(`unknown tool ${name}`), { code: -32602 });
}

let buf = '';
process.stdin.setEncoding('utf8');
process.stdin.on('data', (d) => {
  buf += d;
  let i;
  while ((i = buf.indexOf('\n')) >= 0) {
    const line = buf.slice(0, i).trim(); buf = buf.slice(i + 1);
    if (!line) continue;
    const m = JSON.parse(line);
    if (m.method === undefined) continue;                         // the client's answer to our ping
    if (m.id === undefined) continue;                             // notifications/initialized
    out({ jsonrpc: '2.0', method: 'notifications/message', params: { level: 'info', data: `got ${m.method}` } });
    if (m.method === 'initialize') { out({ jsonrpc: '2.0', id: m.id, result: { protocolVersion: '2025-06-18', capabilities: { tools: {} }, serverInfo: { name: 'fake-mcp', version: '1' } } }); continue; }
    if (m.method === 'tools/list') {
      if (!pinged) { pinged = true; out({ jsonrpc: '2.0', id: 'srv-1', method: 'ping' }); }
      out({ jsonrpc: '2.0', id: m.id, result: { tools } }); continue;
    }
    if (m.method === 'tools/call') {
      call(m.params.name, m.params.arguments ?? {}).then(
        (result) => out({ jsonrpc: '2.0', id: m.id, result }),
        (e) => out({ jsonrpc: '2.0', id: m.id, error: { code: e.code ?? -32603, message: e.message } }));
      continue;
    }
    out({ jsonrpc: '2.0', id: m.id, error: { code: -32601, message: 'method not found' } });
  }
});
