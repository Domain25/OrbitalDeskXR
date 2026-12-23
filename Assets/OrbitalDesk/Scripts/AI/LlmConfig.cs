using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OrbitalDesk.AI
{
    public enum AssistantMode
    {
        Mock,
        Live
    }

    /// <summary>
    /// Runtime LLM configuration. No secret is ever stored in the project or the APK.
    /// Values are read, in order, from:
    ///   1. &lt;persistentDataPath&gt;/orbitaldesk.env   (device: /sdcard/Android/data/&lt;package&gt;/files/orbitaldesk.env, pushed with adb)
    ///   2. &lt;project&gt;/.env                          (Editor only; git-ignored)
    ///   3. Process environment variables              (Editor / desktop only)
    /// Without an API key the assistant runs in Mock mode.
    /// </summary>
    public class LlmConfig
    {
        public const string DefaultEndpoint = "https://api.anthropic.com/v1/messages";
        public const string DefaultModel = "claude-opus-5-5";
        public const string DefaultEffort = "low";

        public string ApiKey = "";
        public string Endpoint = DefaultEndpoint;
        public string Model = DefaultModel;
        public string Effort = DefaultEffort;
        public int MaxTokens = 4096;
        public int TimeoutSeconds = 60;
        public bool ForceMock;
        public string Source = "none";

        public bool HasKey => !string.IsNullOrEmpty(ApiKey);

        public string ModelDisplayName
        {
            get
            {
                if (Model == "claude-opus-5-5") return "Claude Opus 5.5";
                return Model;
            }
        }

        public static string DeviceEnvPath => Path.Combine(Application.persistentDataPath, "orbitaldesk.env");

        public static LlmConfig Load()
        {
            var cfg = new LlmConfig();
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            TryReadEnvFile(DeviceEnvPath, values, ref cfg.Source);
#if UNITY_EDITOR
            TryReadEnvFile(Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".env")), values, ref cfg.Source);
#endif
            foreach (var name in new[] { "ANTHROPIC_API_KEY", "ORBITALDESK_MODEL", "ORBITALDESK_EFFORT", "ORBITALDESK_MODE", "ORBITALDESK_ENDPOINT", "ORBITALDESK_MAX_TOKENS" })
            {
                if (values.ContainsKey(name)) continue;
                string v = null;
                try { v = Environment.GetEnvironmentVariable(name); } catch { /* not available on this platform */ }
                if (!string.IsNullOrEmpty(v))
                {
                    values[name] = v;
                    if (cfg.Source == "none") cfg.Source = "environment";
                }
            }

            if (values.TryGetValue("ANTHROPIC_API_KEY", out var key)) cfg.ApiKey = key.Trim();
            if (values.TryGetValue("ORBITALDESK_MODEL", out var model) && model.Trim().Length > 0) cfg.Model = model.Trim();
            if (values.TryGetValue("ORBITALDESK_EFFORT", out var effort) && effort.Trim().Length > 0) cfg.Effort = effort.Trim().ToLowerInvariant();
            if (values.TryGetValue("ORBITALDESK_ENDPOINT", out var endpoint) && endpoint.Trim().StartsWith("https://")) cfg.Endpoint = endpoint.Trim();
            if (values.TryGetValue("ORBITALDESK_MAX_TOKENS", out var mt) && int.TryParse(mt, out var maxTokens) && maxTokens > 0) cfg.MaxTokens = maxTokens;
            if (values.TryGetValue("ORBITALDESK_MODE", out var mode)) cfg.ForceMock = mode.Trim().Equals("mock", StringComparison.OrdinalIgnoreCase);

            return cfg;
        }

        static void TryReadEnvFile(string path, Dictionary<string, string> values, ref string source)
        {
            try
            {
                if (!File.Exists(path)) return;
                foreach (var raw in File.ReadAllLines(path))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    if (line.StartsWith("export ")) line = line.Substring(7).Trim();
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim().Trim('"', '\'');
                    if (!values.ContainsKey(k)) values[k] = v;
                }
                if (source == "none") source = Path.GetFileName(path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[OrbitalDesk] Could not read " + Path.GetFileName(path) + ": " + e.Message);
            }
        }
    }
}
