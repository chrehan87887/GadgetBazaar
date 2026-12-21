# GadgetBazaar — Project Guide + Viva Preparation

Ye guide is liye hai taake tum apna project **khud samajh kar explain** kar sako.
Har module ka maqsad, important files, aur viva mein poochay janay walay sawal
jawab ke saath diye gaye hain. Pehle ye parh lo, phir code khud chala kar dekho.

---

## 1. Project aik nazar mein

**GadgetBazaar** Pakistan ke liye mobile accessories ki online store hai:
chargers, earbuds, cases, power banks, smart gadgets. Prices **PKR** mein hain
aur payment **Cash on Delivery (COD)** hai — card details kabhi nahi mangi jatin.

**Stack:** ASP.NET Core MVC 10 + C# + EF Core Code-First + SQL Server +
Bootstrap 5 + Docker + GitHub Actions CI/CD + Azure (deployment ready).

**Demo logins:** Admin `admin@gadgetbazaar.pk / Admin@123`,
Customer `customer@gadgetbazaar.pk / Customer@123` (production mein change karna lazmi hai).

**Delivery rule:** Subtotal **Rs 5,000 ya zyada** ho to delivery **free**,
warna **Rs 250**. Ye rule aik hi jagah hai: `Services/PricingRules.cs`.

---

## 2. Architecture (MVC + Services)

```
Browser → Controller → Service (business rules) → DbContext (EF Core) → SQL Server
              ↓
           ViewModel → Razor View (Bootstrap) → HTML
```

- **Models** (`Models/`): database entities — `ApplicationUser`, `Product`,
  `Category`, `Cart`, `CartItem`, `Order`, `OrderItem`, `Payment`, `Review`,
  `Address`, `CustomerProfile`.
- **Views** (`Views/`): Razor pages. Storefront alag, admin panel alag
  (`Views/Admin*`). Shared layout `Views/Shared/_Layout.cshtml` mein navbar,
  search bar, cart badge aur footer hai.
- **Controllers** (`Controllers/`): har feature ka controller, masalan
  `CartController`, `CheckoutController`, `AdminOrdersController`.
- **Services** (`Services/`): asal business logic controllers se bahir rakhi hai
  taake test ho sakay — `CartService`, `OrderService`, `ReviewService`,
  `PricingRules`. Ye **Dependency Injection** se `Program.cs` mein register hain
  (`AddScoped<...>()`), controller constructor mein mangta hai.
- **ViewModels** (`ViewModels/`): form ka data + validation rules
  (DataAnnotations). Entity ko direct form se bind nahi karte — ye security
  (over-posting) aur saaf validation ke liye hai.
- **Data** (`Data/`): `ApplicationDbContext` (Fluent API configuration),
  `DbSeeder` (roles, demo accounts, 5 categories, 12 products),
  `DesignTimeDbContextFactory` (migrations ke liye).

**Program.cs** mein sab wiring hai: DbContext (SQL Server), Identity
(password policy, roles), cookie paths (Login/Logout/AccessDenied), services,
routing, aur startup par **migrations apply + seed**.

> Note: `DatabaseProvider=Sqlite` sirf local dev/test ke liye hai jahan SQL
> Server na ho. Docker/production hamesha **SQL Server** use karta hai.

---

## 3. Database design samjho

ER diagram: `docs/ER_DIAGRAM.md`. Key points viva ke liye:

- **Code-First:** pehle C# classes (entities) likhin, EF Core ne un se SQL
  Server tables banaye. Schema change = naya **migration**
  (`dotnet ef migrations add ...`), migration files git mein submit hoti hain.
- **Relationships:** Category 1→many Product; User 1→many Order/Address/Review;
  User 1→1 Cart aur CustomerProfile; Order 1→many OrderItem; Order 1→1 Payment.
- **Unique indexes:** `Category.Name`, `Product.Sku`, `Order.OrderNumber`,
  `Review(UserId, ProductId)` (aik customer aik product par sirf aik review),
  `Cart.UserId` (aik user ki aik cart).
- **Check constraints:** price/stock negative nahi ho sakta, rating 1–5,
  quantity > 0. Ye database level par bhi guard hai, sirf UI par nahi.
- **Money:** `decimal(18,2)` — paisay ke liye `double/float` kabhi nahi
  (rounding errors).
- **Snapshots:** Order mein shipping name/address aur OrderItem mein product
  name/unit price **copy** karte hain. Kal ko product ki price badal jaye ya
  address delete ho jaye, purani order history nahi badalti. Ye duplicate data
  nahi, historical record hai.
