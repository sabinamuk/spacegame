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
        var model = AdapterModelBuilder.Build(interfaceType);
        return _cache.GetOrAdd(interfaceType, _ => Build(model));
    }

    public object Create(Type interfaceType, IDictionary<string, object> item) =>
        Activator.CreateInstance(GetOrCreate(interfaceType), item)!;

    public T Create<T>(IDictionary<string, object> item) where T : class => (T)Create(typeof(T), item);

    public string GetSource(Type interfaceType) => new AdapterSourceGenerator().Generate(interfaceType);

    private static ModuleBuilder CreateModule()
    {
        var assemblyName = new AssemblyName("SpaceBattle.Lib.DynamicAdapters");
        return AssemblyBuilder
            .DefineDynamicAssembly(assemblyName, AssemblyBuilderAccess.Run)
            .DefineDynamicModule("Main");
    }

    private static Type Build(AdapterModel model)
    {
        var name = "SpaceBattle.Lib.Generated." + model.AdapterClassName + "_" + Interlocked.Increment(ref _counter);

        var typeBuilder = Module.DefineType(name, TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.Class);
        typeBuilder.AddInterfaceImplementation(model.InterfaceType);

        var itemField = typeBuilder.DefineField(
            "_item",
            typeof(IDictionary<string, object>),
            FieldAttributes.Private | FieldAttributes.InitOnly);

        BuildConstructor(typeBuilder, itemField);

        foreach (var property in model.Properties)
            BuildProperty(typeBuilder, model.InterfaceType, property, itemField);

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
        AdapterPropertyModel property,
        FieldBuilder itemField)
    {
        var propertyInfo = interfaceType.GetProperty(property.Name)!;
        var propertyBuilder = typeBuilder.DefineProperty(
            property.Name,
            PropertyAttributes.None,
            property.PropertyType,
            Type.EmptyTypes);

        if (property.CanRead)
            BuildGetter(typeBuilder, propertyInfo, property, itemField, propertyBuilder);

        if (property.CanWrite)
            BuildSetter(typeBuilder, propertyInfo, property, itemField, propertyBuilder);
    }

    private static void BuildGetter(
        TypeBuilder typeBuilder,
        PropertyInfo propertyInfo,
        AdapterPropertyModel property,
        FieldBuilder itemField,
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
        il.Emit(OpCodes.Ldstr, property.GetKey);
        il.Emit(OpCodes.Call, typeof(PropertyAccess).GetMethod(nameof(PropertyAccess.Get))!.MakeGenericMethod(property.PropertyType));
        il.Emit(OpCodes.Ret);

        propertyBuilder.SetGetMethod(getter);
        typeBuilder.DefineMethodOverride(getter, propertyInfo.GetGetMethod()!);
    }

    private static void BuildSetter(
        TypeBuilder typeBuilder,
        PropertyInfo propertyInfo,
        AdapterPropertyModel property,
        FieldBuilder itemField,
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
        il.Emit(OpCodes.Ldstr, property.SetKey);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Call, typeof(PropertyAccess).GetMethod(nameof(PropertyAccess.Set))!.MakeGenericMethod(property.PropertyType));
        il.Emit(OpCodes.Ret);

        propertyBuilder.SetSetMethod(setter);
        typeBuilder.DefineMethodOverride(setter, propertyInfo.GetSetMethod()!);
    }
}
