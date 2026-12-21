# GadgetBazaar — ASP.NET Core MVC E-Commerce Semester Project

**GadgetBazaar** is an original online mobile-accessories store for Pakistan
(chargers & cables, audio, cases & protection, power banks, smart gadgets).
Prices are in PKR and payment is **Cash on Delivery** — no card data is ever
collected or stored.

Built with **ASP.NET Core MVC 10, C#, Entity Framework Core (Code-First),
SQL Server, Bootstrap 5, Docker, GitHub Actions CI/CD**, and ready to deploy
to **Microsoft Azure App Service + Azure SQL**.

## Features (all 12 assignment modules)

| # | Module | Where it lives |
|---|--------|----------------|
| 1 | Registration & authentication (scaffolded Identity UI, hashed passwords, Admin/Customer roles) | `Areas/Identity/Pages/Account/` |
| 2 | Profile, contact details, change password, delivery addresses CRUD | `Controllers/ProfileController.cs` |
| 3 | Product management + validated image upload, price/stock | `Controllers/AdminProductsController.cs` (scaffolded + customized) |
| 4 | Category CRUD + browse by category | `Controllers/CategoriesController.cs` (scaffolded + customized), `ProductsController` |
| 5 | Browse, details, search by name, category filter, price sort, availability + ratings | `Controllers/ProductsController.cs` |
| 6 | Database cart per user, quantities, subtotal/total, stock validation | `Controllers/CartController.cs`, `Services/CartService.cs` |
| 7 | Orders, unique order numbers, history, status tracking, admin status updates | `Controllers/OrdersController.cs`, `AdminOrdersController.cs` |
| 8 | Checkout, address selection/add-new, summary, delivery-fee rule, COD + payment status | `Controllers/CheckoutController.cs`, `Services/OrderService.cs` |
| 9 | Admin dashboard (customers/products/orders/sales/pending) + management screens | `Controllers/AdminController.cs` + `Admin*Controller.cs` |
| 10 | Inventory: transactional stock decrement, over-order prevention, restore on cancel (once) | `Services/OrderService.cs` |
| 11 | Verified-purchase reviews/ratings, one per user per product (editable), admin moderation | `Controllers/ReviewsController.cs`, `AdminReviewsController.cs`, `Services/ReviewService.cs` |
| 12 | Customer order history + admin sales/product-wise/status reports with CSV export | `Controllers/AdminReportsController.cs` |

**Delivery rule:** free delivery on subtotals of **Rs 5,000+**, otherwise **Rs 250**
(`Services/PricingRules.cs` — single source of truth, covered by tests).

## Tech stack

- **Frontend:** HTML5, CSS3, JavaScript, Bootstrap 5 (bundled in `wwwroot/lib`)
- **Backend:** C# / ASP.NET Core MVC 10, dependency injection, ViewModels,
  server-side + client-side (jQuery Validation) validation, antiforgery tokens
- **Database:** Microsoft SQL Server via EF Core Code-First + migrations
  (`src/GadgetBazaar/Migrations/`)
- **Auth:** ASP.NET Core Identity (salted password hashing, roles, lockout)
- **Tests:** xUnit (`tests/GadgetBazaar.Tests`) — pricing, cart, orders/inventory, reviews
- **DevOps:** Dockerfile + docker-compose (app + SQL Server), GitHub Actions CI/CD

## Seeded demo accounts (development only — change before production)

| Role | Email | Password |
|------|-------|----------|
| Admin | `admin@gadgetbazaar.pk` | `Admin@123` |
| Customer | `customer@gadgetbazaar.pk` | `Customer@123` |

The customer account already has a delivered order (so product reviews can be
tested immediately) and one pending order. Seed values can be overridden with
environment variables `Seed__AdminPassword`, `Seed__CustomerPassword`, etc.

## Run locally (Windows + SQL Server / LocalDB)

Prerequisites: .NET 10 SDK, SQL Server (or LocalDB), EF Core tools
(`dotnet tool install --global dotnet-ef`).

```powershell
git clone <your-github-repo-url>
cd GadgetBazaar

# Point the app at your SQL Server (stored in user-secrets, not in git):
dotnet user-secrets set "ConnectionStrings:DefaultConnection" `
  "Server=(localdb)\MSSQLLocalDB;Database=GadgetBazaarDb;Trusted_Connection=True;TrustServerCertificate=True" `
  --project src/GadgetBazaar

dotnet run --project src/GadgetBazaar
```

Open the printed URL (default `http://localhost:5080`). On first start the app
applies EF Core migrations and seeds roles, demo accounts, 5 categories and
12 products automatically. To apply migrations manually instead:

```powershell
dotnet ef database update --project src/GadgetBazaar
```

### Run without SQL Server (quick demo / testing only)

A config switch exists **only** for local dev/test machines without SQL Server.
Production and Docker always use SQL Server.

```bash
DatabaseProvider=Sqlite \
ConnectionStrings__DefaultConnection="Data Source=gadgetbazaar-dev.db" \
dotnet run --project src/GadgetBazaar
```

## Run with Docker (app + SQL Server)

```bash
cp .env.example .env      # edit passwords in .env (git-ignored)
docker compose up --build
```

Open <http://localhost:8080>. SQL Server data and product uploads persist in
named Docker volumes. Stop with `docker compose down` (add `-v` to wipe data).

## Run tests

```bash
dotnet test GadgetBazaar.slnx
```

## GitHub + CI/CD

