using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MazeOut.Core;
using UnityEditor;
using UnityEngine;

namespace MazeOut.Editor
{
    /// <summary>Checks a whole folder of levels and shows, tap by tap, how each is solved or where it gets stuck.</summary>
    public sealed class LevelCheckWindow : EditorWindow
    {
        const float RowHeight = 20f;
        const float SideWidth = 380f;
        static readonly Color Next = new Color32(0x12, 0xB8, 0x86, 0xFF);
        static readonly Color Waiting = new Color32(0x9D, 0xB2, 0xD6, 0xFF);
        static readonly Color Deadlocked = new Color32(0xE0, 0x31, 0x31, 0xFF);

        sealed class Column
        {
            public string Title, Tooltip;
            public float Width;
            public Func<LevelCheck, string> Text;
            public Func<LevelCheck, IComparable> Key;
        }

        static readonly Column[] Columns =
        {
            new() { Title = "Level", Tooltip = "File name.", Width = 110, Text = c => c.Name, Key = c => c.Name },
            new() { Title = "Min taps", Tooltip = "Fewest taps that clear the board. Every arrow has to be tapped once, and the order below proves that once is enough.", Width = 65, Text = c => c.Report.MinTaps.ToString(), Key = c => c.Report.MinTaps },
            new() { Title = "Rounds", Tooltip = "Rounds needed when all free arrows leave at once. Close to the number of taps means there is nearly one right order.", Width = 60, Text = c => c.Report.LayerSizes.Count.ToString(), Key = c => c.Report.LayerSizes.Count },
            new() { Title = "Free", Tooltip = "Arrows that can leave at the start.", Width = 45, Text = c => c.Report.FreeAtStart.ToString(), Key = c => c.Report.FreeAtStart },
            new() { Title = "Win rate", Tooltip = "How often a simulated player wins who guesses one tap in four and has 3 hearts. Lower is harder.", Width = 65, Text = c => c.WinRate.ToString("P0"), Key = c => c.WinRate },
            new() { Title = "Sec / tap", Tooltip = "Time limit divided by the fewest taps.", Width = 65, Text = c => c.SecondsPerTap.ToString("0.0"), Key = c => c.SecondsPerTap },
        };

        [SerializeField] string folder = LevelFiles.Folder;
        [SerializeField] bool onlyProblems;
        [SerializeField] int sortedBy;
        [SerializeField] bool descending;
        [SerializeField] string selected = "";
        [SerializeField] int step;

        List<LevelCheck> _checks = new();
        LevelCheck[] _shown = Array.Empty<LevelCheck>();
        Vector2 _scroll;
        string _message = "";

        [MenuItem("MazeOut/Check Levels")]
        static void Open() => GetWindow<LevelCheckWindow>("Check Levels").minSize = new Vector2(820, 480);

        void OnEnable() => Check();