- **Delete behaviour:** Category delete restrict hai (pehle products hatao);
  product jo orders mein aa chuka ho wo delete nahi hota, **deactivate**
  (`IsActive=false`) ho jata hai taake history mehfooz rahe.

---

## 4. Har module — kya hai, kahan hai, kaise kaam karta hai

### Module 1 — Authentication (scaffolded Identity pages, `Areas/Identity/Pages/Account/`)
Register/login/logout ASP.NET Core **Identity** se hai. Password plain text
mein kabhi save nahi hota — Identity **salted hash** (`PasswordHash` column)
rakhta hai. Register par user ko **Customer** role milta hai; **Admin** role
seed se banta hai. Admin pages par `[Authorize(Roles = "Admin")]` hai —
customer wahan jaye to Access Denied. 5 ghalat login attempts par account
10 minute lock ho jata hai.

### Module 2 — Profile (`ProfileController`)
Customer apni info (name, phone, city, date of birth) update kar sakta hai,
password change kar sakta hai (current password verify hota hai), aur
multiple **delivery addresses** add/edit/delete kar sakta hai, aik ko
**default** mark kar sakta hai.

### Module 3 — Product management (`AdminProductsController`)
Admin product create/edit/delete karta hai: name, SKU (unique), description,
price, purani price (discount dikhane ke liye), stock, category, active/inactive.
**Image upload** validate hota hai: sirf jpg/png/webp/svg, max 2 MB, file
`wwwroot/uploads/products/` mein GUID naam se save hoti hai (original naam
use nahi karte — security + clash se bachao).

### Module 4 — Categories (`CategoriesController`, scaffolded)
Category CRUD. Jo category mein products hon wo delete nahi hoti — pehle
products move/delete karne ka message aata hai. Storefront par category se
products filter hotay hain.

### Module 5 — Browsing & search (`ProductsController`)
Saaray active products grid mein, **search by name**, **category filter**,
**sort by price** (low→high, high→low), availability text
(In stock / Only X left / Out of stock) aur **average rating + review count**
har card par. Details page par bari image, description, quantity selector,
reviews aur related products.

### Module 6 — Cart (`CartController` + `CartService`)
Cart **database mein per user** save hai (session/cookie nahi) — login dobara
karo to cart waisa hi milta hai. Add/remove/quantity update, subtotal aur
total calculate hota hai. Quantity stock se zyada ho to reject. Checkout se
pehle stock **dobara validate** hota hai (ho sakta hai darmiyan mein stock
khatam ho gaya ho).

### Module 7 — Orders (`OrdersController`, `AdminOrdersController`)
Order place honay par **unique order number** banta hai:
`GB-20261214-8F3K2A` (date + random suffix, database unique index bhi hai).
Customer apni **order history**, details aur **status tracking** timeline
dekhta hai. Admin status change karta hai:
Pending → Confirmed → Processing → Shipped → Delivered, ya Cancelled.

### Module 8 — Checkout & payment (`CheckoutController` + `OrderService`)
Checkout par saved address select karo ya **naya address** wahi add kar do.
Order summary mein subtotal, delivery fee (Rs 5,000+ par free) aur **final
payable amount** dikhta hai. Payment **Cash on Delivery** hai; `Payment`
entity mein method, amount aur **payment status** (Pending → Delivered par
Paid) record hota hai. Card data bilkul nahi liya jata.

### Module 9 — Admin dashboard (`AdminController` + `Admin*Controller`)
Dashboard par total customers, products, orders, **total sales** (cancelled
orders exclude), pending orders aur low-stock alerts. Admin products,
categories, orders, customers (lock/unlock) aur reviews manage karta hai.

### Module 10 — Inventory (`OrderService`)
Order place hotay hi stock **transaction** mein kam hota hai: ya to order +
stock + payment + cart-clear sab save hota hai, ya kuch bhi nahi. Stock se
zyada order mumkin nahi. Order **cancel** ho to stock wapis milta hai, lekin
`StockRestored` flag ki wajah se **sirf aik baar** — dobara cancel karne se
stock double nahi hota.

### Module 11 — Reviews (`ReviewsController` + `ReviewService`)
Sirf wohi customer review de sakta hai jis ka us product ka order
**Delivered** ho chuka ho (verified purchase). Aik product par aik hi review,
baad mein **edit** kar sakta hai. Reviews details page par dikhtay hain.
Admin inappropriate review **hide** ya delete kar sakta hai (moderation).

