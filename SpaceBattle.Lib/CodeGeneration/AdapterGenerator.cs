using System.Reflection;
using System.Reflection.Emit;

namespace SpaceBattle.Lib.CodeGeneration;

public sealed class AdapterGenerator
{
    private static readonly ModuleBuilder Module = CreateModule();
    private static int _counter;

    private readonly AdapterTypeCache _cache;

    public AdapterGenerator(AdapterTypeCache? cache = null)
    {
        _cache = cache ?? new AdapterTypeCache();
    }

    public Type GetOrCreate(Type interfaceType)
    {
        Validate(interfaceType);
        return _cache.GetOrAdd(interfaceType, Build);
    }

    public object Create(Type interfaceType, IDictionary<string, object> item) =>
        Activator.CreateInstance(GetOrCreate(interfaceType), item)!;

    public T Create<T>(IDictionary<string, object> item) where T : class => (T)Create(typeof(T), item);

    private static ModuleBuilder CreateModule()
    {
        var assemblyName = new AssemblyName("SpaceBattle.Lib.DynamicAdapters");
        return AssemblyBuilder
            .DefineDynamicAssembly(assemblyName, AssemblyBuilderAccess.Run)
            .DefineDynamicModule("Main");
    }

    private static Type Build(Type interfaceType)
    {
        var name = "SpaceBattle.Lib.Generated."
                   + Sanitize(interfaceType)
                   + "_"
                   + Interlocked.Increment(ref _counter)
                   + "Adapter";

        var typeBuilder = Module.DefineType(name, TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.Class);
        typeBuilder.AddInterfaceImplementation(interfaceType);

        var itemField = typeBuilder.DefineField(
            "_item",
            typeof(IDictionary<string, object>),
            FieldAttributes.Private | FieldAttributes.InitOnly);

        BuildConstructor(typeBuilder, itemField);

        foreach (var property in interfaceType.GetProperties())
            BuildProperty(typeBuilder, interfaceType, property, itemField);

        return typeBuilder.CreateType()!;
    }

    private static void BuildConstructor(TypeBuilder typeBuilder, FieldBuilder itemField)
    {
        var constructor = typeBuilder.DefineConstructor(
            MethodAttributes.Public,
            CallingConventions.Standard,
            new[] { typeof(IDictionary<string, object>) });

        var il = constructor.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Call, typeof(object).GetConstructor(Type.EmptyTypes)!);
        il.Emit(OpCodes.Ldarg_1);

        var notNull = il.DefineLabel();
        il.Emit(OpCodes.Brtrue_S, notNull);
        il.Emit(OpCodes.Ldstr, "item");
        il.Emit(OpCodes.Newobj, typeof(ArgumentNullException).GetConstructor(new[] { typeof(string) })!);
        il.Emit(OpCodes.Throw);

        il.MarkLabel(notNull);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Stfld, itemField);
        il.Emit(OpCodes.Ret);
    }

    private static void BuildProperty(
        TypeBuilder typeBuilder,
        Type interfaceType,
        PropertyInfo property,
        FieldBuilder itemField)
    {
        var key = $"Properties.{interfaceType.FullName}.{property.Name}";
        var propertyBuilder = typeBuilder.DefineProperty(
            property.Name,
            PropertyAttributes.None,
            property.PropertyType,
            Type.EmptyTypes);

        if (property.CanRead)
            BuildGetter(typeBuilder, property, itemField, key, propertyBuilder);

        if (property.CanWrite)
            BuildSetter(typeBuilder, property, itemField, key, propertyBuilder);
    }

    private static void BuildGetter(
        TypeBuilder typeBuilder,
        PropertyInfo property,
        FieldBuilder itemField,
        string key,
        PropertyBuilder propertyBuilder)
    {
        var getter = typeBuilder.DefineMethod(
            "get_" + property.Name,
            MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.Final
            | MethodAttributes.HideBySig | MethodAttributes.NewSlot,
            property.PropertyType,
            Type.EmptyTypes);

        var il = getter.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, itemField);
        il.Emit(OpCodes.Ldstr, key);
        il.Emit(OpCodes.Call, typeof(PropertyAccess).GetMethod(nameof(PropertyAccess.Get))!.MakeGenericMethod(property.PropertyType));
        il.Emit(OpCodes.Ret);

        propertyBuilder.SetGetMethod(getter);
        typeBuilder.DefineMethodOverride(getter, property.GetGetMethod()!);
    }

    private static void BuildSetter(
        TypeBuilder typeBuilder,
        PropertyInfo property,
        FieldBuilder itemField,
        string key,
        PropertyBuilder propertyBuilder)
    {
        var setter = typeBuilder.DefineMethod(
            "set_" + property.Name,
            MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.Final
            | MethodAttributes.HideBySig | MethodAttributes.NewSlot,
            typeof(void),
            new[] { property.PropertyType });

        var il = setter.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, itemField);
        il.Emit(OpCodes.Ldstr, key);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Call, typeof(PropertyAccess).GetMethod(nameof(PropertyAccess.Set))!.MakeGenericMethod(property.PropertyType));
        il.Emit(OpCodes.Ret);

        propertyBuilder.SetSetMethod(setter);
        typeBuilder.DefineMethodOverride(setter, property.GetSetMethod()!);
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

            if (!property.CanRead && !property.CanWrite)
                throw new ArgumentException($"Property '{property.Name}' has no accessors.", nameof(interfaceType));
        }
    }
}