1. Create a GitHub repository and push this project:
   `git remote add origin <repo-url>` then `git push -u origin main`.
2. `.github/workflows/ci-cd.yml` runs on every push/PR to `main`:
   checkout → install .NET 10 SDK → restore → build → **run tests** →
   publish artifact → build Docker image.
3. Optional: set repository variable `PUBLISH_DOCKER_IMAGE=true` to also push
   the image to GitHub Container Registry (GHCR).

## Deploy to Azure

1. In the Azure Portal create: **App Service** (Linux, .NET 10) and
   **Azure SQL Database** (or SQL Server on a VM).
2. In App Service → *Configuration*, add:
   - `ConnectionStrings__DefaultConnection` = Azure SQL connection string
   - `DatabaseProvider` = `SqlServer`
   - `Seed__AdminPassword` / `Seed__CustomerPassword` = strong passwords
3. Download the App Service **publish profile**. In GitHub → *Settings →
   Secrets and variables → Actions* add:
   - Secret `AZURE_WEBAPP_PUBLISH_PROFILE` = publish profile contents
   - Variable `AZURE_WEBAPP_NAME` = your App Service name
   - Variable `ENABLE_AZURE_DEPLOY` = `true`
4. Push to `main`. The `deploy-azure` job publishes the app; on startup it
   applies EF Core migrations and seeds demo data. Verify the public URL and
   log in as admin.
5. For production, review migrations before applying them and take a database
   backup first (assignment requirement for controlled deployments).

## Project structure

```
GadgetBazaar/
├── src/GadgetBazaar/            ASP.NET Core MVC web app
│   ├── Areas/Identity/          Scaffolded Identity UI pages (Login/Register/Logout)
│   ├── Controllers/             MVC controllers (storefront + Admin* + scaffolded Categories)
│   ├── Models/                  Entities (ApplicationUser, Product, Order, ...)
│   ├── Data/                    DbContext (Fluent API), seeder, design-time factory
│   ├── Migrations/              EF Core Code-First migrations (SQL Server)
│   ├── Services/                CartService, OrderService, ReviewService, PricingRules
│   ├── ViewModels/              Form/report view models with validation
│   ├── Views/                   Razor views (Bootstrap storefront + admin panel)
│   └── wwwroot/                 CSS/JS, Bootstrap/jQuery libs, product images, uploads
├── tests/GadgetBazaar.Tests/    xUnit tests
├── docs/                        ER diagram, testing report, project/viva guide
├── Dockerfile                   Multi-stage .NET 10 image (non-root)
├── docker-compose.yml           App + SQL Server 2022
└── .github/workflows/ci-cd.yml  Build/test/Docker/Azure pipeline
```

## Scaffolding

Category management, admin product management and the Identity
Login/Register/Logout/AccessDenied pages were generated with the real
ASP.NET Core scaffolding tool (`dotnet-aspnet-codegenerator`), then customized
so all business rules still hold. Exact commands that were run (from
`src/GadgetBazaar/`):

```bash
dotnet add package Microsoft.VisualStudio.Web.CodeGeneration.Design --version 10.0.3
dotnet add package Microsoft.EntityFrameworkCore.Tools --version 10.0.16
dotnet add package Microsoft.AspNetCore.Identity.UI --version 10.0.16
dotnet tool install -g dotnet-aspnet-codegenerator --version 10.0.3

# CRUD controller + views for Category (Module 4)
dotnet aspnet-codegenerator controller -name CategoriesController -async \
  -m Category -dc ApplicationDbContext -udl -scripts -outDir Controllers

# CRUD controller + views for Product, admin side (Module 3)
dotnet aspnet-codegenerator controller -name AdminProductsController -async \
  -m Product -dc ApplicationDbContext -udl -scripts -outDir Controllers

# Identity UI pages (Module 1)
dotnet aspnet-codegenerator identity -dc ApplicationDbContext \
  --files "Account.Login;Account.Register;Account.Logout;Account.AccessDenied"
```

What the generator produced: `CategoriesController` and
`AdminProductsController` with Index/Create/Edit/Details/Delete views, and
Razor Pages under `Areas/Identity/Pages/Account/`.

What was customized afterwards (scaffolding only generates plain CRUD):
Admin-role-only authorization on both controllers; category delete blocked
while products exist and unique category names; product image upload
validation (jpg/png/webp/svg, max 2 MB, GUID file names) instead of a plain
ImageUrl text box; unique SKU and price/stock validation; products in past
orders are deactivated instead of deleted; site theme/admin layout applied
to the generated views; registration also assigns the **Customer** role and
creates the `CustomerProfile`; login counts failures toward lockout and
sends admins to the dashboard. The old hand-written
`AdminCategoriesController`/`AccountController` were removed so there is one
flow for each feature. Routes: `/Categories`, `/AdminProducts`,
`/Identity/Account/Login|Register|Logout`.

## Documentation

- [ER diagram & database design](docs/ER_DIAGRAM.md)
- [Testing report](docs/TESTING_REPORT.md)
- [Project guide + viva preparation (Roman Urdu / English)](docs/PROJECT_GUIDE.md)

## Security notes

- Passwords are hashed by ASP.NET Core Identity; no plain-text passwords anywhere.
- No secrets in git: connection strings come from user-secrets / environment
  variables; `.env` is git-ignored. Seeded demo passwords must be changed in production.
- Role-based authorization (`[Authorize(Roles = "Admin")]`), antiforgery tokens on
  all POST forms, EF Core parameterized queries, upload type/size validation.
