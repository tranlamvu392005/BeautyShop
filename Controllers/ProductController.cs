using BeautyShop.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace BeautyShop.Controllers
{
    public class ProductController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProductController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index(
            decimal? minPrice,
            decimal? maxPrice,
            string? keyword,
            int? categoryId,
            int? brandId)
        {
            var products = _context.Products
                .Include(x => x.Brand)
                .Include(x => x.Category)
                .Include(x => x.ProductVariants!)
                    .ThenInclude(v => v.Inventories)
                .Where(x => x.IsActive)
                .AsQueryable();

            if (!string.IsNullOrEmpty(keyword))
            {
                products = products.Where(x => x.Name.Contains(keyword));
            }

            if (categoryId.HasValue)
            {
                products = products.Where(x => x.CategoryId == categoryId);
            }

            if (brandId.HasValue)
            {
                products = products.Where(x => x.BrandId == brandId);
            }

            if (minPrice.HasValue)
            {
                products = products.Where(x => x.ProductVariants!.Any(v => v.RetailPrice >= minPrice));
            }

            if (maxPrice.HasValue)
            {
                products = products.Where(x => x.ProductVariants!.Any(v => v.RetailPrice <= maxPrice));
            }

            var userId = HttpContext?.Session?.GetInt32("UserId");

            if (userId != null && string.IsNullOrEmpty(keyword) && !categoryId.HasValue && !brandId.HasValue)
            {
                var behaviors = _context.UserBehaviors
                    .Include(x => x.Product)
                    .Where(x => x.UserId == userId.Value)
                    .ToList();

                if (behaviors.Any())
                {
                    var topCategory = behaviors
                        .Where(x => x.Product != null)
                        .GroupBy(x => x.Product.CategoryId)
                        .Select(g => new {
                            CategoryId = g.Key,
                            Score = g.Sum(x => x.ActionType == "View" ? 1 : 3)
                        })
                        .OrderByDescending(x => x.Score)
                        .FirstOrDefault();

                    var topBrand = behaviors
                        .Where(x => x.Product != null)
                        .GroupBy(x => x.Product.BrandId)
                        .Select(g => new {
                            BrandId = g.Key,
                            Score = g.Sum(x => x.ActionType == "View" ? 1 : 3)
                        })
                        .OrderByDescending(x => x.Score)
                        .FirstOrDefault();

                    int? topCatId = topCategory?.CategoryId;
                    int? topBrnId = topBrand?.BrandId;

                    products = products
                        .OrderByDescending(p => p.CategoryId == topCatId)
                        .ThenByDescending(p => p.BrandId == topBrnId)
                        .ThenByDescending(p => p.Id);
                }
            }

            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.Brands = _context.Brands.ToList();
            ViewBag.Keyword = keyword;

            return View(products.ToList());
        }

        public IActionResult Detail(int id)
        {
            var product = _context.Products
                .Include(x => x.Brand)
                .Include(x => x.Category)
                .Include(x => x.ProductVariants!)
                    .ThenInclude(v => v.Inventories)
                .FirstOrDefault(x => x.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            // Lay thong tin ton kho chinh xac cho Variant mac dinh
            var variant = product.ProductVariants?.FirstOrDefault();
            if (variant != null)
            {
                var inv = _context.Inventories.FirstOrDefault(i => i.VariantId == variant.Id);
                // Neu chua duoc admin cap nhat hoac bang 0 -> Het hang
                if (inv == null || inv.StockQuantity <= 0)
                {
                    ViewBag.IsAvailable = false;
                    ViewBag.StockQuantity = inv?.StockQuantity ?? 0;
                }
                else
                {
                    ViewBag.IsAvailable = true;
                    ViewBag.StockQuantity = inv.StockQuantity;
                }
            }
            else
            {
                ViewBag.IsAvailable = false;
                ViewBag.StockQuantity = 0;
            }

            var userId = HttpContext?.Session?.GetInt32("UserId");
            if (userId.HasValue)
            {
                _context.UserBehaviors.Add(new BeautyShop.Models.UserBehavior
                {
                    UserId = userId.Value,
                    ProductId = id,
                    ActionType = "View",
                    CreatedAt = DateTime.Now
                });

                _context.ProductViews.Add(new BeautyShop.Models.ProductView
                {
                    UserId = userId.Value,
                    ProductId = id,
                    ViewedAt = DateTime.Now
                });

                _context.SaveChanges();
            }

            ViewBag.Reviews = _context.Reviews
                .Include(x => x.User)
                .Where(x => x.ProductId == id && x.IsApproved && !x.IsHidden)
                .OrderByDescending(x => x.CreatedAt)
                .ToList();

            return View(product);
        }
    }
}