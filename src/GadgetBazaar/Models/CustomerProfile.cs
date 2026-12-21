namespace GadgetBazaar.Models;

/// <summary>Extra customer information kept separate from the Identity account (one-to-one).</summary>
public class CustomerProfile
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public string FullName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? City { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
