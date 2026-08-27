namespace HospitalSystem.Domain.ValueObjects;

public record MedicareNumber
{
    public string Value { get; }

    private MedicareNumber(string value) => Value = value;

    public static MedicareNumber Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Medicare number is required.", nameof(value));

        if (value.Length != 10)
            throw new ArgumentException("Medicare number must be exactly 10 characters.", nameof(value));

        if (!value.All(char.IsLetterOrDigit))
            throw new ArgumentException("Medicare number must be alphanumeric.", nameof(value));

        return new MedicareNumber(value);
    }

    public override string ToString() => Value;
}
