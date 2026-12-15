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
    }
}
