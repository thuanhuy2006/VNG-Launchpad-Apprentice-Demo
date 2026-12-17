using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;

namespace MazeOut.PlayTests
{
    static class Wait
    {
        /// <summary>Fails the test if the condition does not come true in time.</summary>
        public static IEnumerator Until(Func<bool> condition, float seconds, string otherwise)
        {
            for (float time = 0f; !condition(); time += Time.deltaTime)
            {
                if (time > seconds) Assert.Fail(otherwise);
                yield return null;
            }
        }
    }
}
