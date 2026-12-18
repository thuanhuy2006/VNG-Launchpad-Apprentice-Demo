using System.Collections.Generic;
using System.IO;
using System.Linq;
using MazeOut.Editor;
using MazeOut.Game;
using NUnit.Framework;

namespace MazeOut.Tests
{
    public class LevelCheckTests
    {
        string _folder;

        [SetUp]
        public void MakeFolder()
        {
            _folder = Path.Combine(Path.GetTempPath(), "MazeOutLevelCheck_" + Path.GetRandomFileName());
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void RemoveFolder() => Directory.Delete(_folder, true);

        void Write(string name, string content) => File.WriteAllText(Path.Combine(_folder, name + ".json"), content);
        void WriteBoard(string name, string board) => Write(name, LevelJson.Write(TestLevels.Data(board)));
        List<LevelCheck> CheckAll() => LevelCheck.ReadAll(LevelFiles.In(_folder));

        [Test]
        public void GoodLevel_ReportsItsNumbers()
        {
            WriteBoard("level_01", TestLevels.Blocked);
            var check = CheckAll().Single();
            Assert.IsTrue(check.IsGood, check.Problem);
            Assert.AreEqual("level_01", check.Name);
            Assert.AreEqual(2, check.Report.MinTaps);
            // The board's time shared out over its 2 taps.
            Assert.AreEqual(TestLevels.Data(TestLevels.Blocked).timeSeconds / 2.0, check.SecondsPerTap, 1e-6);
            Assert.Greater(check.WinRate, 0);
        }

        [Test]
        public void StuckLevel_NamesTheLoop_CountingFromOne()
        {
            WriteBoard("level_01", "6x4: 1 3 D, 1 1 DR, 5 0 L");
            var check = CheckAll().Single();
            Assert.IsFalse(check.IsGood);
            Assert.AreEqual("3 arrows can never leave. Each waits for the next: 2 > 3 > 2", check.Problem);
        }

        [Test]
        public void BrokenFiles_AreReported_AndDoNotStopTheRest([Values("", "{oops", "[]", "{}", "null",
            "{\"width\":3,\"height\":3,\"timeSeconds\":9,\"arrows\":[{\"x\":0,\"y\":0}]}",
            "{\"width\":3,\"height\":3,\"timeSeconds\":9,\"arrows\":[{\"x\":9,\"y\":0,\"moves\":\"U\"}]}",
            "{\"width\":2000000000,\"height\":2000000000,\"timeSeconds\":9,\"arrows\":[{\"x\":0,\"y\":0,\"moves\":\"U\"}]}")] string content)
        {
            Write("a", content);
            WriteBoard("b", TestLevels.Blocked);
            var checks = CheckAll();
            Assert.AreEqual(2, checks.Count);
            Assert.IsFalse(checks[0].IsGood);
            Assert.IsNotEmpty(checks[0].Problem);
            Assert.IsTrue(checks[1].IsGood);
        }

        [Test]
        public void Stopping_KeepsWhatIsDone()
        {
            for (int i = 0; i < 4; i++) WriteBoard("level_" + i, TestLevels.Blocked);
            Assert.AreEqual(2, LevelCheck.ReadAll(LevelFiles.In(_folder), progress => progress < 0.5f).Count);
        }

        [Test]
        public void Command_FailsOnlyWhenALevelIsBad_AndWritesTheReport()
        {
            var lines = new List<string>();
            Assert.AreEqual(2, LevelCheckCommand.Check(_folder, null, lines.Add), "an empty folder must not pass");

            WriteBoard("level_01", TestLevels.Blocked);
            Assert.AreEqual(0, LevelCheckCommand.Check(_folder, null, lines.Add));

            WriteBoard("level_02", TestLevels.Deadlock);
            string report = Path.Combine(_folder, "report.csv");
            lines.Clear();
            Assert.AreEqual(1, LevelCheckCommand.Check(_folder, report, lines.Add));
            StringAssert.StartsWith("level_02: 2 arrows", lines[0]);

            var rows = File.ReadAllLines(report);
            Assert.AreEqual(3, rows.Length);
            StringAssert.StartsWith("\"level_01\",yes,2,1,2,", rows[1]);
            StringAssert.StartsWith("\"level_02\",no,,,,,,\"2 arrows", rows[2]);
        }

        [Test]
        public void Report_UsesPointsForDecimals_InEveryLanguage()
        {
            WriteBoard("level_01", TestLevels.Blocked);
            var language = System.Threading.Thread.CurrentThread.CurrentCulture;
            try
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("vi-VN");
                string row = LevelCheck.ToCsv(CheckAll()).Split('\n')[1];
                Assert.AreEqual(8, row.Split(',').Length, row);
                // A number with a decimal point, whatever time the test boards are given.
                StringAssert.IsMatch(@"(^|,)\d+\.\d\d(,|$)", row.Trim());
            }
            finally
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = language;
            }
        }
    }
}
