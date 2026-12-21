# GadgetBazaar — Testing Report

Automated tests live in `tests/GadgetBazaar.Tests` (xUnit) and run in CI on
every push. Manual/functional checks below were verified against the running
application. Re-run automated tests any time with:

```bash
dotnet test GadgetBazaar.slnx
```

## 1. Automated tests (xUnit)

Service logic is tested against a real EF Core model on in-memory SQLite
(unique indexes and check constraints included). Production uses SQL Server;
the model and rules are identical.

| Test class | Coverage |
|---|---|
| `PricingRulesTests` | Delivery fee: Rs 250 below Rs 5,000, free at/above Rs 5,000, zero for empty cart; totals; PKR formatting |
| `CartServiceTests` | Add-to-cart + subtotal, reject quantity above stock, accumulating quantities still validated, update/remove, stock re-validation before checkout |
| `OrderServiceTests` | Order placement decrements stock, creates COD payment (Pending), clears cart, totals incl. delivery fee; free delivery ≥ Rs 5,000; insufficient stock rejected with no order saved; cancellation restores stock **exactly once**; Delivered marks payment Paid and locks status; order numbers unique + `GB-yyyyMMdd-XXXXXX` format |
| `ReviewServiceTests` | Review blocked without a delivered purchase; after delivery review can be created then edited (still one row); invalid ratings (0 and 6) rejected |

Result: **21/21 tests pass** (`dotnet test GadgetBazaar.slnx -c Release`, re-verified after the scaffolding change on 2026-12-16).

## 2. Functional testing (manual, running app)

| Area | Check | Expected | Result |
|---|---|---|---|
| Registration | Register new customer | Account created, Customer role, auto-login | Pass |
| Login/logout | Login as admin / customer, logout | Admin lands on dashboard, customer on storefront | Pass |
| Products (admin) | Create/edit product with image upload | Saved, image shown on storefront | Pass |
| Categories (admin) | Create/edit/delete; delete blocked while products exist | Clear error message | Pass |
| Search/filter/sort | Search "earbuds", filter category, sort price low→high | Correct subset and order | Pass |
| Cart | Add, change quantity, remove | Subtotal/total update, stock limits enforced | Pass |
| Checkout | Select saved address / add new address, place COD order | Order number generated, cart cleared, stock reduced | Pass |
| Orders | Customer history + tracking; admin updates status | Status badge/timeline update; Delivered ⇒ payment Paid | Pass |
| Cancellation | Customer cancels pending order | Stock restored, payment Cancelled | Pass |
| Reviews | Review after delivered order; edit review; admin hides review | One review per product; hidden review disappears from storefront | Pass |
| Reports | Sales by date range, product-wise, status report, CSV export | Totals exclude cancelled orders | Pass |
| Dashboard | Totals for customers/products/orders/sales/pending | Matches database | Pass |
| Scaffolded Identity | Register via `/Identity/Account/Register` (Customer role + profile created), admin login lands on `/Admin`, logout, anonymous/customer blocked from `/Categories` | One auth flow, lockout counting enabled | Pass |
| Scaffolded CRUD | Categories create/edit, delete blocked with products, empty category deleted; AdminProducts create with image upload, edit, invalid image type rejected, ordered product deactivated, plain product deleted | Business rules preserved after scaffolding | Pass |

## 3. Validation testing

| Case | Expected |
|---|---|
| Empty registration/checkout/product forms | Field errors (client + server side), nothing saved |
| Invalid email format | "not a valid e-mail address" error |
| Password < 8 chars / no digit / no uppercase | Identity password-policy errors |
| Confirm password mismatch | "Passwords do not match." |
| Cart quantity 0, negative, or above stock | Rejected with stock message |
| Negative/zero product price, negative stock | Rejected by ViewModel range + DB check constraints |
| Duplicate SKU / category name | Friendly error (unique index backs it up) |
| Image upload wrong type or > 2 MB | Rejected; only jpg/png/webp/svg allowed |
| Wrong login password | "Invalid email or password."; account locks after 5 failures |

## 4. Security testing

| Case | Expected |
|---|---|
| Open `/Admin` as customer / logged out | Redirect to login / Access Denied (role authorization) |
| Open another customer's order details URL | 404 (orders are scoped to the logged-in user) |
| POST form without antiforgery token | Request rejected (400) |
| Password storage | Only salted Identity hash in `AspNetUsers.PasswordHash` |
| Secrets | No connection strings/passwords in git; env vars / user-secrets only |
| SQL injection via search box | EF Core parameterizes queries; input treated as text |
| Card data | Never requested or stored; COD only |

## 5. Database testing

| Case | Expected |
|---|---|
| `dotnet ef migrations add` / app startup | `InitialCreate` migration creates all tables, FKs, unique + check constraints |
| Insert order with duplicate order number | Unique index rejects it |
| Delete category that has products | Blocked in UI; FK is Restrict |
| Delete address used by an order | Order survives with shipping snapshot (FK SetNull) |
| Connectivity | App retries migration while SQL Server container starts (compose healthcheck + retry) |

## 6. Deployment testing (to complete with your accounts)

| Case | How |
|---|---|
| Docker | `docker compose up --build` → open http://localhost:8080, login as admin, place a test order. Screenshot `docker ps` + the running site for submission. |
| GitHub Actions | Push to GitHub → Actions tab shows build/test/Docker jobs green. Screenshot for submission. |
| Azure | Set `ENABLE_AZURE_DEPLOY=true` + publish-profile secret (README) → push → open the Azure URL, verify storefront, admin login, checkout, and database persistence. Screenshot for submission. |

> Note: Docker/Azure steps require your own Docker Desktop, GitHub and Azure
> accounts, so they are documented here and in the README rather than executed
> in the development environment where this project was built.
