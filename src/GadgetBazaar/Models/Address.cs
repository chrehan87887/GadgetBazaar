namespace GadgetBazaar.Models;

/// <summary>A saved delivery address belonging to a customer (one user -> many addresses).</summary>
public class Address
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string StreetAddress { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string? Province { get; set; }
    public string? PostalCode { get; set; }
    public bool IsDefault { get; set; }

    public string Summary => $"{FullName}, {StreetAddress}, {City}" +
        (string.IsNullOrWhiteSpace(PostalCode) ? string.Empty : $" ({PostalCode})");
}
