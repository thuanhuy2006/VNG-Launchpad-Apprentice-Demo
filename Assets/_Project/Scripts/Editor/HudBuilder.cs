using MazeOut.Core;
using MazeOut.Game;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MazeOut.Editor
{
    /// <summary>
    /// Puts the HUD into Main.unity, on the game's canvas: the home button and the clock in the top left corner, the level
    /// number in the middle, the hearts in the top right corner, and the message shown when the try is lost.
    /// Run it again to start the HUD over.
    /// </summary>
    static class HudBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        const string FontPath = "Assets/_Project/Fonts/GameFont.asset";
        const string HeartPath = "Assets/_Project/Sprites/Heart.png";
        const string CirclePath = "Assets/_Project/Sprites/Circle.png";
        const string HomePath = "Assets/_Project/Sprites/Home.png";
        const string RootName = "HUD";
        const string LostName = "Lost";

        static readonly Color Ink = new Color32(0x33, 0x3D, 0x4C, 0xFF);
        static readonly Color Red = new Color32(0xF0, 0x3E, 0x3E, 0xFF);
        static readonly Color Pink = new Color32(0xF0, 0x3E, 0x6E, 0xFF);
        static readonly Color Blue = new Color32(0x1F, 0x6F, 0xEB, 0xFF);

        // In the canvas's own units, which are pixels of a 1080 x 1920 screen.
        const float Edge = 40f;
        const float HeartSize = 84f;
        const float HeartGap = 12f;
        const float HomeSize = 96f;

        [MenuItem("MazeOut/Build HUD")]
        static void Build() => Build(true);

        /// <param name="ask">Asks before throwing away a HUD that is already there.</param>
        internal static void Build(bool ask)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var heart = AssetDatabase.LoadAssetAtPath<Sprite>(HeartPath);
            var circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
            var home = AssetDatabase.LoadAssetAtPath<Sprite>(HomePath);
            if (font == null || heart == null || circle == null || home == null)
            {
                Debug.LogError($"HUD not built: missing {FontPath}, {HeartPath}, {CirclePath} or {HomePath}.");
                return;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(ScenePath);
            }

            var game = Object.FindAnyObjectByType<GameController>(FindObjectsInactive.Include);
            var screen = Object.FindAnyObjectByType<GameScreen>(FindObjectsInactive.Include);
            if (game == null || screen == null)
            {
                Debug.LogError("HUD not built: Main.unity has no GameController or no GameScreen.");
                return;
            }

            var screenFields = new SerializedObject(screen);
            var cleared = screenFields.FindProperty("clearedMessage").objectReferenceValue as GameObject;
            var canvas = cleared != null ? cleared.GetComponentInParent<Canvas>(true) : null;
            if (cleared == null || canvas == null)
            {
                Debug.LogError("HUD not built: the GameScreen has no cleared message or is not on a canvas.");
                return;
            }
            canvas = canvas.rootCanvas;

            var oldHud = Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include);
            var oldLost = screenFields.FindProperty("lostMessage").objectReferenceValue as TMP_Text;
            if (oldHud != null || oldLost != null)
            {
                if (ask && !EditorUtility.DisplayDialog("Build HUD",
                        "Main.unity already has a HUD. Build it again from scratch? Changes made to it by hand are lost.",
                        "Rebuild", "Cancel")) return;
                if (oldHud != null) Undo.DestroyObjectImmediate(oldHud.gameObject);
                if (oldLost != null) Undo.DestroyObjectImmediate(oldLost.gameObject);
            }

            var root = Part(RootName, canvas.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, Vector2.zero);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            // Behind the messages and buttons.
            root.SetAsFirstSibling();
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Build HUD");

            var homePart = Part("Home Button", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Edge, -Edge + 4f), new Vector2(HomeSize, HomeSize));
            var homeImage = homePart.gameObject.AddComponent<Image>();
            homeImage.sprite = circle;
            homeImage.color = Blue;
            var homeButton = homePart.gameObject.AddComponent<Button>();
            homeButton.targetGraphic = homeImage;
            var homeColors = homeButton.colors;
            homeColors.pressedColor = new Color(0.784f, 0.784f, 0.784f, 1f);
            homeButton.colors = homeColors;
            var homeIcon = Part("Icon", homePart, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(HomeSize * 0.62f, HomeSize * 0.62f));
            var homeIconImage = homeIcon.gameObject.AddComponent<Image>();
            homeIconImage.sprite = home;
            homeIconImage.preserveAspect = true;
            homeIconImage.raycastTarget = false;

            var clock = Part("Clock", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Edge + HomeSize + 24f, -Edge), new Vector2(260f, 110f));
            var time = clock.gameObject.AddComponent<TextMeshProUGUI>();
            time.font = font;
            time.fontSharedMaterial = font.material;
            time.text = HudView.Clock(180);
            time.fontSize = 76f;
            time.fontStyle = FontStyles.Bold;
            time.color = Ink;
            time.alignment = TextAlignmentOptions.TopLeft;
            time.raycastTarget = false;

            var level = Part("Level", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -Edge), new Vector2(360f, 110f))
                .gameObject.AddComponent<TextMeshProUGUI>();
            level.font = font;
            level.fontSharedMaterial = font.material;
            level.text = "Level 1";
            level.fontSize = 64f;
            level.fontStyle = FontStyles.Bold;
            level.color = Ink;
            level.alignment = TextAlignmentOptions.Top;
            level.raycastTarget = false;

            float rowWidth = Round.StartingLives * HeartSize + (Round.StartingLives - 1) * HeartGap;
            var row = Part("Hearts", root, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-Edge, -Edge - 6f), new Vector2(rowWidth, HeartSize));
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = HeartGap;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var hearts = new Image[Round.StartingLives];
            for (int i = 0; i < hearts.Length; i++)
            {
                var part = Part($"Heart {i + 1}", row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(HeartSize, HeartSize));
                var image = part.gameObject.AddComponent<Image>();
                image.sprite = heart;
                image.color = Pink;
                image.preserveAspect = true;
                image.raycastTarget = false;
                hearts[i] = image;
            }

            // Where the cleared message is, in the same font, without its rainbow.
            var lostObject = Object.Instantiate(cleared, cleared.transform.parent);
            lostObject.name = LostName;
            Undo.RegisterCreatedObjectUndo(lostObject, "Build HUD");
            foreach (var extra in lostObject.GetComponents<MonoBehaviour>())
                if (extra is not TMP_Text) Object.DestroyImmediate(extra);
            var lost = lostObject.GetComponent<TMP_Text>();
            if (lost == null)
            {
                Undo.DestroyObjectImmediate(lostObject);
                Undo.DestroyObjectImmediate(root.gameObject);
                Debug.LogError("HUD not built: the cleared message has no text on it.");
                return;
            }
            lost.text = "Out of Lives!";
            lost.color = Red;
            // The longer message would run off the screen at the cleared message's size.
            lost.enableAutoSizing = true;
            lost.fontSizeMax = lost.fontSize;
            lost.fontSizeMin = 60f;
            lostObject.SetActive(false);

            var hud = root.gameObject.AddComponent<HudView>();
            var fields = new SerializedObject(hud);
            fields.FindProperty("game").objectReferenceValue = game;
            fields.FindProperty("timeLabel").objectReferenceValue = time;
            fields.FindProperty("levelLabel").objectReferenceValue = level;
            fields.FindProperty("homeButton").objectReferenceValue = homeButton;
            fields.FindProperty("startScreen").objectReferenceValue = Object.FindAnyObjectByType<StartScreen>(FindObjectsInactive.Include);
            var list = fields.FindProperty("hearts");
            list.arraySize = hearts.Length;
            for (int i = 0; i < hearts.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = hearts[i];
            fields.ApplyModifiedPropertiesWithoutUndo();

            screenFields.FindProperty("lostMessage").objectReferenceValue = lost;
            screenFields.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = root.gameObject;
            Debug.Log("HUD built and Main.unity saved. Press Play to see the clock and the hearts.");
        }

        [MenuItem("MazeOut/Build HUD", true)]
        static bool CanBuild() => !EditorApplication.isPlaying;

        // Anchored and pivoted at the same point of its parent.
        static RectTransform Part(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var part = new GameObject(name, typeof(RectTransform));
            part.layer = LayerMask.NameToLayer("UI");
            var rect = (RectTransform)part.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
