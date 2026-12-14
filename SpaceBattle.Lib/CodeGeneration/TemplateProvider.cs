using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace SpaceBattle.Lib.CodeGeneration;

public sealed class TemplateProvider
{
    public static TemplateProvider Default { get; } = new();

    private readonly ConcurrentDictionary<string, string> _cache = new(StringComparer.Ordinal);

    public string Get(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return _cache.GetOrAdd(name, Load);
    }

    public string Render(string name, IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        var rendered = Get(name);

        foreach (var (key, value) in values)
            rendered = rendered.Replace("{{" + key + "}}", value, StringComparison.Ordinal);

        var unresolved = Regex.Match(rendered, "\\{\\{(?<name>[^}]+)\\}\\}");

        if (unresolved.Success)
            throw new InvalidOperationException($"Template '{name}' has unresolved placeholder '{unresolved.Groups["name"].Value}'.");

        return rendered;
    }

    private static string Load(string name)
    {
        var assembly = typeof(TemplateProvider).Assembly;
        var resource = "SpaceBattle.Lib.CodeGeneration.Templates." + name;

        using var stream = assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"Template '{name}' is missing: embedded resource '{resource}' was not found.");

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
