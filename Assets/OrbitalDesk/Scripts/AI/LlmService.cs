using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace OrbitalDesk.AI
{
    public class LlmResult
    {
        public bool Ok;
        public string Text;
        public string Error;
        public string ServedBy;
    }

    /// <summary>
    /// Minimal Claude Messages API client (raw HTTPS via UnityWebRequest, which works under
    /// IL2CPP on Android). One non-streaming request per call; the key is sent only as the
    /// x-api-key header and is never logged.
    /// </summary>
    public class LlmService : MonoBehaviour
    {
        const string ApiVersion = "2026-10-21";
        const string FallbackBeta = "server-side-fallback-2026-07-01";

        [Serializable] class Msg { public string role; public string content; }
        [Serializable] class OutputConfig { public string effort; }

        [Serializable]
        class MessagesRequest
        {
            public string model;
            public int max_tokens;
            public string system;
            public List<Msg> messages;
            public OutputConfig output_config;
            // Server-side refusal fallback: the API retries a declined request on a
            // fallback model chosen by refusal category.
            public string fallbacks;
        }

        [Serializable] class Block { public string type; public string text; }
        [Serializable] class ApiError { public string type; public string message; }

        [Serializable]
        class MessagesResponse
        {
            public string model;
            public string stop_reason;
            public List<Block> content;
            public ApiError error;
        }

        public LlmConfig Config { get; private set; }

        void Awake()
        {
            ReloadConfig();
        }

        public void ReloadConfig()
        {
            Config = LlmConfig.Load();
            Debug.Log($"[OrbitalDesk] LLM config: key={(Config.HasKey ? "present" : "absent")}, source={Config.Source}, model={Config.Model}, effort={Config.Effort}");
        }

        public IEnumerator Ask(string system, string userMessage, Action<LlmResult> done)
        {
            if (Config == null || !Config.HasKey)
            {
                done(new LlmResult { Ok = false, Error = "No API key configured" });
                yield break;
            }

            var body = new MessagesRequest
            {
                model = Config.Model,
                max_tokens = Config.MaxTokens,
                system = system,
                messages = new List<Msg> { new Msg { role = "user", content = userMessage } },
                output_config = new OutputConfig { effort = Config.Effort },
                fallbacks = "default"
            };
            string json = JsonUtility.ToJson(body);

            using (var req = new UnityWebRequest(Config.Endpoint, UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.timeout = Config.TimeoutSeconds;
                req.SetRequestHeader("content-type", "application/json");
                req.SetRequestHeader("x-api-key", Config.ApiKey);
                req.SetRequestHeader("anthropic-version", ApiVersion);
                req.SetRequestHeader("anthropic-beta", FallbackBeta);

                yield return req.SendWebRequest();

                string raw = req.downloadHandler != null ? req.downloadHandler.text : null;
                MessagesResponse parsed = null;
                if (!string.IsNullOrEmpty(raw))
                {
                    try { parsed = JsonUtility.FromJson<MessagesResponse>(raw); }
                    catch (Exception) { parsed = null; }
                }

                if (req.result != UnityWebRequest.Result.Success)
                {
                    long code = req.responseCode;
                    string apiMsg = parsed?.error?.message;
                    string reason = code switch
                    {
                        401 => "API key rejected (401)",
                        403 => "API key not permitted (403)",
                        404 => "Model or endpoint not found (404)",
                        429 => "Rate limited (429) - try again shortly",
                        529 => "API overloaded (529) - try again shortly",
                        0 => "Network unavailable: " + req.error,
                        _ => $"HTTP {code}"
                    };
                    if (!string.IsNullOrEmpty(apiMsg) && code != 0) reason += ": " + Truncate(apiMsg, 140);
                    Debug.LogWarning("[OrbitalDesk] Claude request failed: " + reason);
                    done(new LlmResult { Ok = false, Error = reason });
                    yield break;
                }

                if (parsed == null)
                {
                    done(new LlmResult { Ok = false, Error = "Unreadable response from API" });
                    yield break;
                }

                if (parsed.stop_reason == "refusal")
                {
                    done(new LlmResult { Ok = false, Error = "The model declined this request" });
                    yield break;
                }

                var sb = new StringBuilder();
                if (parsed.content != null)
                {
                    foreach (var block in parsed.content)
                    {
                        if (block != null && block.type == "text" && !string.IsNullOrEmpty(block.text))
                        {
                            if (sb.Length > 0) sb.Append('\n');
                            sb.Append(block.text);
                        }
                    }
                }

                string text = sb.ToString().Trim();
                if (text.Length == 0)
                {
                    done(new LlmResult { Ok = false, Error = "Empty response (stop: " + parsed.stop_reason + ")" });
                    yield break;
                }
                if (parsed.stop_reason == "max_tokens") text += "\n[reply cut short]";

                done(new LlmResult { Ok = true, Text = text, ServedBy = string.IsNullOrEmpty(parsed.model) ? Config.Model : parsed.model });
            }
        }

        static string Truncate(string s, int n)
        {
            s = OrbitalDesk.TextSanitizer.ToAscii(s);
            return s.Length <= n ? s : s.Substring(0, n) + "...";
        }
    }
}
