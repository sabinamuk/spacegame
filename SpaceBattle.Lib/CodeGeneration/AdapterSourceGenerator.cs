namespace SpaceBattle.Lib.CodeGeneration;

public sealed class AdapterSourceGenerator
{
    private readonly TemplateProvider _templates;

    public AdapterSourceGenerator(TemplateProvider? templates = null)
    {
        _templates = templates ?? TemplateProvider.Default;
    }

    public string Generate(Type interfaceType)
    {
        var model = AdapterModelBuilder.Build(interfaceType);

        var properties = model.Properties
            .Select(property => RenderProperty(property).TrimEnd())
            .ToList();

        return _templates.Render("AdapterTemplate.txt", new Dictionary<string, string>
        {
            ["AdapterClassName"] = model.AdapterClassName,
            ["InterfaceName"] = model.InterfaceName,
            ["Properties"] = string.Join(Environment.NewLine + Environment.NewLine, properties)
        });
    }

    private string RenderProperty(AdapterPropertyModel property)
    {
        var accessors = new List<string>();

        if (property.CanRead)
        {
            accessors.Add(_templates.Render("AdapterGetterTemplate.txt", new Dictionary<string, string>
            {
                ["PropertyType"] = TypeName(property.PropertyType),
                ["Key"] = property.GetKey
            }).TrimEnd());
        }

        if (property.CanWrite)
        {
            accessors.Add(_templates.Render("AdapterSetterTemplate.txt", new Dictionary<string, string>
            {
                ["PropertyType"] = TypeName(property.PropertyType),
                ["Key"] = property.SetKey
            }).TrimEnd());
        }

        return _templates.Render("AdapterPropertyTemplate.txt", new Dictionary<string, string>
        {
            ["PropertyType"] = TypeName(property.PropertyType),
            ["PropertyName"] = property.Name,
            ["Accessors"] = string.Join(Environment.NewLine, accessors)
        });
    }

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
}
