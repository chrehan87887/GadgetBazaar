using Microsoft.AspNetCore.Identity;

namespace GadgetBazaar.Models;

/// <summary>
/// ASP.NET Core Identity user. Passwords are never stored in plain text:
/// Identity stores a salted PBKDF2 hash in the PasswordHash column.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public CustomerProfile? CustomerProfile { get; set; }
    public ICollection<Address> Addresses { get; set; } = new List<Address>();
    public Cart? Cart { get; set; }
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}
