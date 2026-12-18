using System.Linq;
using MazeOut.Core;
using NUnit.Framework;

namespace MazeOut.Tests
{
    public class SetupTests
    {
        [Test]
        public void CoreAssembly_HasNoEngineReference()
        {
            var engineRefs = typeof(Direction).Assembly.GetReferencedAssemblies()
                .Select(a => a.Name)
                .Where(n => n.StartsWith("UnityEngine") || n.StartsWith("UnityEditor"));
            CollectionAssert.IsEmpty(engineRefs);
        }
    }
}
