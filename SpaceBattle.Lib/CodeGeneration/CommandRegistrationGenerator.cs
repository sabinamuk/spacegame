using System.Linq.Expressions;
using System.Reflection;

namespace SpaceBattle.Lib.CodeGeneration;

public sealed class CommandRegistrationGenerator
{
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
            var constructors = type.GetConstructors();

            if (constructors.Length != 1)
            {
                errors.Add($"{type.FullName}: expected exactly one public constructor, found {constructors.Length}.");
                continue;
            }

            var parameters = constructors[0].GetParameters();
            var nonInterface = parameters.FirstOrDefault(parameter => !parameter.ParameterType.IsInterface);

            if (nonInterface is not null)
            {
                errors.Add($"{type.FullName}: parameter '{nonInterface.Name}' is not an interface.");
                continue;
            }

            factories.Add((type.Name, type, CompileFactory(constructors[0])));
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
            var name = "Commands." + type.FullName!.Replace('+', '_').Replace('.', '_');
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
