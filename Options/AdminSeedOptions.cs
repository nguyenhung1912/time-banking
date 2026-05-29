namespace time_banking.Options;

public sealed class AdminSeedOptions
{
    public const string SectionName = "AdminSeed";

    public string Email { get; set; } = "admin@timebanking.local";
    public string Password { get; set; } = "Admin123!";
    public string FirstName { get; set; } = "System";
    public string LastName { get; set; } = "Admin";
}
