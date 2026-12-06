using System.Text.Json;
using SpaceBattle.Lib.Commands;

namespace SpaceBattle.Lib.Server;

public interface IEndpoint
{
    RoutingResult Receive(string json);
}

public sealed class Endpoint(
    ICommandFactory factory,
    MessageRouter router,
    IReadOnlyDictionary<string, Func<JsonElement, object[]>> bindings) : IEndpoint
{
    public RoutingResult Receive(string json)
    {
        using var document = JsonDocument.Parse(json);
        var message = document.RootElement;
        if (message.ValueKind != JsonValueKind.Object)
            throw new JsonException("Expected a command object.");

        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in message.EnumerateObject())
            if (!names.Add(property.Name))
                throw new JsonException($"Duplicate field '{property.Name}'.");

        var name = RequiredString(message, "command");
        var matchId = RequiredString(message, "matchId");
        if (!bindings.TryGetValue(name, out var bind))
            throw new JsonException($"Unsupported command '{name}'.");

        var command = factory.Create("Commands." + name, bind(message.Clone()));
        return router.Route(matchId, command);
    }

    private static string RequiredString(JsonElement message, string name)
    {
        if (!message.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(value.GetString()))
            throw new JsonException($"Expected a non-empty string field '{name}'.");
        return value.GetString()!;
    }
}