### Module 12 — Reports (`AdminReportsController`)
Customer side: order history + details. Admin side: **sales report date
range** ke saath, **product-wise sales** (units + revenue), **order status
report**, aur **CSV export**. Cancelled orders sales figures mein shamil nahi.

---

## 5. Docker, CI/CD, Azure — simple alfaaz mein

- **Dockerfile:** multi-stage hai. Pehli stage .NET 10 SDK se build/publish,
  dusri stage sirf choti ASP.NET runtime image, non-root user. Is se image
  choti aur secure hoti hai.
- **docker-compose.yml:** do services — `web` (hamari app, port 8080) aur
  `db` (SQL Server 2022, port 1433). Password `.env` file se aata hai
  (git-ignored). Healthcheck ki wajah se web tab start hota hai jab database
  ready ho; app startup par migrations + seed khud kar leti hai.
- **GitHub Actions (`.github/workflows/ci-cd.yml`):** har push par checkout →
  .NET 10 SDK install → restore → build → **tests** → Docker image build.
  GHCR push aur Azure deploy **opt-in** hain (repository variables), taake
  Azure setup se pehle bhi CI green rahe.
- **Azure:** App Service (Linux, .NET 10) + Azure SQL. Connection string App
  Service Configuration mein rakhtay hain, code mein nahi. Steps README mein hain.

---

## 5b. Scaffolding — kya hai, kahan use hui, viva mein kya kehna hai

**Scaffolding** ka matlab hai: Visual Studio / `dotnet-aspnet-codegenerator`
tool model class aur DbContext dekh kar controller + CRUD views (ya Identity
pages) **auto-generate** kar deta hai. Ye sirf starting point hota hai —
asal business rules phir bhi khud likhne parte hain.

Is project mein teen jagah scaffolding use hui (commands README ke
"Scaffolding" section mein exact likhi hain):

1. **Categories** — `dotnet aspnet-codegenerator controller -name
   CategoriesController -async -m Category -dc ApplicationDbContext -udl
   -scripts -outDir Controllers` se controller + 5 views bane.
2. **Admin Products** — wohi command `-name AdminProductsController -m
   Product` ke saath.
3. **Identity** — `dotnet aspnet-codegenerator identity -dc
   ApplicationDbContext --files "Account.Login;Account.Register;
   Account.Logout;Account.AccessDenied"` se `Areas/Identity` mein Razor
   Pages bane.

**Generator ne kya diya:** Index/Details/Create/Edit/Delete actions,
`[Bind(...)]` overposting protection, antiforgery tokens, category dropdown
(`SelectList`), validation scripts partial, Identity ke Login/Register
forms `InputModel` ke saath.

**Phir hum ne kya customize kiya (ye viva ka asal jawab hai):**
- Dono controllers par `[Authorize(Roles = "Admin")]` — scaffolded code
  sab ke liye khula tha.
- Category delete **block** agar us mein products hon; category naam unique.
- Product **image upload** validation (type + 2 MB + GUID naam) — scaffold
  sirf ImageUrl ka text box deta hai.
- Product jo past orders mein ho wo delete nahi, **deactivate** hota hai.
- Register par **Customer role + CustomerProfile** banta hai — scaffolded
  Register ye nahi karta tha. Full name/phone fields bhi add kiye.
- Login mein `lockoutOnFailure: true` (scaffold default false hai) aur
  admin ko dashboard par redirect.
- Saari generated views ko site theme + admin sidebar layout mein style kiya.
- Purane hand-written `AdminCategoriesController` aur `AccountController`
  hata diye taake aik hi flow rahe. Naye routes: `/Categories`,
  `/AdminProducts`, `/Identity/Account/Login`.

**Viva Q: Scaffolding aur custom code mein farq?**
Scaffolding repetitive CRUD ka boilerplate bana deta hai, time bachta hai.
Lekin authorization, business rules (stock, delete guards, role assignment),
image upload aur UI design developer ko khud karna parta hai. Isi liye
generated code ko samajh kar modify karna zaroori hai — hum ne har generated
file ko project ki requirements ke mutabiq change kiya hai.

**Viva Q: `[Bind("Id,Name,...")]` kyun hai?**
Overposting se bachao: user form mein extra fields bhej kar `CreatedAt` ya
`ImageUrl` jaisi properties set nahi kar sakta, sirf listed properties bind
hoti hain.

## 6. Viva sawal jawab (practice kar lo)

**Q: MVC kya hai, is project mein kaise use hua?**
Model = entities/data, View = Razor pages, Controller = request handle karke
model aur view ko jorta hai. Masalan `ProductsController.Index` database se
products la kar `ProductListViewModel` bana kar view ko deta hai.

