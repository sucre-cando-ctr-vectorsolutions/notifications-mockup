using HotChocolate;
using HotChocolate.Language;
using HotChocolate.Types;

namespace Api.GraphQL.Scalars;

/// <summary>
/// Maps the SDL scalar "DateTime" to .NET DateTimeOffset.
/// Serialises as ISO-8601 string (round-trip format "O").
/// </summary>
public sealed class DateTimeOffsetType : ScalarType<DateTimeOffset, StringValueNode>
{
    public DateTimeOffsetType()
        : base("DateTime", BindingBehavior.Implicit)
    {
        Description = "ISO-8601 date-time with optional timezone offset. Stored as timestamptz in PostgreSQL.";
    }

    public override IValueNode ParseResult(object? resultValue) => resultValue switch
    {
        DateTimeOffset dto => new StringValueNode(dto.ToString("O")),
        DateTime dt => new StringValueNode(
            new DateTimeOffset(dt, TimeSpan.Zero).ToString("O")),
        string s => new StringValueNode(s),
        null => NullValueNode.Default,
        _ => throw new SerializationException(
            ErrorBuilder.New()
                .SetMessage($"Cannot parse result of type {resultValue.GetType()} to DateTime scalar.")
                .Build(),
            this)
    };

    protected override DateTimeOffset ParseLiteral(StringValueNode valueSyntax)
    {
        if (DateTimeOffset.TryParse(valueSyntax.Value, out var dto))
            return dto;

        throw new SerializationException(
            ErrorBuilder.New()
                .SetMessage($"Cannot parse '{valueSyntax.Value}' as DateTime scalar.")
                .Build(),
            this);
    }

    protected override StringValueNode ParseValue(DateTimeOffset runtimeValue) =>
        new(runtimeValue.ToString("O"));

    public override object? Serialize(object? runtimeValue) => runtimeValue switch
    {
        DateTimeOffset dto => dto.ToString("O"),
        DateTime dt => new DateTimeOffset(dt, TimeSpan.Zero).ToString("O"),
        null => null,
        _ => throw new SerializationException(
            ErrorBuilder.New()
                .SetMessage($"Cannot serialize {runtimeValue.GetType()} as DateTime.")
                .Build(),
            this)
    };

    public override bool TryDeserialize(object? resultValue, out object? runtimeValue)
    {
        runtimeValue = null;
        switch (resultValue)
        {
            case null:
                return true;
            case string s when DateTimeOffset.TryParse(s, out var dto):
                runtimeValue = dto;
                return true;
            case DateTimeOffset dto:
                runtimeValue = dto;
                return true;
            default:
                return false;
        }
    }
}
