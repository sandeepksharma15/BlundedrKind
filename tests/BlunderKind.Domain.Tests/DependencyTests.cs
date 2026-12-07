using System.Reflection;
using Xunit;

namespace BlunderKind.Domain.Tests;

public sealed class DependencyTests
{
    [Fact]
    public void Domain_AssemblyReferences_ContainOnlySystemAssemblies()
    {
        Assembly domain = Assembly.Load("BlunderKind.Domain");

        Assert.All(domain.GetReferencedAssemblies(), reference =>
            Assert.True(reference.Name is "System" or "System.Runtime" ||
                reference.Name?.StartsWith("System.", StringComparison.Ordinal) == true,
                $"Unexpected Domain dependency: {reference.FullName}"));
    }
}
