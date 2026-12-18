using System.Collections.Generic;
using MazeOut.Game;
using NUnit.Framework;
using UnityEngine;

namespace MazeOut.Tests
{
    public class ArrowPathMathTests
    {
        static readonly Vector2[] Path = { new(0, 0), new(0, 1), new(1, 1), new(3, 1) };

        [Test]
        public void Slice_AtRest_IsTheBody()
        {
            var result = new List<Vector2>();
            ArrowPathMath.Slice(Path, 0f, 2f, result);
            CollectionAssert.AreEqual(new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1) }, result);
        }

        [Test]
        public void Slice_WhileMoving_BendsAroundTheCorner()
        {
            var result = new List<Vector2>();
            ArrowPathMath.Slice(Path, 1.5f, 3.5f, result);
            CollectionAssert.AreEqual(new[] { new Vector2(0.5f, 1), new Vector2(1, 1), new Vector2(2.5f, 1) }, result);
        }

        // Up one cell into a portal at (0,1), out of one at (5,5) and two cells to the right.
        static readonly Vector2[] Through = { new(0, 0), new(0, 1), new(5, 5), new(7, 5) };
        static readonly bool[] Jumps = { false, false, true, false };

        [Test]
        public void SliceRuns_SplitsAtAPortal()
        {
            var runs = new List<List<Vector2>>();
            ArrowPathMath.SliceRuns(Through, Jumps, 0.5f, 2f, runs);

            Assert.AreEqual(2, runs.Count);
            CollectionAssert.AreEqual(new[] { new Vector2(0, 0.5f), new Vector2(0, 1) }, runs[0]);
            CollectionAssert.AreEqual(new[] { new Vector2(5, 5), new Vector2(6, 5) }, runs[1]);
        }

        [Test]
        public void SliceRuns_WithoutAPortalInReach_IsOneRun()
        {
            var runs = new List<List<Vector2>>();
            ArrowPathMath.SliceRuns(Through, Jumps, 1.5f, 3f, runs);

            Assert.AreEqual(1, runs.Count);
            CollectionAssert.AreEqual(new[] { new Vector2(5.5f, 5), new Vector2(7, 5) }, runs[0]);
        }

        [Test]
        public void PointAt_FollowsThePathThroughThePortal()
        {
            Assert.AreEqual(new Vector2(0, 0.5f), ArrowPathMath.PointAt(Through, Jumps, 0.5f, out var up));
            Assert.AreEqual(Vector2.up, up);
            Assert.AreEqual(new Vector2(6.5f, 5), ArrowPathMath.PointAt(Through, Jumps, 2.5f, out var right));
            Assert.AreEqual(Vector2.right, right);
        }

        [Test]
        public void Length_LeavesOutTheJump() => Assert.AreEqual(3f, ArrowPathMath.Length(Through, Jumps), 1e-5);
    }
}
