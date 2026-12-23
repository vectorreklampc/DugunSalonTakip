using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using System.Xml.Linq;
using Xunit;

namespace DugunSalonTakip.Tests;

/// <summary>The backend part of docs/architecture.md, "Forbidden dependencies".</summary>
public class ArchitectureTests
{
    private static readonly string[] DataAccess =
        ["Npgsql", "System.Data", "Microsoft.Data", "Microsoft.EntityFrameworkCore", "Dapper"];

    private static readonly string[] Web = ["Microsoft.AspNetCore"];

    internal static readonly string RepositoryRoot = FindRepositoryRoot();

    [Fact]
    public void Domain_references_no_web_database_or_infrastructure_package()
    {
        var domain = RestoredProject.Read("Domain");

        Assert.Empty(domain.Projects);
        Assert.DoesNotContain(domain.Packages, name => IsAny(name, [.. DataAccess, .. Web]));
        Assert.Equal(["Microsoft.NETCore.App"], domain.Frameworks);
        Assert.Empty(PathsLeaving("Domain"));
    }

    [Fact]
    public void Application_references_neither_api_nor_web_client()
    {
        var application = RestoredProject.Read("Application");

        Assert.Equal(["DugunSalonTakip.Domain"], application.Projects);
        Assert.DoesNotContain(application.Packages, name => IsAny(name, Web));
        Assert.Equal(["Microsoft.NETCore.App"], application.Frameworks);
        Assert.Equal(["../Domain/Domain.csproj"], PathsLeaving("Application"));
    }

    [Fact]
    public void Api_reaches_data_only_through_application_use_cases()
    {
        var types = TypesUsedByApi();

        Assert.NotEmpty(types);
        Assert.DoesNotContain(types, type => IsAny(type.Assembly, DataAccess) || IsAny(type.Namespace, DataAccess));
        Assert.DoesNotContain(types, type =>
            type.Assembly == "DugunSalonTakip.Infrastructure" && type.Name != "InfrastructureServices");
        Assert.DoesNotContain(RestoredProject.Read("Api").DirectPackages, name => IsAny(name, DataAccess));
    }

    [Fact]
    public void Operator_reaches_data_only_through_application_use_cases()
    {
        var types = TypesUsedBy("Operator");

        Assert.NotEmpty(types);
        Assert.DoesNotContain(types, type => IsAny(type.Assembly, DataAccess) || IsAny(type.Namespace, DataAccess));
        Assert.DoesNotContain(types, type =>
            type.Assembly == "DugunSalonTakip.Infrastructure" && type.Name != "InfrastructureServices");
        Assert.DoesNotContain(RestoredProject.Read("Operator").DirectPackages, name => IsAny(name, DataAccess));
    }

    [Fact]
    public void Api_cannot_reach_account_administration()
    {
        string[] administration = ["AdministrationServices", "CreateUser", "ResetPassword", "MigrateDatabase"];

        // The operator's tool uses them all, so the names above are the real ones.
        Assert.Empty(administration.Except(TypesUsedBy("Operator").Select(type => type.Name)));
        Assert.Empty(administration.Intersect(TypesUsedBy("Api").Select(type => type.Name)));
        Assert.DoesNotContain("DugunSalonTakip.Operator", RestoredProject.Read("Api").Projects);
    }

    private static bool IsAny(string name, string[] families) => families.Any(family =>
        name.Equals(family, StringComparison.OrdinalIgnoreCase)
        || name.StartsWith(family + ".", StringComparison.OrdinalIgnoreCase));

    /// <summary>Every path in the project file that points out of the project's own folder.</summary>
    private static string[] PathsLeaving(string project)
    {
        var file = XDocument.Load(Path.Combine(ProjectFolder(project), project + ".csproj"));
        var values = file.Descendants().SelectMany(element =>
            element.Attributes().Select(attribute => attribute.Value)
                .Concat(element.HasElements ? [] : [element.Value]));

        return [.. values
            .SelectMany(value => value.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            .Select(value => value.Replace('\\', '/'))
            .Where(value => value.Contains("../", StringComparison.Ordinal)
                || value.Contains("$(", StringComparison.Ordinal)
                || Path.IsPathRooted(value))];
    }

    private static UsedType[] TypesUsedByApi() => TypesUsedBy("Api");

    private static UsedType[] TypesUsedBy(string project)
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, $"DugunSalonTakip.{project}.dll"));
        using var image = new PEReader(stream);
        var metadata = image.GetMetadataReader();

        return [.. metadata.TypeReferences
            .Select(metadata.GetTypeReference)
            .Where(type => type.ResolutionScope.Kind == HandleKind.AssemblyReference)
            .Select(type => new UsedType(
                metadata.GetString(metadata.GetAssemblyReference((AssemblyReferenceHandle)type.ResolutionScope).Name),
                metadata.GetString(type.Namespace),
                metadata.GetString(type.Name)))];
    }

    private static string ProjectFolder(string project) => Path.Combine(RepositoryRoot, "src", "backend", project);

    private static string FindRepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "DugunSalonTakip.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new DirectoryNotFoundException("No DugunSalonTakip.slnx above the test output.");
    }

    private sealed record UsedType(string Assembly, string Namespace, string Name);

    /// <summary>What NuGet resolved for a project, read from its project.assets.json.</summary>
    private sealed record RestoredProject(string[] Projects, string[] Packages, string[] DirectPackages, string[] Frameworks)
    {
        public static RestoredProject Read(string project)
        {
            var file = Path.Combine(ProjectFolder(project), "obj", "project.assets.json");
            using var assets = JsonDocument.Parse(File.ReadAllText(file));
            var libraries = assets.RootElement.GetProperty("libraries").EnumerateObject()
                .Select(library => (Name: library.Name.Split('/')[0], Type: library.Value.GetProperty("type").GetString()))
                .ToArray();
            var framework = assets.RootElement.GetProperty("project").GetProperty("frameworks").EnumerateObject().Single().Value;

            return new RestoredProject(
                [.. libraries.Where(library => library.Type == "project").Select(library => library.Name)],
                [.. libraries.Where(library => library.Type == "package").Select(library => library.Name)],
                Names(framework, "dependencies"),
                Names(framework, "frameworkReferences"));
        }

        private static string[] Names(JsonElement framework, string property) =>
            framework.TryGetProperty(property, out var names) ? [.. names.EnumerateObject().Select(name => name.Name)] : [];
    }
}