        void Check()
        {
            var paths = LevelFiles.In(folder);
            try
            {
                _checks = LevelCheck.ReadAll(paths, progress =>
                    paths.Length < 20 || !EditorUtility.DisplayCancelableProgressBar("Check Levels", $"{paths.Length} levels...", progress));
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            _message = _checks.Count < paths.Length ? $"Stopped after {_checks.Count} of {paths.Length} levels." : "";
            Arrange();
        }

        // Problems always come first, they are what one is looking for.
        void Arrange()
        {
            var column = Columns[Mathf.Clamp(sortedBy, 0, Columns.Length - 1)];
            IComparable Key(LevelCheck check) => check.IsGood || sortedBy == 0 ? column.Key(check) : null;
            var sorted = _checks.Where(check => !onlyProblems || !check.IsGood).OrderBy(check => check.IsGood);
            _shown = (descending ? sorted.ThenByDescending(Key, Comparer<IComparable>.Default) : sorted.ThenBy(Key, Comparer<IComparable>.Default)).ToArray();
            if (_shown.All(check => check.Path != selected)) Select(_shown.FirstOrDefault());
        }

        void Select(LevelCheck check)
        {
            selected = check?.Path ?? "";
            step = check?.Report is { Solvable: false } ? check.Report.Order.Count : 0;
        }

        void OnGUI()
        {
            DrawToolbar();
            if (_message != "") EditorGUILayout.HelpBox(_message, MessageType.Warning);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope()) DrawTable();
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(SideWidth)))
                    DrawSelected(_shown.FirstOrDefault(check => check.Path == selected));
            }
        }

        void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button(new GUIContent($"Folder: {Path.GetFileName(folder.TrimEnd('/', '\\'))}", folder + "\nClick to choose another folder of level files."), EditorStyles.toolbarButton)) ChooseFolder();
                if (GUILayout.Button("Check again", EditorStyles.toolbarButton)) Check();
                bool only = GUILayout.Toggle(onlyProblems, "Only problems", EditorStyles.toolbarButton);
                if (only != onlyProblems)
                {
                    onlyProblems = only;
                    Arrange();
                }
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(_checks.Count == 0))
                    if (GUILayout.Button(new GUIContent("Export CSV...", "Saves the table for a spreadsheet."), EditorStyles.toolbarButton)) Export();
            }

            int bad = _checks.Count(check => !check.IsGood);
            if (_checks.Count == 0) EditorGUILayout.HelpBox("No level files in this folder.", MessageType.Info);
            else if (bad == 0) EditorGUILayout.HelpBox($"All {_checks.Count} levels can be solved.", MessageType.Info);
            else EditorGUILayout.HelpBox($"{bad} of {_checks.Count} levels have a problem.", MessageType.Error);
        }

        void ChooseFolder()
        {
            string chosen = EditorUtility.OpenFolderPanel("Folder with level files", folder, "");
            if (chosen != "")
            {
                folder = chosen;
                Check();
            }
            GUIUtility.ExitGUI();
        }

        void Export()
        {
            string path = EditorUtility.SaveFilePanel("Export level check", "", "levels.csv", "csv");
            if (path != "")
                try
                {
                    File.WriteAllText(path, LevelCheck.ToCsv(_checks));
                }
                // Usually because a spreadsheet still has it open.
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    _message = error.Message;
                }
            GUIUtility.ExitGUI();
        }

        void DrawTable()
        {
            var header = GUILayoutUtility.GetRect(100, RowHeight, GUILayout.ExpandWidth(true));
            for (int i = 0; i < Columns.Length; i++)
            {
                string arrow = i != sortedBy ? "" : descending ? " ▼" : " ▲";
                var cell = CellOf(header, i);
                if (!GUI.Button(cell, new GUIContent(Columns[i].Title + arrow, Columns[i].Tooltip), EditorStyles.miniButtonMid)) continue;
                descending = i == sortedBy && !descending;
                sortedBy = i;
                Arrange();
            }

            var area = GUILayoutUtility.GetRect(100, 100, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            MoveWithKeys(area.height);
            var content = new Rect(0, 0, area.width - 16, _shown.Length * RowHeight);
            _scroll = GUI.BeginScrollView(area, _scroll, content);
            // Only the rows in sight, so that a thousand levels scroll as smoothly as ten.
            int first = Mathf.Max(0, Mathf.FloorToInt(_scroll.y / RowHeight));
            int last = Mathf.Min(_shown.Length, Mathf.CeilToInt((_scroll.y + area.height) / RowHeight));
            for (int i = first; i < last; i++) DrawRow(new Rect(0, i * RowHeight, content.width, RowHeight), _shown[i], i);
            GUI.EndScrollView();
        }

        static Rect CellOf(Rect row, int column)
        {
            float x = row.x;
            for (int i = 0; i < column; i++) x += Columns[i].Width;
            return new Rect(x, row.y, Columns[column].Width, row.height);
        }

        void DrawRow(Rect row, LevelCheck check, int index)
        {
            if (check.Path == selected) EditorGUI.DrawRect(row, new Color(0.24f, 0.49f, 0.91f, 0.35f));
            else if (index % 2 == 1) EditorGUI.DrawRect(row, new Color(0.5f, 0.5f, 0.5f, 0.08f));

            GUI.Label(CellOf(row, 0), check.Name);
            if (check.IsGood)
                for (int i = 1; i < Columns.Length; i++) GUI.Label(CellOf(row, i), Columns[i].Text(check));
            else
            {
                var rest = CellOf(row, 1);
                var old = GUI.contentColor;
                GUI.contentColor = EditorGUIUtility.isProSkin ? new Color(1f, 0.5f, 0.5f) : new Color(0.75f, 0.1f, 0.1f);
                GUI.Label(new Rect(rest.x, row.y, row.xMax - rest.x, row.height), new GUIContent(check.Problem, check.Problem));
                GUI.contentColor = old;
            }

            if (Event.current.type != EventType.MouseDown || !row.Contains(Event.current.mousePosition)) return;
            Select(check);
            GUI.FocusControl(null);
            Event.current.Use();
        }

        void MoveWithKeys(float height)
        {
            var press = Event.current;
            if (press.type != EventType.KeyDown || press.keyCode is not (KeyCode.UpArrow or KeyCode.DownArrow) || _shown.Length == 0) return;
            int at = Array.FindIndex(_shown, check => check.Path == selected) + (press.keyCode == KeyCode.UpArrow ? -1 : 1);
            at = Mathf.Clamp(at, 0, _shown.Length - 1);
            Select(_shown[at]);
            _scroll.y = Mathf.Clamp(_scroll.y, (at + 1) * RowHeight - height, at * RowHeight);
            press.Use();
        }

        // At the tails, to find the arrows the message speaks of.
        static void DrawNumbers(Rect area, LevelCheck check)
        {
            var grid = new LevelPreviewDrawer.Grid(area, check.Level.Width, check.Level.Height);
            var style = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            foreach (int id in check.Report.Deadlock)
            {
                var tail = check.Level.Arrows[id].Cells[0];
                var box = new Rect(0, 0, 22, 15) { center = grid.ToWindow(tail.X, tail.Y) };
                EditorGUI.DrawRect(box, Deadlocked);
                GUI.Label(box, (id + 1).ToString(), style);
            }
        }

        void DrawSelected(LevelCheck check)
        {
            if (check == null)
            {
                GUILayout.Label("Pick a level to see its solution.");
                return;
            }

            GUILayout.Label(check.Name, EditorStyles.boldLabel);
            if (!check.IsGood) EditorGUILayout.HelpBox(check.Problem, MessageType.Error);
            if (check.Level == null)
            {
                if (GUILayout.Button("Open file")) EditorUtility.OpenWithDefaultApp(check.Path);
                return;
            }

            var order = check.Report.Order;
            step = Mathf.Clamp(step, 0, order.Count);
            var gone = new HashSet<int>(order.Take(step));
            var area = GUILayoutUtility.GetRect(100, 100, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            LevelPreviewDrawer.Draw(area, check.Level, arrow =>
                gone.Contains(arrow.Id) ? null
                : check.Report.Deadlock.Contains(arrow.Id) ? Deadlocked
                : step < order.Count && order[step] == arrow.Id ? Next
                : Waiting);
            DrawNumbers(area, check);

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(step == 0))
                    if (GUILayout.Button("◀", GUILayout.Width(30))) step--;
                step = Mathf.RoundToInt(GUILayout.HorizontalSlider(step, 0, order.Count));
                using (new EditorGUI.DisabledScope(step >= order.Count))
                    if (GUILayout.Button("▶", GUILayout.Width(30))) step++;
            }
            GUILayout.Label(step < order.Count ? $"Tap {step + 1} of {order.Count}: arrow {order[step] + 1} (green)"
                : check.IsGood ? $"Clear after {order.Count} taps. Fewer is impossible: each arrow needs one."
                : "Nothing can leave any more. Red arrows wait for each other: try turning one of them around.", EditorStyles.wordWrappedLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Play")) LevelFiles.Play(check.Data);
                if (GUILayout.Button("Open file")) EditorUtility.OpenWithDefaultApp(check.Path);
            }
        }
    }
}
