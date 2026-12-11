using System.Reflection;

namespace TicoDriver.ArchitectureTests;

/// <summary>
/// Single place that knows the modules and layers of the modular monolith.
/// Adding a module requires an ADR (see CLAUDE.md), so this list is intentionally explicit.
/// </summary>
public static class ModuleCatalog
{
    public const string RootNamespace = "TicoDriver";

    public static readonly string[] Modules = ["Identity", "Billing", "Core", "Notifications"];

    public static readonly string[] Layers = ["Domain", "Application", "Infrastructure", "Contracts"];

    public static IEnumerable<object[]> AllModuleLayers() =>
        from module in Modules
        from layer in Layers
        select new object[] { module, layer };

    public static IEnumerable<object[]> AllModules() =>
        Modules.Select(module => new object[] { module });

    // Loaded by name: the test project references every project, so the dlls sit next to the tests.
    public static Assembly Load(string module, string layer) =>
        Assembly.Load($"{RootNamespace}.{module}.{layer}");

    public static Assembly LoadBuildingBlocks() =>
        Assembly.Load($"{RootNamespace}.BuildingBlocks");

    public static string Namespace(string module, string layer) =>
        $"{RootNamespace}.{module}.{layer}";

    // NetArchTest matches namespace prefixes; a pattern with a trailing dot silently matches nothing.
    public static string ModulePrefix(string module) => $"{RootNamespace}.{module}";

    public static IEnumerable<string> OtherModules(string module) =>
        Modules.Where(other => other != module);
}
