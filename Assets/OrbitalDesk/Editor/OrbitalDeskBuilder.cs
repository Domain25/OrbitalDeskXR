using System;
using System.Collections.Generic;
using System.IO;
using ByteDance.PICO.SpatialAdapter;
using OrbitalDesk.AI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OrbitalDesk.EditorTools
{
    /// <summary>
    /// Generates the OrbitalDeskXR scene and project settings from code so the layout is
    /// reproducible. Batch entry points:
    ///   -executeMethod OrbitalDesk.EditorTools.OrbitalDeskBuilder.Setup      (settings + scene)
    ///   -executeMethod OrbitalDesk.EditorTools.OrbitalDeskBuilder.BuildApk   (Android APK)
    /// </summary>
    public static class OrbitalDeskBuilder
    {
        const string Root = "Assets/OrbitalDesk";
        const string ScenePath = Root + "/Scenes/OrbitalDesk.unity";
        const string SpritePath = Root + "/Art/RoundedRect.png";
        const string FontPath = Root + "/Fonts/Inter-Regular.ttf";
        const string CameraConfigPath = Root + "/Settings/OrbitalDeskVolume.asset";
        const string RuntimeSettingsPath = "Assets/Settings/SpatialAdapterRuntimeSettings.asset";

        public const string ProductName = "OrbitalDeskXR";
        public const string PackageId = "com.orbitaldesk.xr";

        // 1 canvas unit = 0.5 mm.
        const float PX = 0.0005f;
        static readonly Vector3 VolumeSize = new Vector3(1.6f, 1.1f, 0.8f);

        static Font _font;
        static Sprite _rounded;

        // ------------------------------------------------------------------ entry points

        [MenuItem("OrbitalDesk/Rebuild Scene and Settings")]
        public static void Setup()
        {
            ApplyProjectSettings();
            BuildScene();
            Debug.Log("[OrbitalDeskBuilder] Setup complete: " + ScenePath);
        }

        [MenuItem("OrbitalDesk/Build Android APK")]
        public static void BuildApk()
        {
            string output = GetArg("-orbitalOut") ?? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "builds", "OrbitalDeskXR", "OrbitalDeskXR.apk"));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new Exception("Active build target is " + EditorUserBuildSettings.activeBuildTarget + ", expected Android.");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[OrbitalDeskBuilder] Build result: {s.result}, errors={s.totalErrors}, warnings={s.totalWarnings}, size={s.totalSize}, time={s.totalTime}, output={output}");
            if (s.result != BuildResult.Succeeded) throw new Exception("APK build failed: " + s.result);
        }

        static string GetArg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name) return args[i + 1];
            }
            return null;
        }

        // ------------------------------------------------------------------ settings

        static void ApplyProjectSettings()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = "OrbitalDesk";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            // The assistant calls the Claude API over HTTPS.
            PlayerSettings.Android.forceInternetPermission = true;

            var runtimeSettings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(RuntimeSettingsPath);
            if (runtimeSettings != null)
            {
                var so = new SerializedObject(runtimeSettings);
                var hover = so.FindProperty("m_autoAddUIHoverEffect");
                if (hover != null)
                {
                    hover.boolValue = true;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(runtimeSettings);
                }
                else
                {
                    Debug.LogWarning("[OrbitalDeskBuilder] m_autoAddUIHoverEffect not found; hover effect unchanged.");
                }
            }
            else
            {
                Debug.LogWarning("[OrbitalDeskBuilder] SpatialAdapter runtime settings not found at " + RuntimeSettingsPath);
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ assets

        static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        static Sprite EnsureRoundedSprite()
        {
            EnsureFolder(Root + "/Art");
            string full = Path.GetFullPath(SpritePath);
            if (!File.Exists(full))
            {
                const int size = 64;
                const float radius = 18f;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var px = new Color32[size * size];
                float half = size / 2f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float qx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                        float qy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                        float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                        float d = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                        byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d) * 255f);
                        px[y * size + x] = new Color32(255, 255, 255, a);
                    }
                }
                tex.SetPixels32(px);
                tex.Apply();
                File.WriteAllBytes(full, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(SpritePath, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = new Vector4(22, 22, 22, 22);
            importer.mipmapEnabled = false;
            importer.isReadable = true;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.format = TextureImporterFormat.RGBA32;
            importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        }

        /// <summary>
        /// PICO Spatial's exporter rejects dynamic fonts, so the UI font is imported with a
        /// fixed ASCII character set (Inter, SIL OFL 1.1 - see Fonts/Inter-OFL-LICENSE.txt).
        /// </summary>
        static Font EnsureStaticFont()
        {
            var importer = AssetImporter.GetAtPath(FontPath) as TrueTypeFontImporter;
            if (importer == null) throw new Exception("Font not found at " + FontPath);
            if (importer.fontTextureCase != FontTextureCase.ASCII || importer.fontSize != 64)
            {
                importer.fontTextureCase = FontTextureCase.ASCII;
                importer.fontSize = 64;
                importer.characterPadding = 2;
                importer.includeFontData = true;
                importer.SaveAndReimport();
            }
            var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null) throw new Exception("Could not load font " + FontPath);
            return font;
        }

        static ScriptableObject EnsureCameraConfig()
        {
            EnsureFolder(Root + "/Settings");
            var config = AssetDatabase.LoadAssetAtPath<SpatialCameraConfiguration>(CameraConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SpatialCameraConfiguration>();
                AssetDatabase.CreateAsset(config, CameraConfigPath);
            }
            var so = new SerializedObject(config);
            so.FindProperty("outputDimensions").vector3Value = VolumeSize;
            so.FindProperty("mode").enumValueIndex = 0; // Constrained (Shared Space window)
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            return config;
        }

        // ------------------------------------------------------------------ scene

        static void BuildScene()
        {
            EnsureFolder(Root + "/Scenes");
            _font = EnsureStaticFont();
            _rounded = EnsureRoundedSprite();
            var cameraConfig = EnsureCameraConfig();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Spatial camera: a Constrained volume that becomes the app's window in PICO OS 6.
            var camGo = new GameObject("Spatial Camera (Volume)");
            var spatialCamera = camGo.AddComponent<SpatialCamera>();
            var camSo = new SerializedObject(spatialCamera);
            camSo.FindProperty("Dimensions").vector3Value = VolumeSize;
            camSo.FindProperty("OutputConfiguration").objectReferenceValue = cameraConfig;
            camSo.FindProperty("OpenWindowOnLoad").boolValue = true;
            camSo.ApplyModifiedPropertiesWithoutUndo();

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(null);

            var appGo = new GameObject("OrbitalDeskApp");
            var app = appGo.AddComponent<OrbitalDeskApp>();
            appGo.AddComponent<SpatialInputRouter>();
            var llm = appGo.AddComponent<LlmService>();
            var layout = appGo.AddComponent<OrbitalLayout>();

            var ring = new GameObject("Orbit Ring").transform;
            ring.SetParent(appGo.transform, false);

            var aiCanvas = BuildAIPanel(ring, out var ai);
            var taskCanvas = BuildTaskPanel(ring, out var tasks);
            var focusCanvas = BuildFocusPanel(ring, out var focus);
            layout.panels = new Transform[] { aiCanvas, taskCanvas, focusCanvas };

            // Place panels in edit mode too, so the scene view and export match runtime.
            for (int i = 0; i < 3; i++)
            {
                float a = layout.slotAngles[i] * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                layout.panels[i].localPosition = layout.ringCenter + dir * layout.radius;
                layout.panels[i].localRotation = Quaternion.LookRotation(dir, Vector3.up);
            }

            BuildDock(appGo.transform, app);
            var keyboard = BuildKeyboard(appGo.transform);

            app.layout = layout;
            app.ai = ai;
            app.tasks = tasks;
            app.focus = focus;
            app.keyboard = keyboard;
            app.llm = llm;

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("Failed to save " + ScenePath);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ panels

        static RectTransform BuildAIPanel(Transform ring, out AIAssistantPanel panel)
        {
            var canvas = Panel("AI Assistant Panel", ring, "AI ASSISTANT", OrbitalTheme.Accent);
            panel = canvas.gameObject.AddComponent<AIAssistantPanel>();

            panel.modeButton = Btn("Mode", canvas, 540, 34, 280, 62, "MODE: MOCK", 24, "mode");
            panel.modeButton.activeColor = new Color32(70, 52, 150, 255);

            panel.promptField = Field("Prompt", canvas, 40, 116, 780, 130, "Tap here, then type a prompt with the keyboard...", 28, false, 280, 150);
            panel.promptField.displayName = "AI prompt";

            panel.sendButton = Btn("Send", canvas, 40, 262, 380, 74, "Send to AI", 28, "send", OrbitalTheme.AccentDeep);
            panel.clearButton = Btn("Clear", canvas, 440, 262, 380, 74, "Clear", 28, "clear");

            Txt("Quick Label", canvas, 40, 350, 780, 34, "QUICK ACTIONS", 22, OrbitalTheme.Accent2);
            panel.summarizeButton = Btn("Summarize", canvas, 40, 388, 250, 80, "Summarize Tasks", 24, "summarize");
            panel.planButton = Btn("Plan", canvas, 305, 388, 250, 80, "Plan Focus", 24, "plan");
            panel.draftButton = Btn("Draft", canvas, 570, 388, 250, 80, "Draft Reply", 24, "draft");

            panel.statusText = Txt("Status", canvas, 40, 482, 780, 36, "Ready", 22, OrbitalTheme.TextSecondary);

            var responseBg = UI("Response Box", canvas, 40, 524, 780, 386);
            Img(responseBg, OrbitalTheme.FieldBg);
            panel.responseText = Txt("Response", canvas, 62, 538, 736, 358, "Hi! I'm your orbital copilot.", 26, OrbitalTheme.TextPrimary, TextAnchor.UpperLeft);

            panel.actionsText = Txt("Agent Actions", canvas, 40, 920, 560, 90, AIAssistantPanel.ActionsHint, 21, OrbitalTheme.Success, TextAnchor.UpperLeft);
            panel.prevPage = Btn("Prev Page", canvas, 610, 924, 64, 60, "<", 30, "prev");
            panel.pageLabel = Txt("Page", canvas, 676, 924, 80, 60, "1 / 1", 22, OrbitalTheme.TextSecondary, TextAnchor.MiddleCenter);
            panel.nextPage = Btn("Next Page", canvas, 756, 924, 64, 60, ">", 30, "next");
            return canvas;
        }

        static RectTransform BuildTaskPanel(Transform ring, out TaskOrbitPanel panel)
        {
            var canvas = Panel("Task Orbit Panel", ring, "TASK ORBIT", OrbitalTheme.Success);
            panel = canvas.gameObject.AddComponent<TaskOrbitPanel>();

            panel.counter = Txt("Counter", canvas, 460, 34, 360, 62, "0 open", 24, OrbitalTheme.TextSecondary, TextAnchor.MiddleRight);
            panel.newTaskField = Field("New Task", canvas, 40, 116, 590, 90, "Tap to type a new task...", 26, false, DeskState.MaxTaskChars, 40);
            panel.newTaskField.displayName = "New task";
            panel.addButton = Btn("Add", canvas, 645, 116, 175, 90, "Add", 28, "add", OrbitalTheme.AccentDeep);

            var rows = new List<TaskRowView>();
            for (int i = 0; i < 6; i++)
            {
                float y = 226 + i * 104;
                var row = UI("Task Row " + (i + 1), canvas, 40, y, 780, 92);
                Img(row, OrbitalTheme.RowBg);
                var view = new TaskRowView { root = row };
                view.check = Btn("Check", row.transform, 10, 10, 72, 72, "", 22, "check");
                view.check.activeColor = OrbitalTheme.Success;
                view.check.labelColor = OrbitalTheme.TextOnAccent;
                view.text = Txt("Text", row.transform, 100, 0, 570, 92, "Task", 26, OrbitalTheme.TextPrimary);
                view.remove = Btn("Remove", row.transform, 690, 10, 78, 72, "X", 26, "remove", OrbitalTheme.DangerSoft);
                view.remove.labelColor = OrbitalTheme.Danger;
                view.remove.hoverColor = new Color32(120, 44, 66, 255);
                view.remove.pressedColor = OrbitalTheme.Danger;
                rows.Add(view);
            }
            panel.rows = rows.ToArray();

            panel.emptyLabel = Txt("Empty", canvas, 40, 226, 780, 92, "No tasks yet - add one, or ask the AI to plan a session", 24, OrbitalTheme.TextSecondary, TextAnchor.MiddleCenter);
            panel.prevPage = Btn("Prev Page", canvas, 40, 860, 80, 64, "<", 30, "prev");
            panel.pageLabel = Txt("Page", canvas, 124, 860, 112, 64, "1 / 1", 22, OrbitalTheme.TextSecondary, TextAnchor.MiddleCenter);
            panel.nextPage = Btn("Next Page", canvas, 240, 860, 80, 64, ">", 30, "next");
            panel.clearDone = Btn("Clear Done", canvas, 560, 860, 260, 64, "Clear done", 24, "cleardone");
            Txt("Hint", canvas, 40, 944, 780, 60, "Tap the box on the left of a task to complete it. Tasks are saved on the device.", 20, OrbitalTheme.TextSecondary, TextAnchor.UpperLeft);
            return canvas;
        }

        static RectTransform BuildFocusPanel(Transform ring, out FocusPanel panel)
        {
            var canvas = Panel("Focus Panel", ring, "FOCUS + NOTES", OrbitalTheme.Accent2);
            panel = canvas.gameObject.AddComponent<FocusPanel>();

            panel.sessionsText = Txt("Sessions", canvas, 460, 34, 360, 62, "0 sessions done", 24, OrbitalTheme.TextSecondary, TextAnchor.MiddleRight);
            panel.timerText = Txt("Timer", canvas, 40, 100, 780, 170, "25:00", 140, OrbitalTheme.TextPrimary, TextAnchor.MiddleCenter, false);

            var track = UI("Progress Track", canvas, 90, 282, 680, 14);
            Img(track, OrbitalTheme.Surface);
            var fill = UI("Progress Fill", track.transform, 0, 0, 680, 14);
            Img(fill, OrbitalTheme.Accent2);
            fill.transform.localScale = new Vector3(0.0001f, 1f, 1f);
            panel.progressFill = fill.transform;

            panel.statusText = Txt("Status", canvas, 40, 306, 780, 44, "Ready", 24, OrbitalTheme.TextSecondary, TextAnchor.MiddleCenter);
            panel.startPause = Btn("Start Pause", canvas, 40, 362, 380, 84, "Start", 30, "start", OrbitalTheme.AccentDeep);
            panel.startPause.activeColor = new Color32(70, 52, 150, 255);
            panel.reset = Btn("Reset", canvas, 440, 362, 380, 84, "Reset", 30, "reset");
            panel.preset15 = Btn("Preset 15", canvas, 40, 460, 250, 66, "15 min", 24, "p15");
            panel.preset25 = Btn("Preset 25", canvas, 305, 460, 250, 66, "25 min", 24, "p25");
            panel.preset50 = Btn("Preset 50", canvas, 570, 460, 250, 66, "50 min", 24, "p50");

            Txt("Notes Label", canvas, 40, 548, 400, 52, "NOTES / SCRATCHPAD", 22, OrbitalTheme.Accent2);
            panel.clearNotes = Btn("Clear Notes", canvas, 640, 546, 180, 56, "Clear", 22, "clearnotes");
            panel.notesField = Field("Notes", canvas, 40, 612, 780, 344, "Tap to jot notes, paste a message to reply to, or let the AI save drafts here...", 24, true, DeskState.MaxNoteChars, 420);
            panel.notesField.displayName = "Notes";
            Txt("Hint", canvas, 40, 964, 780, 50, "Notes save automatically. Enter adds a new line.", 20, OrbitalTheme.TextSecondary, TextAnchor.UpperLeft);
            return canvas;
        }

        static void BuildDock(Transform parent, OrbitalDeskApp app)
        {
            var dock = Canvas("Dock", parent, new Vector2(1700, 156), new Vector3(0f, -0.2f, -0.16f), Quaternion.Euler(15f, 0f, 0f));
            var bg = UI("Background", dock, 0, 0, 1700, 156);
            Img(bg, OrbitalTheme.PanelBg);
            Txt("Title", dock, 30, 12, 290, 76, "OrbitalDeskXR", 34, OrbitalTheme.Accent);

            float x = 320;
            OrbitalButton Next(string name, float w, string label, string id)
            {
                var b = Btn(name, dock, x, 14, w, 72, label, 26, id);
                x += w + 14;
                return b;
            }
            app.orbitLeft = Next("Orbit Left", 170, "< Orbit", "orbitleft");
            app.orbitRight = Next("Orbit Right", 170, "Orbit >", "orbitright");
            app.toggleAI = Next("Toggle AI", 130, "AI", "toggleai");
            app.toggleTasks = Next("Toggle Tasks", 150, "Tasks", "toggletasks");
            app.toggleFocus = Next("Toggle Focus", 150, "Focus", "togglefocus");
            app.toggleKeyboard = Next("Toggle Keyboard", 200, "Keyboard", "togglekeyboard");
            app.resetView = Next("Reset View", 230, "Reset View", "resetview");
            app.dockStatus = Txt("Status", dock, 30, 98, 1640, 46, "OrbitalDeskXR ready", 22, OrbitalTheme.TextSecondary);
        }

        static OrbitalKeyboard BuildKeyboard(Transform parent)
        {
            const float keyW = 120, keyH = 82, gap = 10, top = 62, rowStep = 92, left = 30;
            var canvas = Canvas("Keyboard", parent, new Vector2(1500, 540), new Vector3(0f, -0.38f, -0.2f), Quaternion.Euler(32f, 0f, 0f));
            var kb = canvas.gameObject.AddComponent<OrbitalKeyboard>();
            var bg = UI("Background", canvas, 0, 0, 1500, 540);
            Img(bg, OrbitalTheme.PanelBg);
            kb.targetLabel = Txt("Target", canvas, 30, 10, 1440, 46, "Tap a text box to type", 24, OrbitalTheme.Accent);

            var keys = new List<OrbitalButton>();
            string[][] rows =
            {
                new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "DEL" },
                new[] { "q", "w", "e", "r", "t", "y", "u", "i", "o", "p", "ENTER" },
                new[] { "a", "s", "d", "f", "g", "h", "j", "k", "l", "'", "SHIFT" },
                new[] { "z", "x", "c", "v", "b", "n", "m", ",", ".", "?", "!" },
            };
            var labels = new Dictionary<string, string> { { "DEL", "Del" }, { "ENTER", "Enter" }, { "SHIFT", "Shift" } };

            for (int r = 0; r < rows.Length; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    string id = rows[r][c];
                    string label = labels.TryGetValue(id, out var l) ? l : id;
                    var key = Btn("Key " + id, canvas, left + c * (keyW + gap), top + r * rowStep, keyW, keyH, label, label.Length > 1 ? 24 : 32, id,
                        id == "ENTER" ? OrbitalTheme.AccentDeep : (Color?)null);
                    keys.Add(key);
                }
            }

            // Bottom row in key units: Clear(2) Space(5) -(1) :(1) Hide(2) = 11
            var bottom = new (string id, string label, int units)[] { ("CLEAR", "Clear", 2), ("SPACE", "Space", 5), ("-", "-", 1), (":", ":", 1), ("HIDE", "Hide", 2) };
            float bx = left;
            foreach (var b in bottom)
            {
                float w = b.units * keyW + (b.units - 1) * gap;
                keys.Add(Btn("Key " + b.id, canvas, bx, top + 4 * rowStep, w, keyH, b.label, 26, b.id));
                bx += w + gap;
            }
            kb.keys = keys.ToArray();
            return kb;
        }

        // ------------------------------------------------------------------ UI helpers

        static RectTransform Canvas(string name, Transform parent, Vector2 sizePx, Vector3 localPos, Quaternion rot)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            rt.sizeDelta = sizePx;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localPosition = localPos;
            rt.localRotation = rot;
            rt.localScale = Vector3.one * PX;
            return rt;
        }

        static RectTransform Panel(string name, Transform ring, string title, Color accent)
        {
            var canvas = Canvas(name, ring, new Vector2(860, 1040), Vector3.zero, Quaternion.identity);
            var bg = UI("Background", canvas, 0, 0, 860, 1040);
            Img(bg, OrbitalTheme.PanelBg);
            var bar = UI("Accent Bar", canvas, 40, 22, 140, 8);
            Img(bar, accent);
            Txt("Title", canvas, 40, 34, 520, 62, title, 38, accent);
            return canvas;
        }

        /// <summary>Creates a child UI object; (x, y) is the top-left offset in canvas units.</summary>
        static GameObject UI(string name, Transform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return go;
        }

        static Image Img(GameObject go, Color color)
        {
            var img = go.AddComponent<Image>();
            var size = ((RectTransform)go.transform).sizeDelta;
            if (Mathf.Min(size.x, size.y) >= 48f)
            {
                img.sprite = _rounded;
                img.type = Image.Type.Sliced;
            }
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Text Txt(string name, Transform parent, float x, float y, float w, float h, string text, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = true)
        {
            var go = UI(name, parent, x, y, w, h);
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.supportRichText = false;
            t.raycastTarget = false;
            t.lineSpacing = 1.05f;
            return t;
        }

        static OrbitalButton Btn(string name, Transform parent, float x, float y, float w, float h, string label, int fontSize, string id, Color? normal = null)
        {
            var go = UI(name, parent, x, y, w, h);
            var img = Img(go, normal ?? OrbitalTheme.Surface);
            img.raycastTarget = true;

            var button = go.AddComponent<Button>();
            button.transition = Selectable.Transition.None; // PICO Spatial: transitions unsupported
            button.targetGraphic = img;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;

            // PICO Spatial: every button needs a collider. Slightly in front of the canvas.
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(w, h, 24f);
            col.center = new Vector3(w / 2f, -h / 2f, -12f);

            var ob = go.AddComponent<OrbitalButton>();
            ob.id = id;
            ob.background = img;
            ob.normalColor = normal ?? OrbitalTheme.Surface;
            ob.hoverColor = normal.HasValue ? Color.Lerp(normal.Value, Color.white, 0.15f) : OrbitalTheme.SurfaceHover;
            ob.pressedColor = OrbitalTheme.Pressed;
            ob.activeColor = OrbitalTheme.AccentDeep;
            ob.labelColor = OrbitalTheme.TextPrimary;
            ob.pressedLabelColor = OrbitalTheme.TextOnAccent;

            if (label != null)
            {
                ob.label = Txt("Label", go.transform, 6, 0, w - 12, h, label, fontSize, OrbitalTheme.TextPrimary, TextAnchor.MiddleCenter);
            }
            return ob;
        }

        static OrbitalTextField Field(string name, Transform parent, float x, float y, float w, float h, string placeholder, int fontSize,
            bool multiline, int maxChars, int visibleChars)
        {
            var button = Btn(name, parent, x, y, w, h, null, fontSize, "field-" + name.ToLowerInvariant(), OrbitalTheme.FieldBg);
            button.activeColor = OrbitalTheme.FieldFocus;
            button.hoverColor = new Color32(16, 26, 50, 255);
            button.pressedColor = OrbitalTheme.FieldFocus;

            var field = button.gameObject.AddComponent<OrbitalTextField>();
            field.button = button;
            field.placeholder = placeholder;
            field.multiline = multiline;
            field.maxChars = maxChars;
            field.visibleChars = visibleChars;
            field.display = Txt("Text", button.transform, 18, 10, w - 36, h - 20, placeholder, fontSize, OrbitalTheme.TextSecondary,
                multiline || h > 100 ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft);
            return field;
        }
    }
}
