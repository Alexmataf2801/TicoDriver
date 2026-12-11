using NetArchTest.Rules;
using Shouldly;

namespace TicoDriver.ArchitectureTests;

/// <summary>
/// Enforces the dependency rules of CLAUDE.md section 3:
/// layers point inwards and a module only talks to another one through its Contracts.
/// </summary>
public class ModuleDependencyTests
{
    [Fact]
    public void Every_project_can_be_loaded()
    {
        // Guards against vacuous passes: a rule over an assembly that failed to load proves nothing.
        foreach (var module in ModuleCatalog.Modules)
        {
            foreach (var layer in ModuleCatalog.Layers)
            {
                ModuleCatalog.Load(module, layer).GetName().Name
                    .ShouldBe(ModuleCatalog.Namespace(module, layer));
            }
        }

        ModuleCatalog.LoadBuildingBlocks().GetName().Name.ShouldBe("TicoDriver.BuildingBlocks");
    }

    [Theory]
    [MemberData(nameof(ModuleCatalog.AllModules), MemberType = typeof(ModuleCatalog))]
    public void Domain_depends_on_nothing_else_of_the_solution(string module)
    {
        var forbidden = ModuleCatalog.Layers
            .Where(layer => layer != "Domain")
            .Select(layer => ModuleCatalog.Namespace(module, layer))
            .Concat(ModuleCatalog.OtherModules(module).Select(ModuleCatalog.ModulePrefix))
            .Append($"{ModuleCatalog.RootNamespace}.BuildingBlocks")
            .ToArray();

        AssertNoDependency(ModuleCatalog.Load(module, "Domain"), forbidden);
    }

    [Theory]
    [MemberData(nameof(ModuleCatalog.AllModules), MemberType = typeof(ModuleCatalog))]
    public void Application_does_not_depend_on_Infrastructure_nor_on_other_modules_internals(string module)
    {
        var forbidden = new[] { ModuleCatalog.Namespace(module, "Infrastructure") }
            .Concat(ForeignInternals(module))
            .ToArray();

        AssertNoDependency(ModuleCatalog.Load(module, "Application"), forbidden);
    }

    [Theory]
    [MemberData(nameof(ModuleCatalog.AllModules), MemberType = typeof(ModuleCatalog))]
    public void Infrastructure_does_not_depend_on_other_modules_internals(string module)
    {
        AssertNoDependency(ModuleCatalog.Load(module, "Infrastructure"), ForeignInternals(module).ToArray());
    }

    [Theory]
    [MemberData(nameof(ModuleCatalog.AllModules), MemberType = typeof(ModuleCatalog))]
    public void Contracts_do_not_depend_on_the_internals_of_any_module(string module)
    {
        var forbidden = ModuleCatalog.Layers
            .Where(layer => layer != "Contracts")
            .Select(layer => ModuleCatalog.Namespace(module, layer))
            .Concat(ForeignInternals(module))
            .ToArray();

        AssertNoDependency(ModuleCatalog.Load(module, "Contracts"), forbidden);
    }

    [Fact]
    public void BuildingBlocks_do_not_depend_on_any_module()
    {
        var forbidden = ModuleCatalog.Modules.Select(ModuleCatalog.ModulePrefix).ToArray();

        AssertNoDependency(ModuleCatalog.LoadBuildingBlocks(), forbidden);
    }

    // Everything of another module except its Contracts project.
    private static IEnumerable<string> ForeignInternals(string module) =>
        ModuleCatalog.OtherModules(module).SelectMany(other => new[] { "Domain", "Application", "Infrastructure" }
            .Select(layer => ModuleCatalog.Namespace(other, layer)));

    private static void AssertNoDependency(System.Reflection.Assembly assembly, string[] forbiddenNamespaces)
    {
        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbiddenNamespaces)
            .GetResult();

        var offenders = (result.FailingTypes ?? []).Select(type => type.FullName);
        result.IsSuccessful.ShouldBeTrue(
            $"{assembly.GetName().Name} has forbidden dependencies: {string.Join(", ", offenders)}");
    }
}
