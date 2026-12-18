using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MazeOut.Core;

namespace MazeOut.Editor
{
    /// <summary>What the checker found out about one level file.</summary>
    public sealed class LevelCheck
    {
        const int Plays = 300;

        public string Path { get; private set; }
        public string Name => System.IO.Path.GetFileNameWithoutExtension(Path);
        public LevelData Data { get; private set; }
        /// <summary>Null when the file breaks a rule of the format.</summary>
        public Level Level { get; private set; }
        public SolveReport Report { get; private set; }
        /// <summary>Share of games a simulated player wins, see <see cref="DifficultyMeter"/>.</summary>
        public double WinRate { get; private set; }
        /// <summary>What is wrong in plain words, or null for a good level.</summary>
        public string Problem { get; private set; }

        public bool IsGood => Problem == null;
        /// <summary>Time the player has for each tap of the shortest solution.</summary>
        public double SecondsPerTap => Level.TimeSeconds / (double)Report.MinTaps;

        LevelCheck()
        {
        }

        public static LevelCheck Read(string path)
        {
            var check = new LevelCheck { Path = path };
            try
            {
                check.Data = LevelFiles.Read(path);
                check.Level = LevelFactory.Create(check.Data);
                check.Report = LevelSolver.Solve(check.Level);
                if (check.Report.Solvable) check.WinRate = DifficultyMeter.WinRate(check.Level, DifficultyMeter.DefaultGuessChance, Plays, 1);
                else check.Problem = Explain(check.Report);
            }
            // Whatever is in one file, the others still have to be checked.
            catch (Exception error)
            {
                check.Level = null;
                check.Report = null;
                check.Problem = error is FormatException or IOException ? error.Message : $"{error.GetType().Name}: {error.Message}";
            }
            return check;
        }

        /// <param name="onProgress">Gets a value from 0 to 1 and returns false to stop.</param>
        public static List<LevelCheck> ReadAll(IReadOnlyList<string> paths, Func<float, bool> onProgress = null)
        {
            var checks = new List<LevelCheck>();
            foreach (string path in paths)
            {
                if (onProgress != null && !onProgress(checks.Count / (float)paths.Count)) break;
                checks.Add(Read(path));
            }
            return checks;
        }

        /// <summary>Numbers arrows from 1, like the error messages for level files.</summary>
        static string Explain(SolveReport report)
        {
            if (report.StoppedByPortal)
                return $"{report.StuckArrows.Count} arrows can never leave. Arrow {report.Deadlock[0] + 1} flies into a portal it cannot pass: "
                    + "a closed side, an exit, or an entrance with no uses left";
            string loop = string.Join(" > ", report.Deadlock.Append(report.Deadlock[0]).Select(id => id + 1));
            return $"{report.StuckArrows.Count} arrows can never leave. Each waits for the next: {loop}";
        }

        public static string ToCsv(IEnumerable<LevelCheck> checks)
        {
            var csv = new StringBuilder("level,solvable,min_taps,free_at_start,rounds,win_rate,seconds_per_tap,problem\n");
            foreach (var check in checks)
            {
                csv.Append(Quote(check.Name)).Append(check.IsGood ? ",yes" : ",no");
                if (check.IsGood)
                    csv.Append(FormattableString.Invariant($",{check.Report.MinTaps},{check.Report.FreeAtStart},{check.Report.LayerSizes.Count},{check.WinRate:0.000},{check.SecondsPerTap:0.00},"));
                else
                    csv.Append(",,,,,,").Append(Quote(check.Problem));
                csv.Append('\n');
            }
            return csv.ToString();
        }

        static string Quote(string text) => $"\"{text.Replace("\"", "\"\"").Replace("\r", "").Replace('\n', ' ')}\"";
    }
}
