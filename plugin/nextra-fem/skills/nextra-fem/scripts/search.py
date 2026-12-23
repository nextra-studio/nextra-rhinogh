"""Search the Nextra.fem skill pages: python scripts/search.py <words>  -> the best 3-6 pages and their matching lines."""
import os
import sys

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")   # Windows consoles (cp1252) cannot print arrows
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
words = [w.lower() for w in sys.argv[1:]]
if not words:
    print(__doc__)
    sys.exit(0)
rows = []
for root, _, files in os.walk(os.path.join(HERE, "references")):
    for f in files:
        if not f.endswith(".md"):
            continue
        p = os.path.join(root, f)
        text = open(p, encoding="utf-8").read()
        lines = text.splitlines()
        title = lines[0].lower() if lines else ""
        keys = lines[1].lower() if len(lines) > 1 else ""
        low = text.lower()
        s = sum(4 * (w in title) + 3 * (w in keys) + 2 * (w in f.lower()) + min(low.count(w), 5) for w in words)
        if s > 0:
            hits = [l.strip() for l in lines[2:] if any(w in l.lower() for w in words)][:3]
            rows.append((s, os.path.relpath(p, HERE).replace("\\", "/"), lines[0] if lines else f, hits))
for s, rel, title, hits in sorted(rows, reverse=True)[:6]:
    print("%s  (%s)" % (rel, title.lstrip("# ")))
    for h in hits:
        print("    " + h[:160])
