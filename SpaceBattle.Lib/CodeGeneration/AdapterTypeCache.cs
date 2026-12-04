using System.Collections.Concurrent;

namespace SpaceBattle.Lib.CodeGeneration;

public sealed class AdapterTypeCache
{
    private readonly ConcurrentDictionary<Type, Type> _types = new();

    public int Count => _types.Count;

    public Type GetOrAdd(Type interfaceType, Func<Type, Type> factory) => _types.GetOrAdd(interfaceType, factory);

    public bool TryGet(Type interfaceType, out Type? adapterType) => _types.TryGetValue(interfaceType, out adapterType);
}
