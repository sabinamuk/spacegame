using System.Reflection;

namespace SpaceBattle.Lib.CodeGeneration;

public sealed record AdapterPropertyModel(
    string Name,
    Type PropertyType,
    string GetKey,
    string SetKey,
    bool CanRead,
    bool CanWrite);

public sealed record AdapterModel(
    Type InterfaceType,
    string InterfaceName,
    string AdapterClassName,
    IReadOnlyList<AdapterPropertyModel> Properties);

public static class AdapterModelBuilder
{
    public static AdapterModel Build(Type interfaceType)
    {
        Validate(interfaceType);

        var interfaceName = interfaceType.FullName ?? interfaceType.Name;
        var sourceInterfaceName = interfaceName.Replace('+', '.');
        var adapterName = Sanitize(interfaceType) + "Adapter";

        var properties = interfaceType
            .GetProperties()
            .Select(property => new AdapterPropertyModel(
                property.Name,
                property.PropertyType,
                $"Properties.{interfaceName}.{property.Name}",
                $"Properties.{interfaceName}.{property.Name}",
                property.CanRead,
                property.CanWrite))
            .ToList();

        return new AdapterModel(interfaceType, sourceInterfaceName, adapterName, properties);
    }

    private static string Sanitize(Type interfaceType) =>
        interfaceType.FullName!.Replace('+', '_').Replace('.', '_');

    private static void Validate(Type interfaceType)
    {
        if (!interfaceType.IsInterface)
            throw new ArgumentException("Target type must be an interface.", nameof(interfaceType));

        if (interfaceType.IsGenericType)
            throw new ArgumentException("Generic interfaces are not supported.", nameof(interfaceType));

        if (interfaceType.GetInterfaces().Length > 0)
            throw new ArgumentException("Interface inheritance is not supported.", nameof(interfaceType));

        if (interfaceType.GetEvents().Length > 0)
            throw new ArgumentException("Events are not supported; adapters describe properties only.", nameof(interfaceType));

        foreach (var method in interfaceType.GetMethods())
        {
            if (!method.IsSpecialName)
                throw new ArgumentException($"Method '{method.Name}' is not supported; adapters describe properties only.", nameof(interfaceType));
        }

        foreach (var property in interfaceType.GetProperties())
        {
            if (property.GetIndexParameters().Length > 0)
                throw new ArgumentException($"Indexer '{property.Name}' is not supported.", nameof(interfaceType));
        }
    }
}
