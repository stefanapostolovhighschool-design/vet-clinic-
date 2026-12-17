namespace VetClinic.Data.Seeding;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Vet = "Vet";
    public const string Owner = "Owner";

    public static readonly IReadOnlyList<string> All = [Admin, Vet, Owner];
}
