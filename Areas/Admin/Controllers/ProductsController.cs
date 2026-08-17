using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using BeautyShop.Data;
using BeautyShop.Models;

namespace BeautyShop.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProductsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Products
        public async Task<IActionResult> Index(string keyword, int? categoryId, int? brandId)
        {
            var query = _context.Products
                .Include(x => x.Brand)
                .Include(x => x.Category)
                .AsQueryable();

            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(x =>
                    x.Name.Contains(keyword) ||
                    x.ProductVariants.Any(v => v.SKU.Contains(keyword)));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(x => x.CategoryId == categoryId.Value);
            }

            if (brandId.HasValue)
            {
                query = query.Where(x => x.BrandId == brandId.Value);
            }

            ViewBag.CurrentSearch = keyword;
            ViewBag.Categories = new SelectList(_context.Categories, "Id", "Name", categoryId);
            ViewBag.Brands = new SelectList(_context.Brands, "Id", "Name", brandId);

            return View(await query.ToListAsync());
        }

        // GET: Admin/Products/Details/5
        public IActionResult Detail(int id)
        {
            var product = _context.Products
                .Include(x => x.Brand)
                .Include(x => x.Category)
                .Include(x => x.ProductVariants)
                .FirstOrDefault(x => x.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // GET: Admin/Products/Create
        public IActionResult Create()
        {
            ViewData["BrandId"] = new SelectList(_context.Brands, "Id", "Name");
            ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name");
            return View();
        }

        // POST: Admin/Products/Create
        // ĐÃ CẬP NHẬT: Nhận thêm OriginalPrice từ Form của Create.cshtml để lưu xuống DB mẫu
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Id,Name,Description,Ingredients,HowToUse,IsActive,CategoryId,BrandId,ThumbnailUrl")] Product product,
            decimal OriginalPrice,
            decimal RetailPrice)
        {
            if (ModelState.IsValid)
            {
                _context.Add(product);
                await _context.SaveChangesAsync();

                // Tạo biến thể mặc định tương thích cấu trúc DB có OriginalPrice mới cập nhật
                var defaultVariant = new ProductVariant
                {
                    ProductId = product.Id,
                    SKU = "SKU-" + product.Id + "-DEF",
                    Volume = "Mặc định",
                    OriginalPrice = OriginalPrice, // ĐÃ ĐỒNG BỘ: Lưu giá gốc ban đầu
                    RetailPrice = RetailPrice,     // Lưu giá bán sau giảm
                    ImageUrl = product.ThumbnailUrl
                };

                _context.ProductVariants.Add(defaultVariant);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            ViewData["BrandId"] = new SelectList(_context.Brands, "Id", "Name", product.BrandId);
            ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        // GET: Admin/Products/Edit/5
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

            ViewData["BrandId"] = new SelectList(_context.Brands, "Id", "Name", product.BrandId);
            ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        // POST: Admin/Products/Edit/5
        // ĐÃ CẬP NHẬT: Khớp thuộc tính Bind chứa Ingredients và HowToUse
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,Ingredients,HowToUse,IsActive,CategoryId,BrandId,ThumbnailUrl")] Product product)
        {
            if (id != product.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(product);
                    await _context.SaveChangesAsync();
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

            ViewData["BrandId"] = new SelectList(_context.Brands, "Id", "Name", product.BrandId);
            ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        // GET: Admin/Products/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // POST: Admin/Products/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Xóa sản phẩm thành công";
            }
            catch
            {
                TempData["Error"] = "Không thể xóa sản phẩm vì đang có dữ liệu đơn hàng hoặc biến thể liên quan.";
            }

            return RedirectToAction(nameof(Index));
        }

        // =========================================================================
        // QUẢN LÝ BIẾN THỂ SẢN PHẨM KHỚP 100% MODEL THỰC TẾ
        // =========================================================================

        // GET: Admin/Products/Variants?productId=5
        public async Task<IActionResult> Variants(int productId)
        {
            var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == productId);
            if (product == null)
            {
                return NotFound();
            }

            var variants = await _context.ProductVariants
                .Where(v => v.ProductId == productId)
                .ToListAsync();

            ViewBag.Variants = variants;
            return View(product);
        }

        // POST: Admin/Products/AddVariant
        // ĐÃ CẬP NHẬT: Nhận thêm OriginalPrice khi quản trị viên thêm dung tích/biến thể mới độc lập
        [HttpPost]
        public async Task<IActionResult> AddVariant(int ProductId, string SKU, string Volume, string ColorName, decimal OriginalPrice, decimal RetailPrice)
        {
            var variant = new ProductVariant
            {
                ProductId = ProductId,
                SKU = SKU,
                Volume = Volume,
                ColorName = ColorName,
                OriginalPrice = OriginalPrice > 0 ? OriginalPrice : RetailPrice, // Nếu không nhập giá gốc thì mặc định bằng giá bán lẻ
                RetailPrice = RetailPrice
            };

            _context.ProductVariants.Add(variant);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Variants), new { productId = ProductId });
        }

        // GET: Admin/Products/DeleteVariant/5?productId=2
        public async Task<IActionResult> DeleteVariant(int id, int productId)
        {
            var variant = await _context.ProductVariants.FindAsync(id);
            if (variant != null)
            {
                _context.ProductVariants.Remove(variant);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Variants), new { productId = productId });
        }

        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.Id == id);
        }
    }
}