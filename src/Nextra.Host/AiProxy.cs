using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Nextra.Host
{
    /// The assistant page's only way to the AI providers (the same rules as nextra.structuralweb's ai_proxy.py):
    /// the page names a provider and an endpoint; this adds the person's key (KeyStore) and forwards it. In-process only:
    /// nothing is added to the 127.0.0.1 server, so no other program can spend the key.
    /// - Endpoints: an exact list per provider. The upstream URL is a constant base plus the matched entry, never the path as sent.
    /// - Keys are never returned; anything key-like in an error body is masked.
    /// - Always called off the UI thread (HttpClient, up to 5 min for long reasoning calls).
    static class AiProxy
    {
        class Prov { public string Upstream; public HashSet<string> Endpoints; }

        static readonly Dictionary<string, Prov> Providers = new Dictionary<string, Prov>
        {
            ["openai"] = new Prov { Upstream = "https://api.openai.com/v1/", Endpoints = new HashSet<string> { "GET models", "POST responses", "POST chat/completions", "POST decisions" } },
            // Gemini chat and models through Google's OpenAI-compatible endpoint; decisions through Gemini's own Decisions API
            ["gemini"] = new Prov { Upstream = "https://generativelanguage.googleapis.com/v1beta/openai/", Endpoints = new HashSet<string> { "GET models", "POST chat/completions", "POST decisions" } },
            ["jev"] = new Prov { Upstream = "https://api.typesafe.ai/v1/", Endpoints = new HashSet<string> { "POST systemone" } },
            ["anthropic"] = new Prov { Upstream = "https://api.anthropic.com/v1/", Endpoints = new HashSet<string> { "GET models", "POST messages" } },
        };
        const string GeminiNative = "https://generativelanguage.googleapis.com/v1beta/";
        static readonly Regex KeyLike = new Regex(@"(sk-|AIza|Bearer\s+)[\w\-]{6,}", RegexOptions.Compiled);
        const int MaxBody = 8 * 1024 * 1024;     // pictures as data URLs fit; anything larger is refused

        static readonly HttpClient Http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) { Timeout = TimeSpan.FromMinutes(5) };

        public class Reply { public int Status; public string Body; public string ContentType = "application/json"; public string RetryAfter; }

        /// Anthropic beta flags the page may ask for (sent as the anthropic-beta header; anything else is dropped)
        static readonly HashSet<string> AnthropicBetas = new HashSet<string> { "server-side-fallback-2026-07-01" };

        public static async Task<Reply> Forward(string provider, string method, string path, string body, CancellationToken ct = default, string beta = null)
        {
            method = (method ?? "GET").ToUpperInvariant();
            path = (path ?? "").Trim('/');
            if (!Providers.TryGetValue(provider ?? "", out var prov) || !prov.Endpoints.Contains(method + " " + path))
                return Error(404, "not_allowed", $"{provider} {method} {path} is not an assistant endpoint");
            var key = KeyStore.Get(provider);
            if (string.IsNullOrEmpty(key))
                return Error(401, "no_key", $"no {KeyStore.Label(provider)} key saved: run NextraDecisionApi to add one");
            if (body != null && body.Length > MaxBody) return Error(413, "too_large", "the request is too large");

            bool native = provider == "gemini" && path == "decisions";
            var url = (native ? GeminiNative : prov.Upstream) + path;
            using var req = new HttpRequestMessage(new HttpMethod(method), url);
            if (native) req.Headers.Add("x-goog-api-key", key);
            else if (provider == "anthropic")
            {
                req.Headers.TryAddWithoutValidation("x-api-key", key);
                req.Headers.TryAddWithoutValidation("anthropic-version", "2023-06-01");
                var flags = (beta ?? "").Split(',').Select(x => x.Trim()).Where(AnthropicBetas.Contains).ToArray();
                if (flags.Length > 0) req.Headers.TryAddWithoutValidation("anthropic-beta", string.Join(",", flags));
            }
            else req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key);
            if (method == "POST") req.Content = new StringContent(body ?? "{}", Encoding.UTF8, "application/json");
            try
            {
                using var res = await Http.SendAsync(req, ct).ConfigureAwait(false);
                var text = await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                var r = new Reply { Status = (int)res.StatusCode, Body = res.IsSuccessStatusCode ? text : Mask(text) };
                if (res.Content.Headers.ContentType != null) r.ContentType = res.Content.Headers.ContentType.ToString();
                if (res.Headers.RetryAfter?.Delta != null) r.RetryAfter = ((int)res.Headers.RetryAfter.Delta.Value.TotalSeconds).ToString();
                return r;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return Error(499, "cancelled", "cancelled"); }
            catch (Exception e) { return Error(502, "network", $"could not reach {KeyStore.Label(provider)}: {Mask(e.Message)}"); }
        }

        static string Mask(string s) => KeyLike.Replace(s ?? "", m => m.Groups[1].Value + "…");

        static Reply Error(int status, string code, string message) => new Reply
        {
            Status = status,
            Body = System.Text.Json.JsonSerializer.Serialize(new { error = new { code, message } }),
        };

        /// "Check keys": the cheapest call that proves the key works (a model list, or one tiny decision for Jev).
        public static async Task<string> Check(string provider)
        {
            if (!KeyStore.Has(provider)) return "no key";
            Reply r;
            if (provider == "jev")
                r = await Forward("jev", "POST", "systemone", "{\"model\":\"jev-latest\",\"state\":{\"request\":\"move the curve 2 m in x\"},\"questions\":{\"fn\":{\"type\":\"choice\",\"instructions\":\"Which function?\",\"criteria\":{\"move\":null,\"copy\":null}}}}").ConfigureAwait(false);
            else
                r = await Forward(provider, "GET", "models", null).ConfigureAwait(false);
            if (r.Status == 200) return "works";
            try
            {
                var j = System.Text.Json.Nodes.JsonNode.Parse(r.Body);
                var msg = (string)(j?["error"]?["message"] ?? j?[0]?["error"]?["message"]);
                return $"refused ({r.Status}){(msg != null ? ": " + Short(msg) : "")}";
            }
            catch { return $"refused ({r.Status})"; }
        }

        static string Short(string s) => s.Length > 120 ? s.Substring(0, 120) + "…" : s;

        /// the default transcription model per provider (the person can type another in the settings)
        /// the providers' own speech-to-text models (checked on their docs 2026-11-28, U10): OpenAI gpt-transcribe (gpt-4o-mini-transcribe,
        /// gpt-4o-transcribe and whisper-1 shut down 2027-02-26); Gemini gemini-3.5-transcribe (a transcription model, not a chat model)
        public static string DefaultTranscribeModel(string provider) => provider == "gemini" ? "gemini-3.5-transcribe" : "gpt-transcribe";

        /// Speech to text for the panel's microphone (user 2026-11-28): the recorded audio goes straight to the chosen provider with
        /// the person's key. OpenAI: /audio/transcriptions (multipart). Gemini: generateContent with the audio inline. Returns the text,
        /// or throws with a plain reason.
        public static async Task<string> Transcribe(string provider, string model, byte[] audio, string mime, CancellationToken ct = default)
        {
            if (provider != "openai" && provider != "gemini") throw new InvalidOperationException($"{provider} does not transcribe here (OpenAI or Gemini)");
            var key = KeyStore.Get(provider);
            if (string.IsNullOrEmpty(key)) throw new InvalidOperationException($"no {KeyStore.Label(provider)} key saved: add one in the settings");
            if (audio == null || audio.Length == 0) throw new InvalidOperationException("nothing was recorded");
            if (audio.Length > 24 * 1024 * 1024) throw new InvalidOperationException("the recording is too long (more than 24 MB)");
            model = string.IsNullOrWhiteSpace(model) ? DefaultTranscribeModel(provider) : model.Trim();
            mime = string.IsNullOrWhiteSpace(mime) ? "audio/webm" : mime.Split(';')[0].Trim();
            HttpRequestMessage req;
            if (provider == "openai")
            {
                req = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/audio/transcriptions");
                req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key);
                var form = new MultipartFormDataContent();
                var file = new ByteArrayContent(audio);
                file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(mime);
                var ext = mime.Contains("wav") ? "wav" : mime.Contains("mp4") || mime.Contains("m4a") ? "m4a" : mime.Contains("ogg") ? "ogg" : mime.Contains("mpeg") ? "mp3" : "webm";
                form.Add(file, "file", "speech." + ext);
                form.Add(new StringContent(model), "model");
                // numbers as digits: Quick reads "100", not "one hundred" (U6: a spelled-out size was asked back)
                form.Add(new StringContent("A request to change a 3D model, for example: Move the box 500 up. Make 3 columns 2.5 m apart."), "prompt");
                req.Content = form;
            }
            else
            {
              if (model.IndexOf("transcribe", StringComparison.OrdinalIgnoreCase) >= 0)
              {
                // Gemini's transcription models: the Interactions API, the audio inline (no instruction: the model only transcribes)
                req = new HttpRequestMessage(HttpMethod.Post, GeminiNative + "interactions");
                req.Headers.Add("x-goog-api-key", key);
                var ib = new System.Text.Json.Nodes.JsonObject
                {
                    ["model"] = model,
                    ["input"] = new System.Text.Json.Nodes.JsonArray(new System.Text.Json.Nodes.JsonObject { ["type"] = "audio", ["data"] = Convert.ToBase64String(audio), ["mime_type"] = mime }),
                };
                req.Content = new StringContent(ib.ToJsonString(), Encoding.UTF8, "application/json");
              }
              else
              {
                // a general Gemini model typed by the person: generateContent with the instruction
                req = new HttpRequestMessage(HttpMethod.Post, GeminiNative + "models/" + Uri.EscapeDataString(model) + ":generateContent");
                req.Headers.Add("x-goog-api-key", key);
                var body = new System.Text.Json.Nodes.JsonObject
                {
                    ["contents"] = new System.Text.Json.Nodes.JsonArray(new System.Text.Json.Nodes.JsonObject
                    {
                        ["parts"] = new System.Text.Json.Nodes.JsonArray(
                            new System.Text.Json.Nodes.JsonObject { ["text"] = "Transcribe this recording word for word, writing numbers as digits (100, 2.5, 3000). Reply with the words only, nothing else." },
                            new System.Text.Json.Nodes.JsonObject { ["inline_data"] = new System.Text.Json.Nodes.JsonObject { ["mime_type"] = mime, ["data"] = Convert.ToBase64String(audio) } }),
                    }),
                };
                req.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
              }
            }
            using (req)
            {
                HttpResponseMessage res;
                try { res = await Http.SendAsync(req, ct).ConfigureAwait(false); }
                catch (Exception e) { throw new InvalidOperationException($"could not reach {KeyStore.Label(provider)}: {Mask(e.Message)}"); }
                using (res)
                {
                    var text = await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                    System.Text.Json.Nodes.JsonNode j = null;
                    try { j = System.Text.Json.Nodes.JsonNode.Parse(text); } catch { }
                    if (!res.IsSuccessStatusCode)
                    {
                        var msg = (string)(j?["error"]?["message"]) ?? Short(Mask(text));
                        throw new InvalidOperationException($"{KeyStore.Label(provider)} refused ({(int)res.StatusCode}): {Short(Mask(msg))}" +
                            ((int)res.StatusCode == 404 || (msg ?? "").IndexOf("model", StringComparison.OrdinalIgnoreCase) >= 0 ? $". Check the transcription model name \"{model}\" in the settings." : ""));
                    }
                    if (provider == "openai") return ((string)j?["text"] ?? "").Trim();
                    // the Interactions API: the text parts of the model's output step
                    if (j?["steps"] is System.Text.Json.Nodes.JsonArray steps)
                        return string.Join(" ", steps.Where(st => (string)st?["type"] == "model_output")
                            .SelectMany(st => (st?["content"] as System.Text.Json.Nodes.JsonArray) ?? new System.Text.Json.Nodes.JsonArray())
                            .Where(c => (string)c?["type"] == "text").Select(c => ((string)c?["text"] ?? "").Trim()).Where(t => t.Length > 0)).Trim();
                    // Gemini: every text part of the answer (not only the first), never a thought; an empty answer says why
                    var cand = j?["candidates"]?[0];
                    var parts = (cand?["content"]?["parts"] as System.Text.Json.Nodes.JsonArray) ?? new System.Text.Json.Nodes.JsonArray();
                    var said = string.Join(" ", parts.Where(p => p?["thought"] == null || !(bool)p["thought"]).Select(p => ((string)p?["text"] ?? "").Trim()).Where(t => t.Length > 0));
                    if (said.Length == 0)
                    {
                        var why = (string)cand?["finishReason"] ?? (string)j?["promptFeedback"]?["blockReason"];
                        if (!string.IsNullOrEmpty(why) && why != "STOP") throw new InvalidOperationException($"Gemini gave no words (reason: {why})");
                    }
                    return said.Trim();
                }
            }
        }
    }
}
