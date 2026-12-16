using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MazeOut.Core;
using MazeOut.Game;
using UnityEditor;
using UnityEngine;

namespace MazeOut.Editor
{
    /// <summary>Generates boards from a recipe, shows the best ones, and checks every level file.</summary>
    public sealed class LevelGeneratorWindow : EditorWindow
    {
        const int Shown = 3;
        const float PreviewHeight = 260f;

        [SerializeField] LevelRecipe recipe = new();
        [SerializeField] int attempts = 30;
        [SerializeField] int saveNumber;
        // The preset that follows the board size, or -1 once the shape is made by hand.
        [SerializeField] int preset = -1;
        [SerializeField] BoardCanvas.Tool tool;

        IReadOnlyList<Candidate> _found = Array.Empty<Candidate>();
        IReadOnlyList<Cell> _holes = Array.Empty<Cell>();
        readonly List<Row> _rows = new();
        BoardSketch _sketch;
        BoardCanvas _canvas;
        string _message = "";
        Vector2 _scroll;

        sealed class Row
        {
            public string Name, Problem;
            public LevelData Data;
            public Level Level;
            public SolveReport Report;
            public double WinRate;
        }

        [MenuItem("MazeOut/Level Generator")]
        static void Open() => GetWindow<LevelGeneratorWindow>("Level Generator").minSize = new Vector2(560, 480);

        void RecordUndo() => Undo.RecordObject(this, "Edit level recipe");

        void OnEnable()
        {
            if (saveNumber < 1) saveNumber = LevelFiles.NextFreeNumber();
            _sketch = new BoardSketch(recipe);
            _canvas = new BoardCanvas(_sketch);
            Undo.undoRedoPerformed += Repaint;
            CheckLevels();
        }

        void OnDisable() => Undo.undoRedoPerformed -= Repaint;

        // Level files may have been edited outside Unity.
        void OnFocus() => CheckLevels();

        void OnGUI()
        {
            // Undo and reloading scripts replace the recipe object.
            _sketch.Recipe = recipe;
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            DrawBoard();
            DrawRecipe();
            DrawResults();
            DrawLevels();
            EditorGUILayout.EndScrollView();
        }

        void DrawBoard()
        {
            Title("Board");
            int width = recipe.width, height = recipe.height;
            Slider(ref width, LevelRecipe.MinSize, LevelRecipe.MaxWidth, "Width", "Columns.");
            Slider(ref height, LevelRecipe.MinSize, LevelRecipe.MaxHeight, "Height", "Rows.");
            if (width != recipe.width || height != recipe.height)
                ChangeShape(preset >= 0 ? ShapePresets.All[preset].Build(width, height) : recipe.Board.Resized(width, height), preset);

            using (new EditorGUILayout.HorizontalScope())
            {
                var names = new[] { recipe.shape.Length == 0 ? "Full" : "Custom" }.Concat(ShapePresets.All.Select(p => p.Name)).ToArray();
                int chosen = EditorGUILayout.Popup(new GUIContent("Shape", "Arrows cover exactly this shape. Pick one, read one from a picture, or paint your own below."), preset + 1, names) - 1;
                if (chosen != preset && chosen >= 0) ChangeShape(ShapePresets.All[chosen].Build(recipe.width, recipe.height), chosen);
                if (GUILayout.Button(new GUIContent("From picture...", "Uses the silhouette in a PNG or JPG, at the current width. The height follows the picture."), GUILayout.Width(110))) ReadPicture();
                if (GUILayout.Button("Full board", GUILayout.Width(80))) ChangeShape(BoardShape.Full(recipe.width, recipe.height), -1);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                tool = (BoardCanvas.Tool)GUILayout.Toolbar((int)tool, new[] { "Paint shape", "Draw arrows" });
                using (new EditorGUI.DisabledScope(recipe.drawn.Length == 0))
                    if (GUILayout.Button("Clear arrows", GUILayout.Width(95)))
                    {
                        RecordUndo();
                        recipe.drawn = Array.Empty<ArrowData>();
                        _holes = Array.Empty<Cell>();
                    }
            }
            EditorGUILayout.LabelField(tool == BoardCanvas.Tool.PaintShape
                ? "Click or drag to remove cells, or to add them back."
                : "Drag from the tail to the head. Click an arrow to remove it. The generator adds the rest.", EditorStyles.miniLabel);

            _canvas.Current = tool;
            var problems = recipe.LonelyCells().Concat(_holes).ToArray();
            _canvas.Draw(GUILayoutUtility.GetRect(100, Mathf.Max(300f, recipe.height * 15f), GUILayout.ExpandWidth(true)), problems, RecordUndo, message =>
            {
                _message = message ?? "";
                _holes = Array.Empty<Cell>();
                if (tool == BoardCanvas.Tool.PaintShape) preset = -1;
            });
            if (problems.Length > 0)
                EditorGUILayout.HelpBox(_holes.Count > 0
                    ? "Red: cells that stayed empty in the last try. Change the shape or the arrows around them."
                    : "Red: no arrow fits on a single cell. Add a cell next to it, or remove it.", MessageType.Warning);
            if (recipe.drawn.Length > 0)
                recipe.growDrawn = EditorGUILayout.Toggle(new GUIContent("Extend my arrows", "On: the generator may make your arrows longer at the tail. Off: they stay exactly as drawn."), recipe.growDrawn);
        }

