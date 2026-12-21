using System.ComponentModel.DataAnnotations;
using GadgetBazaar.Models;

namespace GadgetBazaar.ViewModels;

public class ProductListViewModel
{
    public List<Product> Products { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public Dictionary<int, (double Average, int Count)> Ratings { get; set; } = new();
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string Sort { get; set; } = "newest";
}

public class ProductDetailsViewModel
{
    public Product Product { get; set; } = null!;
    public List<Review> Reviews { get; set; } = new();
    public double AverageRating { get; set; }
    public bool CanReview { get; set; }
    public Review? OwnReview { get; set; }
    public List<Product> RelatedProducts { get; set; } = new();
    public Dictionary<int, (double Average, int Count)> RelatedRatings { get; set; } = new();
}

public class ReviewViewModel
{
    public int ProductId { get; set; }

    [Range(1, 5, ErrorMessage = "Please choose a rating between 1 and 5 stars.")]
    public int Rating { get; set; } = 5;

    [StringLength(120)]
    public string? Title { get; set; }

    [Required, StringLength(1000)]
    public string Comment { get; set; } = string.Empty;
}

public class CartViewModel
{
    public Cart? Cart { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal Total { get; set; }
    public List<string> StockErrors { get; set; } = new();
}

public class CheckoutViewModel
{
    public Cart Cart { get; set; } = null!;
    public List<Address> Addresses { get; set; } = new();
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal Total { get; set; }

    [Display(Name = "Delivery address")]
    public int? SelectedAddressId { get; set; }

    // Optional "add a new address during checkout" fields.
    public AddressViewModel NewAddress { get; set; } = new();
    public bool UseNewAddress { get; set; }
}

public class HomeViewModel
{
    public List<Category> Categories { get; set; } = new();
    public List<Product> FeaturedProducts { get; set; } = new();
    public List<Product> LatestProducts { get; set; } = new();
    public Dictionary<int, (double Average, int Count)> Ratings { get; set; } = new();
}
