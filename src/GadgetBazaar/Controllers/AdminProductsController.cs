using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using GadgetBazaar.Data;
using GadgetBazaar.Models;

namespace GadgetBazaar.Controllers
{
    // Module 3: admin product management (price, stock, image upload).
    // SCAFFOLDED with: dotnet aspnet-codegenerator controller -name AdminProductsController
    //   -async -m Product -dc ApplicationDbContext -udl -scripts -outDir Controllers
    // Customized afterwards (scaffolding only generates plain CRUD):
    //   * [Authorize(Roles = "Admin")] so only admins can manage products
    //   * validated image upload (jpg/png/webp/svg, max 2 MB, GUID file names)
    //     instead of the scaffolded plain ImageUrl text box
    //   * unique SKU, old-price > price and valid-category validation
    //   * search box on the list, newest products first
    //   * delete soft-deactivates products that appear in past orders
    //     (order history must stay intact); others are hard-deleted
    //   * CreatedAt / ImageUrl are not bindable from the form
    [Authorize(Roles = DbSeeder.AdminRole)]
    public class AdminProductsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".svg" };
        private const long MaxImageBytes = 2 * 1024 * 1024;

        public AdminProductsController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: AdminProducts
        public async Task<IActionResult> Index(string? search)
        {
            var applicationDbContext = _context.Products.Include(p => p.Category).AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                applicationDbContext = applicationDbContext
                    .Where(p => p.Name.Contains(search) || p.Sku.Contains(search));
            }
            ViewBag.Search = search;
            return View(await applicationDbContext
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync());
        }

        // GET: AdminProducts/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // GET: AdminProducts/Create
        public async Task<IActionResult> Create()
        {
            ViewData["CategoryId"] = new SelectList(
                await _context.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name");
            return View();
        }

        // POST: AdminProducts/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Id,Name,Sku,Description,Price,CompareAtPrice,StockQuantity,IsActive,CategoryId")] Product product,
            IFormFile? image)
        {
            await ValidateProductAsync(product, image, excludeId: null);
            if (ModelState.IsValid)
            {
                product.Name = product.Name.Trim();
                product.Sku = product.Sku.Trim();
                product.Description = product.Description.Trim();
                product.ImageUrl = await SaveImageAsync(image);
                _context.Add(product);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Product '{product.Name}' created.";
                return RedirectToAction(nameof(Index));
            }
            ViewData["CategoryId"] = new SelectList(
                await _context.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", product.CategoryId);
            return View(product);
        }

        // GET: AdminProducts/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            ViewData["CategoryId"] = new SelectList(
                await _context.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", product.CategoryId);
            return View(product);
        }

        // POST: AdminProducts/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id,
            [Bind("Id,Name,Sku,Description,Price,CompareAtPrice,StockQuantity,IsActive,CategoryId")] Product product,
            IFormFile? image)
        {
            if (id != product.Id)
            {
                return NotFound();
            }

            await ValidateProductAsync(product, image, excludeId: id);
            if (ModelState.IsValid)
            {
                try
                {
                    // Load the tracked entity so ImageUrl/CreatedAt survive
                    // (the scaffolded version updated the bound model directly).
                    var existing = await _context.Products.FindAsync(id);
                    if (existing == null)
                    {
                        return NotFound();
                    }
                    existing.Name = product.Name.Trim();
                    existing.Sku = product.Sku.Trim();
                    existing.Description = product.Description.Trim();
                    existing.Price = product.Price;
                    existing.CompareAtPrice = product.CompareAtPrice;
                    existing.StockQuantity = product.StockQuantity;
                    existing.CategoryId = product.CategoryId;
                    existing.IsActive = product.IsActive;
                    var newImage = await SaveImageAsync(image);
                    if (newImage != null)
                    {
                        existing.ImageUrl = newImage;
                    }
                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"Product '{existing.Name}' updated.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductExists(product.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            var current = await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
            product.ImageUrl = current?.ImageUrl;
            ViewData["CategoryId"] = new SelectList(
                await _context.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", product.CategoryId);
            return View(product);
        }

        // GET: AdminProducts/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // POST: AdminProducts/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            // Custom rule: products in past orders are deactivated, not
            // deleted, so order history stays intact.
            var inOrders = await _context.OrderItems.AnyAsync(i => i.ProductId == id);
            if (inOrders)
            {
                product.IsActive = false;
                await _context.SaveChangesAsync();
                TempData["Success"] = $"'{product.Name}' appears in past orders, so it was deactivated instead of deleted.";
            }
            else
            {
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Product '{product.Name}' deleted.";
            }
            return RedirectToAction(nameof(Index));
        }

        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.Id == id);
        }

        // ---- Custom validation + image upload (not generated by scaffolding) ----

        private async Task ValidateProductAsync(Product product, IFormFile? image, int? excludeId)
        {
            if (product.CompareAtPrice.HasValue && product.CompareAtPrice.Value <= product.Price)
                ModelState.AddModelError(nameof(product.CompareAtPrice), "Old price must be higher than the selling price.");
            var skuTaken = await _context.Products.AnyAsync(p => p.Sku == product.Sku && p.Id != excludeId);
            if (skuTaken)
                ModelState.AddModelError(nameof(product.Sku), "This SKU is already used by another product.");
            if (!await _context.Categories.AnyAsync(c => c.Id == product.CategoryId))
                ModelState.AddModelError(nameof(product.CategoryId), "Please choose a valid category.");
            if (image != null && image.Length > 0)
            {
                var ext = Path.GetExtension(image.FileName).ToLowerInvariant();
                if (!AllowedExtensions.Contains(ext))
                    ModelState.AddModelError("image", "Image must be jpg, png, webp or svg.");
                if (image.Length > MaxImageBytes)
                    ModelState.AddModelError("image", "Image must be 2 MB or smaller.");
            }
        }

        private async Task<string?> SaveImageAsync(IFormFile? image)
        {
            if (image == null || image.Length == 0) return null;
            var ext = Path.GetExtension(image.FileName).ToLowerInvariant();
            var fileName = $"{Guid.NewGuid():N}{ext}";
            var folder = Path.Combine(_env.WebRootPath, "uploads", "products");
            Directory.CreateDirectory(folder);
            await using var stream = System.IO.File.Create(Path.Combine(folder, fileName));
            await image.CopyToAsync(stream);
            return $"/uploads/products/{fileName}";
        }
    }
}
