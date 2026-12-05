using System.Collections.Generic;
using ByteDance.PICO.SpatialAdapter;
using SpatialStudyRoom.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SpatialStudyRoom.Editor
{
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/SpatialStudyRoom.unity";
        private const string Art = "Assets/StudyRoom/Art/";
        private const string Generated = Art + "Generated";

        [MenuItem("Study Room/Generate Spatial Scene")]
        public static void Generate()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!AssetDatabase.IsValidFolder(Generated))
                AssetDatabase.CreateFolder(Art.TrimEnd('/'), "Generated");
            new Author().Populate();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException("Could not write the Spatial Study Room scene.");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        private sealed class Author
        {
            private readonly List<StudyRoomView.Caption> captions = new List<StudyRoomView.Caption>();
            private readonly Font font = Required<Font>(Art + "StudyRoomSans.ttf");
            private readonly Material slate = Paint("Slate", 25, 43, 47);
            private readonly Material teal = Paint("Teal", 33, 76, 73);
            private readonly Material jade = Paint("Jade", 66, 121, 106);
            private readonly Material clay = Paint("Clay", 117, 80, 68);
            private readonly Material moss = Paint("Moss", 166, 219, 167);
            private readonly Material rim = Paint("Rim", 50, 79, 78);
            private readonly Color ink = new Color32(244, 249, 235, 255);

            public void Populate()
            {
                var camera = new GameObject("Shared Space Volume").AddComponent<SpatialCamera>();
                camera.Dimensions = new Vector3(2.24f, 1.42f, 0.96f);
                camera.OpenWindowOnLoad = true;
                var configuration = AssetDatabase.LoadAssetAtPath<SpatialCameraConfiguration>(Generated + "/SharedSpace.asset");
                if (configuration == null)
                {
                    configuration = ScriptableObject.CreateInstance<SpatialCameraConfiguration>();
                    AssetDatabase.CreateAsset(configuration, Generated + "/SharedSpace.asset");
                }
                configuration.mode = SpatialCamera.CameraMode.Constrained;
                configuration.outputDimensions = camera.Dimensions;
                EditorUtility.SetDirty(configuration);
                camera.OutputConfiguration = configuration;

                var room = Node("Study Room", null, 0, 0);
                var view = room.gameObject.AddComponent<StudyRoomView>();
                var pointer = room.gameObject.AddComponent<StudyPointer>();
                pointer.Room = view;
                var preview = Node("Desktop Preview (not a Spatial Camera)", room, 0, 0, -2f).gameObject.AddComponent<Camera>();
                preview.orthographic = true;
                preview.orthographicSize = 0.75f;
                preview.clearFlags = CameraClearFlags.SolidColor;
                preview.backgroundColor = new Color32(14, 25, 29, 255);
                preview.enabled = false;
                pointer.PreviewCamera = preview;
                Node("Audio Listener", room, 0, 0, -1f).gameObject.AddComponent<AudioListener>();

                Fixed(room, "空间自习室", "SPATIAL STUDY ROOM", -0.56f, 0.60f, 0.94f, 0.06f, 41);
                Caption(Button(room, "Reset layout", 0.19f, 0.60f, 0.39f, 0.067f, StudyAction.ResetLayout),
                    "还原布局", "Reset layout");
                var language = Button(room, "Language", 0.55f, 0.60f, 0.26f, 0.067f, StudyAction.Language);
                Caption(language, "English", "中文");
                var exit = Button(room, "Exit", 0.88f, 0.60f, 0.22f, 0.067f, StudyAction.Exit);
                Caption(exit, "退出", "Exit");

                var tasks = Panel(room, "Tasks", -0.70f, "今日任务", "Today's tasks");
                view.TaskModeLabel = Button(tasks, "Toggle task list", -0.07f, 0.082f, 0.38f, 0.043f, StudyAction.TaskMode);
                Caption(Button(tasks, "Add task", 0.20f, 0.082f, 0.15f, 0.043f, StudyAction.AddTask), "新增", "Add");
                view.Tasks = new Text[StudyJournal.TaskCount];
                view.TaskRenameLabels = new Text[view.Tasks.Length];
                view.TaskDeleteLabels = new Text[view.Tasks.Length];
                for (var i = 0; i < view.Tasks.Length; i++)
                {
                    var y = 0.032f - i * 0.050f;
                    view.Tasks[i] = Button(tasks, "Task " + (i + 1), -0.095f, y, 0.37f, 0.045f, StudyAction.Task, i);
                    view.Tasks[i].text = "○   " + StudyText.TasksZh[i];
                    view.TaskRenameLabels[i] = Button(tasks, "Rename task " + i, 0.155f, y, 0.10f, 0.045f,
                        StudyAction.RenameTask, i);
                    view.TaskDeleteLabels[i] = Button(tasks, "Delete task " + i, 0.25f, y, 0.07f, 0.045f,
                        StudyAction.DeleteTask, i, clay);
                    view.TaskRenameLabels[i].text = view.TaskDeleteLabels[i].text = "";
                }
                view.TaskPageLabel = Button(tasks, "Next task page", 0, -0.174f, 0.20f, 0.043f, StudyAction.TaskPage);

                var timer = Panel(room, "Pomodoro", 0, "番茄钟", "Pomodoro");
                view.RingSegments = Ring(timer);
                view.PhaseLabel = Label(timer, "专注时段", 0.114f, 0.083f, 0.32f, 0.045f, 35);
                view.TimerLabel = Label(timer, "25:00", 0.114f, 0.002f, 0.32f, 0.075f, 64);
                view.StartLabel = Button(timer, "Start or pause", 0.083f, -0.104f, 0.145f, 0.058f, StudyAction.Timer);
                view.StartLabel.text = "开始";
                Caption(Button(timer, "Reset", 0.242f, -0.104f, 0.145f, 0.058f, StudyAction.Reset), "重置", "Reset");
                view.PresetLabel = Button(timer, "Cycle focus and break durations", 0, -0.173f, 0.51f, 0.051f,
                    StudyAction.TimerPreset);
                view.PresetLabel.text = "专注/休息 25/5 分";

                var stats = Panel(room, "Stats", 0.70f, "学习统计", "Study stats");
                view.StatsLabel = Label(stats, "专注次数  0\n专注分钟  0\n今日复习：0 掌握 · 0 待复习",
                    0, 0.048f, 0.57f, 0.131f, 37);
                view.ReviewLabel = Label(stats, "到期 6", 0, -0.056f, 0.57f, 0.077f, 31);
                view.AmbientLabel = Button(stats, "Toggle ambient audio", 0, -0.135f, 0.47f, 0.064f, StudyAction.Ambient);
                view.AmbientLabel.text = "环境声  关";
                view.AmbientSources = new[]
                {
                    Emitter(room, "Rain", -0.85f, 0.22f),
                    Emitter(room, "Breeze", 0.85f, 0.14f)
                };

                var deckY = StudyLayout.DeckToolbarY;
                var reviewY = StudyLayout.ReviewToolbarY;
                var gradeY = StudyLayout.GradeToolbarY;
                view.DeckLabel = Button(room, "Switch deck", -0.68f, deckY, 0.65f, 0.051f, StudyAction.DeckPage);
                Caption(Button(room, "Add deck", -0.17f, deckY, 0.34f, 0.051f, StudyAction.AddDeck), "新建卡组", "New deck");
                Caption(Button(room, "Rename deck", 0.20f, deckY, 0.36f, 0.051f, StudyAction.RenameDeck), "卡组改名", "Rename deck");
                Caption(Button(room, "Delete deck", 0.60f, deckY, 0.39f, 0.051f, StudyAction.DeleteDeck, color: clay), "删除卡组", "Delete deck");
                Fixed(room, "学习卡片  /  点按翻面", "FLASHCARDS  /  TAP TO FLIP", -0.56f, reviewY, 0.96f, 0.054f, 32);
                view.CardPageLabel = Button(room, "Next card page", 0.08f, reviewY, 0.22f, 0.051f, StudyAction.CardPage);
                view.NextLabel = Button(room, "Next due", 0.73f, reviewY, 0.54f, 0.058f, StudyAction.NextCard);
                view.NextLabel.text = "跨组复习";
                view.CardFront = new Text[StudyJournal.CardCount];
                view.CardBack = new Text[StudyJournal.CardCount];
                view.CardBadges = new Text[StudyJournal.CardCount];
                view.CardFaces = new Transform[StudyJournal.CardCount];
                pointer.Movable = new Transform[StudyJournal.CardCount + 3];
                pointer.Movable[0] = tasks;
                pointer.Movable[1] = timer;
                pointer.Movable[2] = stats;
                for (var i = 0; i < StudyJournal.CardCount; i++) pointer.Movable[i + 3] = Card(room, view, i);
                view.SelectionLabel = Label(room, "点按卡片开始", -0.47f, gradeY, 1.08f, 0.055f, 32);
                var known = Button(room, "Known", 0.43f, gradeY, 0.28f, 0.07f, StudyAction.Known, color: jade);
                var review = Button(room, "Review again", 0.81f, gradeY, 0.40f, 0.07f, StudyAction.Unknown, color: clay);
                view.MarkLabels = new[] { known, review };
                Caption(known, "已掌握", "Known");
                Caption(review, "待复习", "Review again");
                Caption(Button(room, "Add card", -0.72f, -0.634f, 0.40f, 0.062f, StudyAction.AddCard), "新增卡片", "Add card");
                Caption(Button(room, "Edit card", -0.28f, -0.634f, 0.42f, 0.062f, StudyAction.EditCard), "编辑选中卡", "Edit selected");
                Caption(Button(room, "Delete card", 0.18f, -0.634f, 0.43f, 0.062f, StudyAction.DeleteCard, color: clay), "删除选中卡", "Delete selected");

                var dialog = Node("Content editor", room, 0, 0.04f, -0.40f);
                Block("Dialog background", dialog, 0, 0, 0, 1.24f, 0.44f, 0.035f, slate);
                view.TextDialog = dialog.gameObject;
                view.DialogTitle = Label(dialog, "", 0, 0.135f, 1.12f, 0.076f, 34);
                view.DialogValue = Label(dialog, "", 0, 0.012f, 1.04f, 0.144f, 32);
                Caption(Button(dialog, "Confirm", -0.24f, -0.137f, 0.35f, 0.064f, StudyAction.TextConfirm), "确认", "Confirm");
                Caption(Button(dialog, "Cancel", 0.24f, -0.137f, 0.35f, 0.064f, StudyAction.TextCancel), "取消", "Cancel");
                view.Captions = captions.ToArray();
            }

            private Transform Panel(Transform room, string name, float x, string zh, string en)
            {
                var panel = Node(name, room, x, 0.275f);
                Block("Panel body", panel, 0, 0, 0.012f, 0.64f, StudyLayout.PanelHeight, 0.028f, slate);
                var handle = Block("Drag handle", panel, 0, 0.159f, -0.012f, 0.59f, 0.073f, 0.020f, teal, true);
                Hit(handle, StudyAction.None, 0, panel);
                Fixed(panel, "≡  " + zh, "≡  " + en, 0, 0.159f, 0.55f, 0.066f);
                return panel;
            }

            private Transform[] Ring(Transform panel)
            {
                var pieces = new Transform[36];
                for (var i = 0; i < pieces.Length; i++)
                {
                    var angle = i * (2 * Mathf.PI / pieces.Length);
                    var x = -0.148f + Mathf.Sin(angle) * 0.096f;
                    var y = 0.006f + Mathf.Cos(angle) * 0.096f;
                    var marker = Node("Progress " + (i + 1), panel, x, y, -0.046f);
                    marker.localRotation = Quaternion.Euler(0, 0, -i * 360f / pieces.Length);
                    Block("Track", marker, 0, 0, 0.009f, 0.011f, 0.015f, 0.008f, rim);
                    var progress = Node("Fill", marker, 0, 0, -0.004f);
                    progress.localScale = Vector3.one * 0.001f;
                    Block("Light", progress, 0, 0, 0, 0.013f, 0.020f, 0.01f, moss);
                    pieces[i] = progress;
                }
                return pieces;
            }

            private Transform Card(Transform room, StudyRoomView view, int index)
            {
                var card = Node("Flashcard " + (index + 1), room, (index % 3 - 1) * 0.70f, -0.14f - index / 3 * 0.183f, -0.012f);
                var face = Node("Flip pivot", card, 0, 0);
                Block("Card stock", face, 0, 0, 0, 0.61f, StudyLayout.CardHeight, 0.032f, teal);
                Block("Front accent", face, 0, 0.055f, -0.018f, 0.53f, 0.006f, 0.007f, jade);
                Block("Back accent", face, 0, 0.055f, 0.018f, 0.53f, 0.006f, 0.007f, moss);
                var back = Node("Rear", face, 0, 0);
                back.localRotation = Quaternion.Euler(0, 180f, 0);
                view.CardFront[index] = Label(face, StudyText.FrontZh[index], 0, 0.011f, 0.55f, 0.070f, 39);
                view.CardBack[index] = Label(back, StudyText.BackZh[index], 0, 0.011f, 0.55f, 0.080f, 36);
                view.CardBadges[index] = Label(card, "未标记", 0, -0.047f, 0.55f, 0.035f, 24);
                view.CardFaces[index] = face;
                var collider = card.gameObject.AddComponent<BoxCollider>();
                collider.size = new Vector3(0.61f, StudyLayout.CardHeight, 0.040f);
                Hit(card, StudyAction.Card, index, card);
                return card;
            }

            private static AudioSource Emitter(Transform room, string name, float x, float volume)
            {
                var emitter = Node(name, room, x, 0.23f, 0.16f).gameObject.AddComponent<AudioSource>();
                emitter.clip = Required<AudioClip>(Art + name + ".wav");
                emitter.playOnAwake = false;
                emitter.loop = true;
                emitter.spatialBlend = 1;
                emitter.dopplerLevel = 0;
                emitter.minDistance = 0.8f;
                emitter.maxDistance = 5f;
                emitter.volume = volume;
                return emitter;
            }

            private void Fixed(Transform parent, string zh, string en, float x, float y, float width, float height, int fontSize = 36)
                => Caption(Label(parent, zh, x, y, width, height, fontSize), zh, en);

            private void Caption(Text text, string zh, string en)
            {
                text.text = zh;
                captions.Add(new StudyRoomView.Caption { Label = text, Zh = zh, En = en });
            }

            private Text Button(Transform parent, string name, float x, float y, float width, float height,
                StudyAction action, int index = 0, Material color = null)
            {
                var button = Block(name, parent, x, y, -0.01f, width, height, 0.018f, color == null ? teal : color, true);
                Hit(button, action, index, null);
                return Label(parent, name, x, y, width - 0.014f, height - 0.007f, 35);
            }

            private Text Label(Transform parent, string value, float x, float y, float width, float height, int fontSize)
            {
                const float pixelsPerMeter = 1000f;
                var canvasObject = new GameObject("Label", typeof(RectTransform), typeof(Canvas));
                var rect = (RectTransform)canvasObject.transform;
                rect.SetParent(parent, false);
                rect.localPosition = new Vector3(x, y, -0.036f);
                rect.localScale = Vector3.one / pixelsPerMeter;
                rect.sizeDelta = new Vector2(width, height) * pixelsPerMeter;
                canvasObject.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var text = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                text.transform.SetParent(rect, false);
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.offsetMin = Vector2.zero;
                text.rectTransform.offsetMax = Vector2.zero;
                text.font = font;
                text.fontSize = fontSize;
                text.alignment = TextAnchor.MiddleCenter;
                text.color = ink;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 19;
                text.resizeTextMaxSize = fontSize;
                text.raycastTarget = false;
                text.supportRichText = false;
                text.text = value;
                return text;
            }
        }

        private static T Required<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new System.InvalidOperationException("Missing asset: " + path);
        }

        private static Transform Node(string name, Transform parent, float x, float y, float z = 0)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = new Vector3(x, y, z);
            return node;
        }

        private static Transform Block(string name, Transform parent, float x, float y, float z,
            float width, float height, float depth, Material material, bool interactive = false)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = new Vector3(x, y, z);
            cube.transform.localScale = new Vector3(width, height, depth);
            cube.GetComponent<Renderer>().sharedMaterial = material;
            if (!interactive) Object.DestroyImmediate(cube.GetComponent<Collider>());
            return cube.transform;
        }

        private static void Hit(Transform target, StudyAction action, int index, Transform moveTarget)
        {
            var hit = target.gameObject.AddComponent<StudyHit>();
            hit.Action = action;
            hit.Index = index;
            hit.MoveTarget = moveTarget;
        }

        private static Material Paint(string name, byte r, byte g, byte b)
        {
            var path = Generated + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) throw new System.InvalidOperationException("URP Unlit shader not found.");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = new Color32(r, g, b, 255);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
