using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Nextra.Engine
{
    /// Local, per-user memory. UserDocs/preferences.md and rules.md are small and read every session;
    /// mistakes.log is raw and append-only; library/ holds good scripts. Rules only change through
    /// `compact` → user approval → `set_rules`; the shorthand grammar itself is never self-modified.
    public static class Memory
    {
        public const int PrefsCap = 1500, RulesCap = 2000;

        public static string Dir
        {
            get
            {
                var d = EngineConfig.Str("memory_dir", null) ?? Path.Combine(Entry.AppDir, "memory");
                Directory.CreateDirectory(d);
                Directory.CreateDirectory(Path.Combine(d, "library"));
                return d;
            }
        }

        static string P(string f) => Path.Combine(Dir, f);
        public static string Read(string f) => File.Exists(P(f)) ? File.ReadAllText(P(f)) : "";

        public static void AutoLog(string kind, string sig, string note = null, string fix = null)
        {
            try
            {
                var o = new JsonObject { ["t"] = DateTime.Now.ToString("s"), ["kind"] = kind, ["sig"] = sig };
                if (note != null) o["note"] = note;
                if (fix != null) o["fix"] = fix;
                File.AppendAllText(P("mistakes.log"), o.ToJsonString() + "\n");
                Entry.State["mem.lastsig"] = sig;
            }
            catch { }
        }

        static List<JsonObject> Mistakes()
        {
            var res = new List<JsonObject>();
            if (!File.Exists(P("mistakes.log"))) return res;
            foreach (var l in File.ReadLines(P("mistakes.log")))
            {
                try { if (JsonNode.Parse(l) is JsonObject o) res.Add(o); } catch { }
            }
            return res;
        }

        /// One-time hint when the error just logged has happened 3+ times and no rule mentions it yet.
        public static string RecurringHint()
        {
            if (!Entry.State.TryGetValue("mem.lastsig", out var s) || !(s is string sig)) return null;
            Entry.State.Remove("mem.lastsig");
            var key = "mem.hinted." + sig;
            if (Entry.State.ContainsKey(key)) return null;
            int n = Mistakes().Count(m => (string)m["sig"] == sig);
            if (n < 3) return null;
            Entry.State[key] = true;
            return $"recurring mistake ({n}x): {sig}. After fixing, record the lesson: memory {{action:'log_mistake', text, fix}}; later memory {{action:'compact'}}.";
        }

        public static string Session()
        {
            var sb = new StringBuilder();
            var rules = Read("rules.md").Trim();
            try { sb.AppendLine(UserDocs.Session()); } catch (Exception e) { sb.AppendLine("(user folder unreadable: " + e.Message + ")"); }
            sb.AppendLine("## rules (learned, user-approved)\n" + (rules.Length > 0 ? rules : "(none)"));
            sb.AppendLine("## library");
            sb.AppendLine(Library.Index(null, 40));
            var groups = Mistakes().GroupBy(m => (string)m["sig"]).Where(g => g.Count() >= 2 && !rules.Contains(g.Key)).OrderByDescending(g => g.Count()).Take(5).ToList();
            if (groups.Count > 0)
            {
                sb.AppendLine("## recurring mistakes not yet in rules");
                foreach (var g in groups) sb.AppendLine($"- {g.Count()}x {g.Key}");
            }
            return sb.ToString().TrimEnd();
        }

        public static string SavePref(string text)
        {
            return UserDocs.SavePreference(text);
        }

        public static string SetFile(string file, string text, int cap)
        {
            text = (text ?? "").Trim() + "\n";
            if (text.Length > cap) throw new NxError($"{file} would be {text.Length} chars (cap {cap})", "merge similar items, drop stale ones, keep each line one rule");
            if (File.Exists(P(file))) File.Copy(P(file), P(file + ".bak"), true);
            File.WriteAllText(P(file), text);
            return $"{file} saved ({text.Length}/{cap} chars)";
        }

        public static string Compact()
        {
            var ms = Mistakes();
            var sb = new StringBuilder();
            sb.AppendLine($"mistakes.log: {ms.Count} entries. Grouped (count · signature · latest fix/note):");
            foreach (var g in ms.GroupBy(m => (string)m["sig"]).OrderByDescending(g => g.Count()).Take(25))
            {
                var last = g.Last();
                var fix = (string)last["fix"] ?? (string)last["note"];
                sb.AppendLine($"- {g.Count()}x [{last["kind"]}] {g.Key}" + (fix != null ? $" → {Fmt.Trunc(fix, 120)}" : ""));
            }
            sb.AppendLine("current rules.md:");
            sb.AppendLine(Read("rules.md").Trim() is var rr && rr.Length > 0 ? rr : "(empty)");
            sb.AppendLine($"Next: draft ≤ {RulesCap} chars of short imperative rules (merge with the current ones), SHOW them to the user, and only after approval call memory {{action:'set_rules', text}}. The raw log is kept.");
            return sb.ToString().TrimEnd();
        }
    }

    public static class MemoryTool
    {
        public static void Run(Args a, Reply r)
        {
            var action = (a.Str("action", "list") ?? "list").ToLowerInvariant();
            switch (action)
            {
                case "list": case "session":
                    Gh.PluginDocs.NewSession();      // a new conversation starts here: plug-in rules are shown again
                    r.Line(Memory.Session());
                    break;
                case "save_pref": r.Line(Memory.SavePref(Req(a, "text"))); break;
                case "set_prefs": r.Line(UserDocs.SetPreferences(Req(a, "text"))); break;
                case "set_rules": r.Line(Memory.SetFile("rules.md", Req(a, "text"), Memory.RulesCap)); break;
                case "log_mistake":
                    Memory.AutoLog(a.Str("kind", "manual"), Fmt.Trunc(Req(a, "text"), 160), null, a.Str("fix", null));
                    r.Line("logged");
                    break;
                case "compact": r.Line(Memory.Compact()); break;
                case "init": r.Line("user folder " + UserDocs.Dir); break;   // host at startup / NextraFolder command
                // the user's own folder: only when the user asks ("save this as my workflow / my Karamba rules")
                case "save_workflow": r.Line(UserDocs.SaveWorkflow(Req(a, "name"), Req(a, "text"), a.Str("when", null))); break;
                case "save_guide": r.Line(UserDocs.SaveGuide(Req(a, "name"), Req(a, "text"))); break;
                case "save_script":
                    r.Line(Library.Save(Req(a, "name"), Req(a, "code"), a.Str("lang", "py"), a.Str("doc", null)));
                    break;
                case "read_script":
                case "read":
                    {
                        var p = Library.Find(Req(a, "name"), out _);
                        var lines = File.ReadAllLines(p);
                        int from = Math.Max(1, a.Int("from", 1)), to = Math.Min(lines.Length, a.Int("to", lines.Length));
                        r.Line($"{p} ({lines.Length} lines)");
                        for (int i = from; i <= to; i++) r.Line($"{i,4}| {lines[i - 1]}");
                        break;
                    }
                case "delete_script":
                    {
                        var p = Library.Find(Req(a, "name"), out _);
                        if (!p.StartsWith(Memory.Dir, StringComparison.OrdinalIgnoreCase)) throw new NxError("only scripts in the memory library can be deleted", p);
                        File.Delete(p);
                        r.Line("deleted " + p);
                        break;
                    }
                default:
                    throw new NxError($"memory action '{action}' unknown",
                        "actions: list | save_pref | set_prefs | log_mistake | compact | set_rules | save_script | read_script | delete_script | save_workflow | save_guide");
            }
        }

        static string Req(Args a, string k) => a.Str(k, null) ?? throw new NxError($"'{k}' is required for this action");
    }

    /// Script library: the memory library plus any folders the user points at (config library_dirs)
    /// plus `.nextra/library` and `scripts/` next to the open .3dm. Only an index goes to the LLM.
    public static class Library
    {
        public static List<string> Dirs()
        {
            var dirs = new List<string> { Path.Combine(Memory.Dir, "library") };
            try { dirs.Add(UserDocs.Scripts); } catch { }
            dirs.AddRange(EngineConfig.List("library_dirs"));
            var docPath = Rhino.RhinoDoc.ActiveDoc?.Path;
            if (!string.IsNullOrEmpty(docPath))
            {
                var d = Path.GetDirectoryName(docPath);
                dirs.Add(Path.Combine(d, ".nextra", "library"));
                dirs.Add(Path.Combine(d, "scripts"));
            }
            return dirs.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// the script files; `dir` = only that folder (the assistant's "your own functions" folder); a file whose name starts with
        /// "_" (a template, a helper module) is not a function and is left out
        static IEnumerable<string> Files(string dir = null) => (dir != null ? (Directory.Exists(dir) ? new List<string> { dir } : new List<string>()) : Dirs()).SelectMany(d =>
            Directory.EnumerateFiles(d, "*.*", SearchOption.AllDirectories).Where(f => (f.EndsWith(".py") || f.EndsWith(".cs")) && !Path.GetFileName(f).StartsWith("_") && !f.Contains("__pycache__")).Take(400));

        static readonly string[] HeaderKeys = { "what", "args", "returns", "cost", "pros", "cons", "when" };
        static readonly Regex HeaderLine = new Regex(@"^(what|args|returns|cost|pros|cons|when)\s*:\s*(.*)$", RegexOptions.IgnoreCase);

        /// the function header of the template (skill/nextra/functions/_TEMPLATE.py): "key: value" lines in the leading docstring
        /// or comment block; indented lines continue the key above (args). Empty when the file has no such header.
        public static Dictionary<string, string> Header(string path)
        {
            var h = new Dictionary<string, string>();
            try
            {
                string key = null;
                foreach (var raw in File.ReadLines(path).Take(60))
                {
                    var t = raw.Trim().TrimStart('#', '/').Trim();
                    bool quote = t.StartsWith("\"\"\"") || t.EndsWith("\"\"\"");
                    t = t.Replace("\"\"\"", "").Trim();
                    var m = HeaderLine.Match(t);
                    if (m.Success) { key = m.Groups[1].Value.ToLowerInvariant(); h[key] = m.Groups[2].Value.Trim(); }
                    else if (key != null && t.Length > 0 && raw.Length - raw.TrimStart(' ', '\t', '#').Length >= 2) h[key] = h[key] + "\n  " + t;
                    else if (h.Count > 0 && (t.Length > 0 || quote)) break;     // past the header
                    if (quote && h.Count > 0 && !m.Success) break;
                }
            }
            catch { }
            return h;
        }

        /// light / medium / heavy from the header's cost (its first word)
        static string CostWord(Dictionary<string, string> h) => h.TryGetValue("cost", out var c) ? Regex.Match(c, @"^\w+").Value.ToLowerInvariant() : "";

        public static string Summary(string path)
        {
            var hd = Header(path);
            if (hd.TryGetValue("what", out var what) && what.Length > 0) { var cw = CostWord(hd); return Fmt.Trunc(what, 110) + (cw.Length > 0 ? $" [{cw}]" : ""); }
            try
            {
                var lines = File.ReadLines(path).Take(25).ToList();
                foreach (var l in lines)
                {
                    var t = l.Trim().Trim('"', '\'', '#', '/', '*', ' ');
                    if (t.Length > 3 && !t.StartsWith("!") && !t.StartsWith("r:") && !t.StartsWith("import") && !t.StartsWith("using") && !t.StartsWith("from ") && !t.StartsWith("venv") && !t.StartsWith("requirements") && !t.StartsWith("env"))
                        return Fmt.Trunc(t, 90);
                }
            }
            catch { }
            return "";
        }

        public static string Index(string filter, int max, string dir = null)
        {
            var sb = new StringBuilder();
            int n = 0;
            foreach (var f in Files(dir))
            {
                var name = Path.GetFileNameWithoutExtension(f);
                var sum = Summary(f);
                if (!string.IsNullOrEmpty(filter) && !Fmt.Like(name + " " + sum, filter)) continue;
                if (n++ >= max) { sb.AppendLine("…"); break; }
                sb.AppendLine($"- {name}{Path.GetExtension(f)}: {sum}");
            }
            if (n == 0) sb.Append(string.IsNullOrEmpty(filter) ? "(empty) dirs: " + (dir ?? string.Join("; ", Dirs())) : $"(no script matches '{filter}')");
            return sb.ToString().TrimEnd();
        }

        public static void Query(Args a, Reply r)
        {
            var name = a.Str("name", null);
            var dir = a.Str("dir", null);
            // template: the function template shipped with the plug-in (skill/nextra/functions/_TEMPLATE.py); with `dir`, a copy is
            // put there (never over an existing one) so the person starts from it
            if (a.Bool("template", false))
            {
                var sd = DocsStore.Dir();
                var tpl = sd == null ? null : Directory.EnumerateFiles(sd, "_TEMPLATE.py", SearchOption.AllDirectories).FirstOrDefault();
                if (tpl == null) throw new NxError("the function template was not found with the plug-in's guides");
                if (dir == null) { r.Line(tpl); r.Line(File.ReadAllText(tpl)); return; }
                Directory.CreateDirectory(dir);
                var to = Path.Combine(dir, "_TEMPLATE.py");
                if (File.Exists(to)) { r.Line($"the template is already there: {to}"); return; }
                File.Copy(tpl, to);
                r.Line($"template copied: {to} (copy it to a new name without the leading _, fill in the header and the code)");
                return;
            }
            if (name != null)
            {
                var p = Find(name, out _, dir);
                // header: only what the function does, its args, cost … (the template's header), not the code
                var hd = Header(p);
                if (a.Bool("header", false) && hd.Count > 0)
                {
                    r.Line($"{Path.GetFileNameWithoutExtension(p)} ({p})");
                    foreach (var k in HeaderKeys) if (hd.TryGetValue(k, out var v)) r.Line($"{k}: {v}");
                    return;
                }
                r.Line($"{p}\n" + File.ReadAllText(p));
                return;
            }
            r.Line("library dirs: " + (dir ?? string.Join("; ", Dirs())));
            r.Line(Index(a.Str("filter", null), a.Int("limit", 60), dir));
            r.Line("run one: run {lib:'name', args:{…}} · read: query {scope:'library', name} (header:true = what / args / cost only)");
        }

        public static string Find(string name, out string lang, string dir = null)
        {
            if (File.Exists(name)) { lang = name.EndsWith(".cs") ? "cs" : "py"; return name; }
            var n = Path.GetFileNameWithoutExtension(name);
            var hits = Files(dir).Where(f => Path.GetFileNameWithoutExtension(f).Equals(n, StringComparison.OrdinalIgnoreCase)).ToList();
            if (hits.Count == 0)
            {
                var near = Files(dir).Select(Path.GetFileNameWithoutExtension).Where(x => x.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0).Take(5);
                throw new NxError($"library script '{name}' not found", "similar: " + string.Join(", ", near) + " · list: query {scope:'library'}");
            }
            lang = hits[0].EndsWith(".cs") ? "cs" : "py";
            return hits[0];
        }

        public static string Save(string name, string code, string lang, string doc)
        {
            name = Regex.Replace(name.Trim(), @"[^\w\-]", "_");
            var ext = lang == "cs" ? ".cs" : ".py";
            var path = Path.Combine(Memory.Dir, "library", name + ext);
            if (!string.IsNullOrEmpty(doc) && !code.TrimStart().StartsWith(lang == "cs" ? "//" : "\"\"\""))
                code = lang == "cs" ? "// " + doc.Replace("\n", "\n// ") + "\n" + code : "\"\"\"" + doc + "\"\"\"\n" + code;
            bool existed = File.Exists(path);
            if (existed) File.Copy(path, path + ".bak", true);
            File.WriteAllText(path, code);
            return $"{(existed ? "updated" : "saved")} library script '{name}{ext}'" + (string.IsNullOrEmpty(doc) && Summary(path).Length == 0 ? " (tip: add a one-line docstring so the index can describe it)" : "");
        }
    }

    /// Serves the skill docs (same files as the Claude skill) to any LLM via query scope:'docs'.
    public static class DocsStore
    {
        internal static string Dir()
        {
            var d = EngineConfig.Str("skill_dir", null);
            if (!string.IsNullOrEmpty(d) && Directory.Exists(d)) return d;
            var p = Path.Combine(Entry.AppDir, "skill");
            if (Directory.Exists(p)) return p;
            // installed package: skill/ sits next to the plug-in
            if (Entry.State != null && Entry.State.TryGetValue("host.dir", out var hd) && hd is string hs && Directory.Exists(Path.Combine(hs, "skill"))) return Path.Combine(hs, "skill");
            return null;
        }

        public static void Query(Args a, Reply r)
        {
            var dir = Dir() ?? throw new NxError("docs folder not found", "set skill_dir in %APPDATA%/NextraRhinoGh/config.json");
            var files = Directory.EnumerateFiles(dir, "*.md", SearchOption.AllDirectories).ToList();
            // the user's folder (Documents\Nextra) comes first: its plug-in guides shadow the bundled ones
            var user = new List<(string file, string rel)>();
            try
            {
                if (File.Exists(UserDocs.Preferences)) user.Add((UserDocs.Preferences, "preferences.md"));
                user.AddRange(UserDocs.WorkflowFiles().Select(f => (f, "workflows/" + Path.GetFileName(f))));
                user.AddRange(UserDocs.PluginFiles().Select(f => (f, "plugins/" + Path.GetFileName(f))));
            }
            catch { }
            var legacy = Path.Combine(Memory.Dir, "plugins");
            if (Directory.Exists(legacy)) user.AddRange(Directory.EnumerateFiles(legacy, "*.md").Select(f => (f, "plugins/" + Path.GetFileName(f))));
            var relOf = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (f, rel) in user) relOf[f] = rel;
            files.InsertRange(0, user.Select(u => u.file));
            string Rel(string f) => relOf.TryGetValue(f, out var rr) ? rr : Path.GetRelativePath(dir, f).Replace('\\', '/');
            var topic = a.Str("filter", a.Str("topic", null));
            if (string.IsNullOrEmpty(topic))
            {
                foreach (var f in files.Where(f => !Path.GetFileName(f).StartsWith("_")))
                {
                    var text = File.ReadAllText(f);
                    var head = UserDocs.Meta(text, "description") ?? UserDocs.Meta(text, "when") ?? text.Split('\n').FirstOrDefault(l => l.StartsWith("# ")) ?? "";
                    r.Line($"- {Rel(f)}{(relOf.ContainsKey(f) ? " (yours)" : "")}: {Fmt.Trunc(head.TrimStart('#', ' '), 100)}");
                }
                r.Line("read: query {scope:'docs', filter:'shorthand'} or 'shorthand#Slider' or a keyword · API reference: query {scope:'api'}");
                return;
            }
            string section = null;
            if (topic.Contains('#')) { section = topic.Substring(topic.IndexOf('#') + 1); topic = topic.Substring(0, topic.IndexOf('#')); }
            var t2 = topic.EndsWith(".md") ? topic : topic + ".md";
            var file = files.FirstOrDefault(f => Rel(f).Equals(t2, StringComparison.OrdinalIgnoreCase))
                       ?? files.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f).Equals(topic, StringComparison.OrdinalIgnoreCase));
            if (file != null && section == null) { r.Line(File.ReadAllText(file)); return; }
            // section or keyword search across files
            string kw = section ?? topic;
            int hits = 0;
            foreach (var f in file != null ? new List<string> { file } : files)
            {
                var lines = File.ReadAllLines(f);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (!lines[i].StartsWith("#") || lines[i].IndexOf(kw, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    int lvl = lines[i].TakeWhile(c => c == '#').Count();
                    int j = i + 1;
                    while (j < lines.Length && !(lines[j].StartsWith("#") && lines[j].TakeWhile(c => c == '#').Count() <= lvl)) j++;
                    r.Line($"[{Path.GetFileName(f)}]\n" + string.Join("\n", lines.Skip(i).Take(Math.Min(j - i, 60))));
                    if (++hits >= 3) return;
                }
            }
            if (hits == 0) r.Line($"no doc section matches '{kw}'. Files: " + string.Join(", ", files.Select(Path.GetFileNameWithoutExtension)));
        }
    }
}
