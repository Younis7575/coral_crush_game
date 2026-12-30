using NUnit.Framework;
using EndlessRunner.EditorTools;
namespace EndlessRunner.Tests { public sealed class ProjectTests { [Test] public void NoMissingReferences() { var p = ProjectValidator.Validate(); Assert.IsEmpty(p, string.Join("\n", p)); } } }