        void ChangeShape(BoardShape shape, int newPreset)
        {
            RecordUndo();
            _sketch.SetShape(shape);
            preset = newPreset;
            _holes = Array.Empty<Cell>();
            _message = "";
        }

        void ReadPicture()
        {
            string path = EditorUtility.OpenFilePanelWithFilters("Choose a picture", "", new[] { "Pictures", "png,jpg,jpeg" });
            if (path != "") ReadPicture(path);
            GUIUtility.ExitGUI();
        }

        void ReadPicture(string path)
        {
            var picture = new Texture2D(2, 2);
            try
            {
                if (!picture.LoadImage(File.ReadAllBytes(path))) throw new ArgumentException("this file is not a PNG or JPG picture");
                ChangeShape(PictureShape.Read(picture, recipe.width), -1);
            }
            catch (Exception error) when (error is ArgumentException or IOException)
            {
                _message = error.Message;
            }
            finally
            {
                DestroyImmediate(picture);
            }
        }

        void DrawRecipe()
        {
            Title("Recipe");
            Slider(ref recipe.arrows, recipe.MinArrows, recipe.MaxArrows, "Arrows", "How many arrows the level has, including the ones you drew. They always cover the whole shape, so fewer arrows are longer. The limits follow the number of cells.");
            Slider(ref recipe.difficulty, 0, 100, "Difficulty", "How much arrows block each other. 0: as many free arrows as possible. 100: only one arrow can leave at a time, so there is just one right order.");
            Slider(ref recipe.complexity, 0, 100, "Complexity", "How twisted the arrows are. 0 is as straight as a full board allows, 100 turns at almost every cell.");
            Slider(ref recipe.diagonals, 0, 100, "Diagonals", "How often arrows run diagonally. 0 turns it off. The real share is lower, because a full board needs straight moves too.");
            Slider(ref recipe.timeSeconds, 10, 600, "Time (seconds)", "Time limit written to the level.");
            DrawMechanics();

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                recipe.seed = EditorGUILayout.IntField(new GUIContent("Seed", "The same recipe and seed always give the same boards."), recipe.seed);
                if (GUILayout.Button("New seed", GUILayout.Width(90))) recipe.seed = UnityEngine.Random.Range(1, 1000000);
            }
            Slider(ref attempts, 5, 200, "Boards to try", "Stops earlier, as soon as three boards match the target.");
            EditorGUILayout.LabelField("Target", recipe.TargetRounds == recipe.arrows
                ? $"{recipe.arrows} rounds: only one arrow can leave at a time"
                : $"{recipe.TargetRounds} rounds for {recipe.arrows} arrows, about {recipe.arrows / (float)recipe.TargetRounds:0.#} leave in each");

            if (GUILayout.Button("Generate", GUILayout.Height(30))) Generate();
            if (_message != "") EditorGUILayout.HelpBox(_message, MessageType.Warning);
        }

        // Lists whatever Mechanics.Known holds, so new mechanics show up here on their own.
        void DrawMechanics()
        {
            if (Mechanics.Known.Count == 0)
            {
                EditorGUILayout.LabelField("Mechanics", "None");
                return;
            }
            foreach (string mechanic in Mechanics.Known)
            {
                bool used = recipe.mechanics.Contains(mechanic);
                if (EditorGUILayout.Toggle(mechanic, used) == used) continue;
                recipe.mechanics = used ? recipe.mechanics.Where(m => m != mechanic).ToArray() : recipe.mechanics.Append(mechanic).ToArray();
            }
        }

