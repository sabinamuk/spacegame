using System.Linq.Expressions;
using System.Reflection;
using System.Text;

namespace SpaceBattle.Lib.CodeGeneration;

public sealed class CommandRegistrationGenerator
{
    private readonly TemplateProvider _templates;

    public CommandRegistrationGenerator(TemplateProvider? templates = null)
    {
        _templates = templates ?? TemplateProvider.Default;
    }

    public IReadOnlyList<string> Register(Assembly assembly, Func<Type, bool>? filter = null) =>
        Register(assembly.GetTypes(), filter);

    public IReadOnlyList<string> Register(IEnumerable<Type> types, Func<Type, bool>? filter = null)
    {
        ArgumentNullException.ThrowIfNull(types);

        var candidates = types
            .Where(type => type is { IsClass: true, IsAbstract: false, IsPublic: true })
            .Where(type => typeof(ICommand).IsAssignableFrom(type))
            .Where(type => type.Name.EndsWith("Command", StringComparison.Ordinal))
            .Where(type => filter?.Invoke(type) ?? true)
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .ToList();

        var errors = new List<string>();
        var factories = new List<(string Alias, Type Type, Func<object[], object> Factory)>();

        foreach (var type in candidates)
        {
            if (!TryInspect(type, out var constructor, out var error))
            {
                errors.Add(error!);
                continue;
            }

            factories.Add((type.Name, type, CompileFactory(constructor!)));
        }

        if (errors.Count > 0)
            throw new InvalidOperationException(
                "Cannot register commands:" + Environment.NewLine + string.Join(Environment.NewLine, errors));

        var aliases = factories
            .GroupBy(factory => factory.Alias, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

        var registered = new List<string>();

        foreach (var (alias, type, factory) in factories)
        {
            var name = RegistrationName(type);
            Register(name, factory);
            registered.Add(name);

            if (aliases[alias] == 1)
            {
                var shortName = "Commands." + alias;
                Register(shortName, factory);
                registered.Add(shortName);
            }
        }

        return registered;
    }

    public string GenerateSource(Type commandType)
    {
        ArgumentNullException.ThrowIfNull(commandType);

        if (commandType is not { IsClass: true, IsAbstract: false, IsPublic: true }
            || !typeof(ICommand).IsAssignableFrom(commandType)
            || !commandType.Name.EndsWith("Command", StringComparison.Ordinal))
            throw new ArgumentException($"Type '{commandType.FullName}' is not a command.", nameof(commandType));

        if (!TryInspect(commandType, out var constructor, out var error))
            throw new InvalidOperationException(error);

        var parameters = constructor!.GetParameters();
        var arguments = new StringBuilder();

        for (var index = 0; index < parameters.Length; index++)
        {
            if (index > 0)
                arguments.Append(", ");

            arguments.Append('(')
                .Append(TypeName(parameters[index].ParameterType))
                .Append(")args[")
                .Append(index)
                .Append(']');
        }

        return _templates.Render("CommandRegistrationTemplate.txt", new Dictionary<string, string>
        {
            ["CommandName"] = commandType.Name,
            ["RegistrationKey"] = RegistrationName(commandType),
            ["CommandType"] = TypeName(commandType),
            ["ConstructorArguments"] = arguments.ToString()
        });
    }

    private static bool TryInspect(Type type, out ConstructorInfo? constructor, out string? error)
    {
        constructor = null;
        error = null;

        var constructors = type.GetConstructors();

        if (constructors.Length != 1)
        {
            error = $"{type.FullName}: expected exactly one public constructor, found {constructors.Length}.";
            return false;
        }

        var nonInterface = constructors[0]
            .GetParameters()
            .FirstOrDefault(parameter => !parameter.ParameterType.IsInterface);

        if (nonInterface is not null)
        {
            error = $"{type.FullName}: parameter '{nonInterface.Name}' is not an interface.";
            return false;
        }

        constructor = constructors[0];
        return true;
    }

    private static string RegistrationName(Type type) =>
        "Commands." + type.FullName!.Replace('+', '_').Replace('.', '_');

    private static string TypeName(Type type)
    {
        if (type == typeof(string))
            return "string";

        if (type == typeof(bool))
            return "bool";

        if (type == typeof(int))
            return "int";

        if (type == typeof(long))
            return "long";

        if (type == typeof(double))
            return "double";

        if (type.IsArray)
            return TypeName(type.GetElementType()!) + "[]";

        return (type.FullName ?? type.Name).Replace('+', '.');
    }

    private static Func<object[], object> CompileFactory(ConstructorInfo constructor)
    {
        var arguments = Expression.Parameter(typeof(object[]), "args");
        var converted = constructor
            .GetParameters()
            .Select((parameter, index) => (Expression)Expression.Convert(
                Expression.ArrayIndex(arguments, Expression.Constant(index)),
                parameter.ParameterType))
            .ToArray();

        var create = Expression.New(constructor, converted);
        return Expression.Lambda<Func<object[], object>>(Expression.Convert(create, typeof(object)), arguments).Compile();
    }

    private static void Register(string name, Func<object[], object> factory) =>
        App.Ioc.Resolve<App.ICommand>("IoC.Register", name, factory).Execute();
}
