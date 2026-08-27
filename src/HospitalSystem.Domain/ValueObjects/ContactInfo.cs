namespace HospitalSystem.Domain.ValueObjects;

public record ContactInfo
{
    public string PhoneNumber { get; }
    public string Email { get; }

    private ContactInfo(string phoneNumber, string email)
    {
        PhoneNumber = phoneNumber;
        Email = email;
    }

    public static ContactInfo Create(string phoneNumber, string email)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
            throw new ArgumentException("Phone number is required.", nameof(phoneNumber));

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new ArgumentException("Valid email is required.", nameof(email));

        return new ContactInfo(phoneNumber, email);
    }
}
