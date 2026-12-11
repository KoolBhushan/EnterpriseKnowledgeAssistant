using System.Reflection;

namespace EnterpriseKnowledgeAssistant.Architecture.Tests;

public sealed class CleanArchitectureDependencyTests
{
    private static readonly Assembly DomainAssembly =
        typeof(Domain.Entities.KnowledgeDocument).Assembly;

    private static readonly Assembly ApplicationAssembly =
        typeof(Application.DependencyInjection).Assembly;

    private static readonly Assembly InfrastructureAssembly =
        typeof(Infrastructure.DependencyInjection).Assembly;

    [Fact]
    public void Domain_ShouldNotReferenceApplicationInfrastructureOrPresentation()
    {
        var referenced = DomainAssembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();

        Assert.DoesNotContain("EnterpriseKnowledgeAssistant.Application", referenced);
        Assert.DoesNotContain("EnterpriseKnowledgeAssistant.Infrastructure", referenced);
        Assert.DoesNotContain("EnterpriseKnowledgeAssistant.Presentation.Wpf", referenced);
        Assert.DoesNotContain("Microsoft.Extensions.DependencyInjection", referenced);
    }

    [Fact]
    public void Application_ShouldNotReferenceInfrastructureOrPresentation()
    {
        var referenced = ApplicationAssembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();

        Assert.Contains("EnterpriseKnowledgeAssistant.Domain", referenced);
        Assert.DoesNotContain("EnterpriseKnowledgeAssistant.Infrastructure", referenced);
        Assert.DoesNotContain("EnterpriseKnowledgeAssistant.Presentation.Wpf", referenced);
    }

    [Fact]
    public void Infrastructure_ShouldNotReferencePresentation()
    {
        var referenced = InfrastructureAssembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();

        Assert.DoesNotContain("EnterpriseKnowledgeAssistant.Presentation.Wpf", referenced);
    }
}
