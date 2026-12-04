namespace SpaceBattle.Lib.Values;

public sealed record Username
{
    public const int MinLength = 3;
    public const int MaxLength = 32;

    public string Value { get; }

    public Username(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Username cannot be empty.", nameof(value));

        var trimmed = value.Trim();

        if (trimmed.Length < MinLength || trimmed.Length > MaxLength)
            throw new ArgumentException($"Username must be between {MinLength} and {MaxLength} characters.", nameof(value));

        foreach (var symbol in trimmed)
        {
            if (!char.IsAsciiLetterOrDigit(symbol) && symbol != '_')
                throw new ArgumentException("Username may contain only latin letters, digits and underscore.", nameof(value));
        }

        Value = trimmed;
    }

    public override string ToString() => Value;
}