        void Generate()
        {
            _message = "";
            _found = Array.Empty<Candidate>();
            _holes = Array.Empty<Cell>();
            try
            {
                _found = LevelGenerator.Search(recipe, attempts, Shown,
                    progress => !EditorUtility.DisplayCancelableProgressBar("Level Generator", "Trying boards...", progress));
                if (_found.Count == 0)
                {
                    _holes = LevelGenerator.FindHoles(recipe);
                    _message = "No full board found. Try another number of arrows, or change the red cells on the board.";
                }
            }
            catch (Exception error) when (error is ArgumentException or FormatException)
            {
                _message = error.Message;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            GUIUtility.ExitGUI();
        }

        void DrawResults()
        {
            if (_found.Count == 0) return;
            Title("Best boards");
            saveNumber = Mathf.Max(1, EditorGUILayout.IntField(new GUIContent("Save as level", "Writes level_NN.json."), saveNumber));
            using (new EditorGUILayout.HorizontalScope())
                foreach (var candidate in _found)
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        LevelPreviewDrawer.Draw(GUILayoutUtility.GetRect(100, PreviewHeight, GUILayout.ExpandWidth(true)), candidate.Level, candidate.Data.recipe.drawn.Length);
                        EditorGUILayout.LabelField($"Rounds {candidate.Report.LayerSizes.Count} of {candidate.Level.Arrows.Count}   Free at start {candidate.Report.FreeAtStart}");
                        EditorGUILayout.LabelField($"Win rate {candidate.WinRate:P0}");
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            if (GUILayout.Button("Play")) Play(candidate.Data);
                            if (GUILayout.Button("Save")) Save(candidate.Data);
                        }
                    }
        }

        void DrawLevels()
        {
            Title("Level files");
            if (_rows.Count == 0)
            {
                EditorGUILayout.LabelField("No level files yet.");
                return;
            }
            Columns("File", "Solvable", "Min taps", "Free", "Rounds", "Win rate");
            foreach (var row in _rows)
            {
                using var line = new EditorGUILayout.HorizontalScope();
                if (row.Report == null)
                {
                    GUILayout.Label(row.Name, GUILayout.Width(90));
                    EditorGUILayout.HelpBox(row.Problem, MessageType.Error);
                    continue;
                }
                if (row.Report.Solvable)
                    Cells(row.Name, "yes", row.Report.MinTaps, row.Report.FreeAtStart, row.Report.LayerSizes.Count, row.WinRate.ToString("P0"));
                else
                    Cells(row.Name, "NO, stuck: " + string.Join(", ", row.Report.StuckArrows.Select(id => id + 1)));
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Play", GUILayout.Width(50))) Play(row.Data);
                // Hand-made levels have no recipe to load.
                using (new EditorGUI.DisabledScope(row.Data.recipe == null))
                    if (GUILayout.Button(new GUIContent("Edit recipe", "Loads the sliders this level was made with."), GUILayout.Width(90)))
                    {
                        RecordUndo();
                        recipe = row.Data.recipe.Clone();
                        preset = -1;
                        _holes = Array.Empty<Cell>();
                        if (int.TryParse(row.Name.Split('_').Last(), out int number)) saveNumber = number;
                        _found = Array.Empty<Candidate>();
                        GUI.FocusControl(null);
                    }
            }
        }

        static void Columns(params object[] names)
        {
            using (new EditorGUILayout.HorizontalScope()) Cells(names);
        }

        static void Cells(params object[] values)
        {
            for (int i = 0; i < values.Length; i++)
                GUILayout.Label(values[i].ToString(), GUILayout.Width(i == 0 ? 90 : values.Length == 2 ? 260 : 62));
        }

        void CheckLevels()
        {
            _rows.Clear();
            foreach (string path in LevelFiles.All())
            {
                var row = new Row { Name = Path.GetFileNameWithoutExtension(path) };
                try
                {
                    row.Data = LevelFiles.Read(path);
                    row.Level = LevelFactory.Create(row.Data);
                    row.Report = LevelSolver.Solve(row.Level);
                    row.WinRate = DifficultyMeter.WinRate(row.Level, DifficultyMeter.DefaultGuessChance, 1000, 1);
                }
                catch (FormatException error)
                {
                    row.Problem = error.Message;
                }
                _rows.Add(row);
            }
        }

        void Save(LevelData data)
        {
            string path = LevelFiles.PathOf(saveNumber);
            if (File.Exists(path) && !EditorUtility.DisplayDialog("Replace level?", $"{Path.GetFileName(path)} already exists. Replace it?", "Replace", "Cancel")) return;
            LevelFiles.Save(data, saveNumber);
            saveNumber = LevelFiles.NextFreeNumber();
            CheckLevels();
        }

        static void Play(LevelData data)
        {
            if (EditorApplication.isPlaying)
            {
                FindAnyObjectByType<GameController>()?.Load(LevelFactory.Create(data));
                return;
            }
            MazeOut.Game.LevelPreview.Set(data);
            EditorApplication.EnterPlaymode();
        }

        static void Title(string text)
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
        }

        static void Slider(ref int value, int min, int max, string label, string tooltip) =>
            value = EditorGUILayout.IntSlider(new GUIContent(label, tooltip), value, min, max);
    }
}
