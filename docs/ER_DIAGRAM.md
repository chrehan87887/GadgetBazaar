# GadgetBazaar — Database Design & ER Diagram

EF Core Code-First with Fluent API configuration in
`src/GadgetBazaar/Data/ApplicationDbContext.cs`. Identity tables
(`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, ...) are created by
ASP.NET Core Identity; `ApplicationUser` extends `IdentityUser`.

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : "has roles"
    AspNetRoles ||--o{ AspNetUserRoles : "assigned to"
    ApplicationUser ||--o| CustomerProfile : "1-to-1 profile"
    ApplicationUser ||--o{ Address : "saved addresses"
    ApplicationUser ||--o| Cart : "1-to-1 cart"
    ApplicationUser ||--o{ Order : "places"
    ApplicationUser ||--o{ Review : "writes"
    Category ||--o{ Product : "contains"
    Cart ||--o{ CartItem : "lines"
    Product ||--o{ CartItem : "in carts"
    Order ||--o{ OrderItem : "lines"
    Product ||--o{ OrderItem : "ordered as"
    Order ||--o| Payment : "1-to-1 payment"
    Address ||--o{ Order : "selected at checkout (nullable)"
    Product ||--o{ Review : "reviewed in"

    ApplicationUser {
        string Id PK
        string Email UK
        string PasswordHash "salted hash, never plain text"
        string FullName
        datetime CreatedAt
    }
    CustomerProfile {
        int Id PK
        string UserId FK_UK
        string FullName
        string PhoneNumber
        string City
        date DateOfBirth
    }
    Address {
        int Id PK
        string UserId FK
        string FullName
        string Phone
        string StreetAddress
        string City
        string Province
        string PostalCode
        bool IsDefault
    }
    Category {
        int Id PK
        string Name UK
        string Description
        string ImageUrl
    }
    Product {
        int Id PK
        string Name
        string Sku UK
        string Description
        decimal Price "precision 18,2 check >= 0"
        decimal CompareAtPrice "nullable old price"
        int StockQuantity "check >= 0"
        string ImageUrl
        bool IsActive
        int CategoryId FK
    }
    Cart {
        int Id PK
        string UserId FK_UK "one cart per user"
        datetime UpdatedAt
    }
    CartItem {
        int Id PK
        int CartId FK
        int ProductId FK
        int Quantity "check > 0"
    }
    Order {
        int Id PK
        string OrderNumber UK "GB-yyyyMMdd-XXXXXX"
        string UserId FK
        int AddressId FK "nullable, SetNull on delete"
        string ShippingName "snapshot"
        string ShippingPhone "snapshot"
        string ShippingAddress "snapshot"
        string ShippingCity "snapshot"
        int Status "Pending..Cancelled"
        decimal Subtotal
        decimal DeliveryFee
        decimal TotalAmount
        bool StockRestored "restore-once guard"
        datetime PlacedAt
    }
    OrderItem {
        int Id PK
        int OrderId FK
        int ProductId FK
        string ProductName "snapshot"
        decimal UnitPrice "snapshot"
        int Quantity "check > 0"
        decimal LineTotal
    }
    Payment {
        int Id PK
        int OrderId FK_UK "one payment per order"
        int Method "CashOnDelivery"
        int Status "Pending/Paid/Failed/Refunded/Cancelled"
        decimal Amount
        datetime PaidAt "nullable"
    }
    Review {
        int Id PK
        int ProductId FK
        string UserId FK
        int Rating "check 1..5"
        string Title
        string Comment
        bool IsHidden "admin moderation"
    }
```

## Relationships & delete behaviour

| Relationship | Type | On delete | Why |
|---|---|---|---|
| ApplicationUser → CustomerProfile | 1-to-1 | Cascade | Profile has no meaning without the account |
| ApplicationUser → Address | 1-to-many | Cascade | Addresses belong to the customer |
| ApplicationUser → Cart | 1-to-1 (unique UserId) | Cascade | One DB cart per user |
| Category → Product | 1-to-many | Restrict | Admin must move/delete products before deleting a category |
| Cart → CartItem, Product → CartItem | 1-to-many | Cascade | Cart lines are temporary |
| ApplicationUser → Order | 1-to-many | Restrict | Order history must never vanish with an account |
| Address → Order | 1-to-many (nullable) | SetNull | Order keeps a shipping snapshot, so the address can be deleted |
| Order → OrderItem | 1-to-many | Cascade | Lines belong to the order |
| Product → OrderItem | 1-to-many | Restrict | Past orders keep their product reference; admin deactivates instead of deleting |
| Order → Payment | 1-to-1 (unique OrderId) | Cascade | One COD payment record per order |
| Product/User → Review | 1-to-many | Cascade | Reviews follow product/account |

## Constraints

- **Unique indexes:** `Category.Name`, `Product.Sku`, `Order.OrderNumber`,
  `Cart.UserId`, `CustomerProfile.UserId`, `Payment.OrderId`,
  `CartItem(CartId, ProductId)`, `Review(UserId, ProductId)` — one review per
  customer per product, enforced by the database as well as the service layer.
- **Check constraints:** `Product.Price >= 0`, `Product.StockQuantity >= 0`,
  `CartItem.Quantity > 0`, `OrderItem.Quantity > 0`, `Order.TotalAmount >= 0`,
  `Review.Rating BETWEEN 1 AND 5`.
- **Precision:** all money columns are `decimal(18,2)`.
- **Snapshots (no duplicate-data violation):** `Order` copies shipping details
  and `OrderItem` copies product name/unit price at purchase time, so later
  edits never rewrite history. This is deliberate historical data, not redundancy.
- **Migrations:** `InitialCreate` in `src/GadgetBazaar/Migrations/` creates the
  full SQL Server schema; the app applies migrations on startup
  (`Database.MigrateAsync()`), or run `dotnet ef database update` manually.
