using NERQIA.Application.Common;
using NERQIA.Domain.Common;

namespace NERQIA.Tests;

public sealed class ArchitectureSmokeTests
{
    [Test]
    public void DomainAndApplicationAssembliesRemainSeparatedFromInfrastructure()
    {
        var domainReferences = typeof(DomainAssemblyMarker)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name);

        var applicationReferences = typeof(ApplicationAssemblyMarker)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name);

        Assert.Multiple(() =>
        {
            Assert.That(domainReferences, Does.Not.Contain("NERQIA.Infrastructure"));
            Assert.That(applicationReferences, Does.Not.Contain("NERQIA.Infrastructure"));
        });
    }
}
