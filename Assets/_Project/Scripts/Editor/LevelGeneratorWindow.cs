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
        [SerializeField] int attempts = 300;
        [SerializeField] int saveNumber;

        IReadOnlyList<Candidate> _found = Array.Empty<Candidate>();
        readonly List<Row> _rows = new();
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

        void OnEnable()
        {
            if (saveNumber < 1) saveNumber = LevelFiles.NextFreeNumber();
            CheckLevels();
        }

        // Level files may have been edited outside Unity.
        void OnFocus() => CheckLevels();

        void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            DrawRecipe();
            DrawResults();
            DrawLevels();
            EditorGUILayout.EndScrollView();
        }

        void DrawRecipe()
        {
            Title("Recipe");
            Slider(ref recipe.arrows, 1, recipe.MaxArrows, "Arrows", "How many arrows the level has. The limit grows with the board and with Fill.");
            Slider(ref recipe.difficulty, 0, 100, "Difficulty", "How much arrows block each other. Higher means longer chains and fewer free arrows.");
            Slider(ref recipe.complexity, 0, 100, "Complexity", "How twisted the arrows are. 0 is almost straight.");
            Slider(ref recipe.diagonals, 0, 100, "Diagonals", "Share of diagonal moves. 0 turns them off.");
            Slider(ref recipe.fill, 10, 100, "Fill", "Share of the board covered by arrows. With more fill the arrows get longer.");
            Slider(ref recipe.width, LevelRecipe.MinSize, LevelRecipe.MaxWidth, "Width", "Columns.");
            Slider(ref recipe.height, LevelRecipe.MinSize, LevelRecipe.MaxHeight, "Height", "Rows.");
            Slider(ref recipe.timeSeconds, 10, 600, "Time (seconds)", "Time limit written to the level.");
            DrawMechanics();

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                recipe.seed = EditorGUILayout.IntField(new GUIContent("Seed", "The same recipe and seed always give the same boards."), recipe.seed);
                if (GUILayout.Button("New seed", GUILayout.Width(90))) recipe.seed = UnityEngine.Random.Range(1, 1000000);
            }
            Slider(ref attempts, 10, 2000, "Boards to try", "More boards take longer but match the recipe better.");
            EditorGUILayout.LabelField("Target", $"about {recipe.TargetLayers} rounds, {recipe.TargetWinRate:P0} win rate");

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
            try
            {
                _found = LevelGenerator.Search(recipe, attempts, Shown,
                    progress => !EditorUtility.DisplayCancelableProgressBar("Level Generator", "Trying boards...", progress));
                if (_found.Count == 0) _message = "No board fitted all arrows. Use fewer arrows or a larger board.";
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
                        LevelPreviewDrawer.Draw(GUILayoutUtility.GetRect(100, PreviewHeight, GUILayout.ExpandWidth(true)), candidate.Level);
                        EditorGUILayout.LabelField($"Rounds {candidate.Report.LayerSizes.Count}   Free at start {candidate.Report.FreeAtStart}");
                        EditorGUILayout.LabelField($"Win rate {candidate.WinRate:P0}   Fill {candidate.Fill:P0}");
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
                        recipe = row.Data.recipe.Clone();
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
