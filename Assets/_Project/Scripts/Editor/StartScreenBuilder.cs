using MazeOut.Game;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MazeOut.Editor
{
    /// <summary>
    /// Puts the start screen into Main.unity: its own canvas above the game, with the title, a play button,
    /// the level it opens and a row of level buttons. Run it again to start the screen over.
    /// </summary>
    static class StartScreenBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        const string FontPath = "Assets/_Project/Fonts/GameFont.asset";
        const string CirclePath = "Assets/_Project/Sprites/Circle.png";
        const string PlayIconPath = "Assets/_Project/Sprites/Next.png";
        const string RootName = "Start Screen";

        static readonly Color Green = new Color32(0x12, 0xB8, 0x86, 0xFF);
        static readonly Color Blue = new Color32(0x1F, 0x6F, 0xEB, 0xFF);
        static readonly Color Ink = new Color32(0x33, 0x3D, 0x4C, 0xFF);
        static readonly Color Grey = new Color32(0x7A, 0x85, 0x94, 0xFF);
        static readonly Color Pressed = new Color(0.784f, 0.784f, 0.784f, 1f);

        [MenuItem("MazeOut/Build Start Screen")]
        static void Build()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
            var playIcon = AssetDatabase.LoadAssetAtPath<Sprite>(PlayIconPath);
            if (font == null || circle == null || playIcon == null)
            {
                Debug.LogError($"Start screen not built: missing {FontPath}, {CirclePath} or {PlayIconPath}.");
                return;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(ScenePath);
            }

            var game = Object.FindAnyObjectByType<GameController>(FindObjectsInactive.Include);
            if (game == null)
            {
                Debug.LogError("Start screen not built: Main.unity has no GameController.");
                return;
            }

            var old = Object.FindAnyObjectByType<StartScreen>(FindObjectsInactive.Include);
            if (old != null)
            {
                if (!EditorUtility.DisplayDialog("Build Start Screen",
                        "Main.unity already has a start screen. Build it again from scratch? Changes made to it by hand are lost.",
                        "Rebuild", "Cancel")) return;
                Undo.DestroyObjectImmediate(old.gameObject);
            }

            var root = new GameObject(RootName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(CanvasGroup));
            root.layer = LayerMask.NameToLayer("UI");
            Undo.RegisterCreatedObjectUndo(root, "Build Start Screen");

            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the game's own canvas.
            canvas.sortingOrder = 10;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Covers the board, and catches every tap meant for it.
            var background = Part("Background", root.transform, Vector2.zero, Vector2.zero);
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            var backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.color = Color.white;

            var title = Label("Title", root.transform, font, "Maze Out!", 170f, Color.white, new Vector2(0f, 540f), new Vector2(1040f, 260f));
            title.characterSpacing = 6f;
            title.gameObject.AddComponent<BouncyText>();

            Label("Hint", root.transform, font, "Tap an arrow to send it out.\nClear the board to win!", 52f, Grey,
                new Vector2(0f, 330f), new Vector2(1000f, 160f)).fontStyle = FontStyles.Normal;

            var play = RoundButton("Play Button", root.transform, circle, Green, new Vector2(0f, 20f), 380f);
            var icon = Part("Icon", play.transform, Vector2.zero, new Vector2(240f, 240f));
            var iconImage = icon.gameObject.AddComponent<Image>();
            iconImage.sprite = playIcon;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;

            var levelLabel = Label("Level Label", root.transform, font, "Level 1", 76f, Ink, new Vector2(0f, -270f), new Vector2(800f, 110f));

            Label("Levels Title", root.transform, font, "Levels", 50f, Grey, new Vector2(0f, -420f), new Vector2(800f, 80f))
                .fontStyle = FontStyles.Normal;

            var grid = Part("Level Grid", root.transform, new Vector2(0f, -480f), new Vector2(960f, 420f));
            grid.pivot = new Vector2(0.5f, 1f);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(150f, 150f);
            layout.spacing = new Vector2(36f, 36f);
            layout.startAxis = GridLayoutGroup.Axis.Horizontal;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 5;

            var template = RoundButton("Level Button", grid, circle, Blue, Vector2.zero, 150f);
            Label("Number", template.transform, font, "1", 72f, Color.white, Vector2.zero, new Vector2(150f, 150f));
            template.gameObject.SetActive(false);

            var screen = root.AddComponent<StartScreen>();
            var fields = new SerializedObject(screen);
            fields.FindProperty("game").objectReferenceValue = game;
            fields.FindProperty("playButton").objectReferenceValue = play;
            fields.FindProperty("levelLabel").objectReferenceValue = levelLabel;
            fields.FindProperty("levelGrid").objectReferenceValue = grid;
            fields.FindProperty("levelButtonTemplate").objectReferenceValue = template;
            fields.ApplyModifiedPropertiesWithoutUndo();

            // The HUD's home button brings this screen back.
            var hud = Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include);
            if (hud != null)
            {
                var hudFields = new SerializedObject(hud);
                hudFields.FindProperty("startScreen").objectReferenceValue = screen;
                hudFields.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = root;
            Debug.Log("Start screen built and Main.unity saved. Press Play to see it.");
        }

        [MenuItem("MazeOut/Build Start Screen", true)]
        static bool CanBuild() => !EditorApplication.isPlaying;

        // Centred in its parent.
        static RectTransform Part(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var part = new GameObject(name, typeof(RectTransform));
            part.layer = LayerMask.NameToLayer("UI");
            var rect = (RectTransform)part.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        static TextMeshProUGUI Label(string name, Transform parent, TMP_FontAsset font, string words, float size, Color color,
            Vector2 position, Vector2 box)
        {
            var text = Part(name, parent, position, box).gameObject.AddComponent<TextMeshProUGUI>();
            // The game's own font has every letter baked in; the default one adds letters while running.
            text.font = font;
            text.fontSharedMaterial = font.material;
            text.text = words;
            text.fontSize = size;
            text.fontStyle = FontStyles.Bold;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        static Button RoundButton(string name, Transform parent, Sprite circle, Color color, Vector2 position, float size)
        {
            var part = Part(name, parent, position, new Vector2(size, size));
            var image = part.gameObject.AddComponent<Image>();
            image.sprite = circle;
            image.color = color;
            var button = part.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.pressedColor = Pressed;
            // Locked buttons take their own colour.
            colors.disabledColor = Color.white;
            button.colors = colors;
            return button;
        }
    }
}