**Q: Code-First aur migrations kya hain?**
Pehle C# entity classes likhtay hain, EF Core un se database schema banata
hai. Har schema change aik migration file mein record hota hai, jo version
control mein jata hai aur dusri machine/Azure par `database update` se apply
hota hai.

**Q: Password secure kaise hai?**
ASP.NET Core Identity password ka salted hash store karta hai. Login par
entered password ka hash compare hota hai; original password kahin save nahi.

**Q: Role-based authorization kaise kaam karti hai?**
Do roles hain: Admin aur Customer. Admin controllers par
`[Authorize(Roles = "Admin")]` attribute hai. Customer admin URL kholay to
Access Denied; login na ho to login page par redirect.

**Q: Cart database mein kyun, session mein kyun nahi?**
Database cart user ke account se jurra hai — dusray device par login karo to
bhi cart milta hai, aur stock validation server par reliable hoti hai.

**Q: Order place honay par stock kaise handle hota hai?**
`OrderService.PlaceOrderAsync` aik database transaction mein: stock dobara
check, order + items + payment create, stock decrement, cart clear. Koi step
fail ho to sab rollback. Isi liye over-ordering nahi hoti.

**Q: Cancel par stock double restore kyun nahi hota?**
Order par `StockRestored` boolean flag hai. Pehli cancel par stock wapis aur
flag true; dusri baar flag dekh kar skip kar deta hai.

**Q: Review sirf kharidne wala kyun de sakta hai?**
`ReviewService.CanReviewAsync` check karta hai ke user ke delivered order
mein ye product tha ya nahi. Fake reviews rokne ke liye, aur unique index
`(UserId, ProductId)` duplicate review rokta hai.

**Q: Delivery fee ka rule kahan hai?**
`PricingRules` static class mein — cart, checkout, order aur tests sab wohi
use karte hain. Rule badalna ho to aik jagah change kaafi hai.

**Q: SQL injection se kaise bachtay ho?**
EF Core LINQ queries ko parameterized SQL mein badalta hai; user input kabhi
SQL string mein concatenate nahi hota.

**Q: Connection string / secrets kahan rakhtay ho?**
Local par user-secrets, Docker mein `.env`/environment variables, Azure mein
App Service Configuration. Git mein koi secret commit nahi hota (`.gitignore`
mein `.env` hai).

**Q: Docker kyun use kiya?**
App + SQL Server har machine par aik jaisay chaltay hain — "meray PC par
chalta tha" wala masla khatam. Compose se aik command: `docker compose up`.

**Q: CI/CD pipeline kya karti hai?**
Har push par GitHub Actions code checkout karke .NET 10 se build aur tests
run karta hai, Docker image banata hai, aur jab Azure variables set hon to
App Service par deploy bhi kar deta hai.

**Q: Agar instructor kahay "discount code add karo" to kya karoge?**
`Coupon` entity + migration, checkout par code validate karke subtotal se
discount, order mein discount snapshot, tests add. (Architecture isi liye
services mein rakhi hai taake change asaan ho.)

**Q: Tests kya cover karte hain?**
Pricing/delivery rule, cart stock validation, order placement + stock
decrement, cancel restore-once, delivered ⇒ payment paid, review eligibility,
order number uniqueness. `dotnet test` se chaltay hain, CI mein bhi.

---

## 7. Demo flow (presentation ke liye)

1. Storefront dikhao: search "earbuds", category filter, price sort.
2. Customer login (`customer@gadgetbazaar.pk`) → product cart mein add →
   quantity barhao → checkout → naya address ya saved address → COD order.
3. My Orders mein tracking dikhao; order number note karo.
4. Logout → Admin login → dashboard totals → wahi order Confirmed → Shipped
   → Delivered karo (payment Paid ho jayegi).
5. Customer se dobara login → delivered product par review do.
6. Admin reports: date range sales, product-wise, CSV export.
7. Code dikhao: `OrderService` (transaction), `ApplicationDbContext`
   (Fluent API), migration file, Dockerfile, `ci-cd.yml`.

## 8. Tumharay remaining kaam (apnay accounts se)

1. GitHub repository bana kar push karo (commits pehle se meaningful hain).
2. Docker Desktop par `docker compose up --build` chala kar screenshot lo.
3. GitHub Actions green run ka screenshot lo.
4. Azure App Service + Azure SQL bana kar README steps se deploy karo,
   live URL verify karke screenshot lo.
5. Demo passwords production mein lazmi change karo.
