using BeautyShop.Data;
using BeautyShop.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BeautyShop.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class InventoryController : Controller
    {
        private readonly ApplicationDbContext _context;

        public InventoryController(ApplicationDbContext context)
        {
            _context = context;
        }

        private bool IsStaff()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "Admin" || role == "Employee";
        }

        // Danh sach ton kho tat ca bien the san pham
        public IActionResult Index(string keyword, string stockStatus)
        {
            if (!IsStaff()) return RedirectToAction("Index", "Home", new { area = "" });

            var inventories = _context.Inventories
                .Include(i => i.Variant)
                    .ThenInclude(v => v.Product)
                .Include(i => i.Store)
                .AsQueryable();

            // Lọc theo tên sản phẩm hoặc SKU
            if (!string.IsNullOrEmpty(keyword))
            {
                inventories = inventories.Where(i =>
                    i.Variant.Product.Name.Contains(keyword) ||
                    i.Variant.SKU.Contains(keyword));
            }

            // Lọc theo trạng thái tồn kho
            if (!string.IsNullOrEmpty(stockStatus))
            {
                if (stockStatus == "out")
                    inventories = inventories.Where(i => i.StockQuantity == 0);
                else if (stockStatus == "low")
                    inventories = inventories.Where(i => i.StockQuantity > 0 && i.StockQuantity <= 5);
                else if (stockStatus == "ok")
                    inventories = inventories.Where(i => i.StockQuantity > 5);
            }

            var inventoryList = inventories
                .OrderBy(i => i.Variant.Product.Name)
                .ToList();

            // Lay them cac bien the chua co ban ghi Inventory (chỉ khi không lọc)
            var existingVariantIds = inventoryList.Select(i => i.VariantId).ToHashSet();
            List<BeautyShop.Models.ProductVariant> missingVariants = new();

            if (string.IsNullOrEmpty(keyword) && string.IsNullOrEmpty(stockStatus))
            {
                missingVariants = _context.ProductVariants
                    .Include(v => v.Product)
                    .Where(v => !existingVariantIds.Contains(v.Id))
                    .ToList();
            }

            ViewBag.MissingVariants = missingVariants;
            ViewBag.Keyword = keyword;
            ViewBag.CurrentStockStatus = stockStatus;
            ViewBag.TotalCount = inventoryList.Count;
            ViewBag.OutOfStock = _context.Inventories.Count(i => i.StockQuantity == 0);
            ViewBag.LowStock = _context.Inventories.Count(i => i.StockQuantity > 0 && i.StockQuantity <= 5);

            return View(inventoryList);
        }

        // Nhap/xuat kho thu cong hoac cap nhat so luong
        [HttpPost]
        public IActionResult Adjust(int variantId, int quantity, string note, string changeType = "Import")
        {
            if (!IsStaff()) return RedirectToAction("Index", "Home", new { area = "" });
            if (quantity == 0)
            {
                TempData["ErrorMessage"] = "So luong phai khac 0.";
                return RedirectToAction("Index");
            }

            // Dam bao co Store mac dinh
            var store = _context.Stores.FirstOrDefault();
            if (store == null)
            {
                store = new Store { Name = "Kho chinh", Address = "BeautyShop HQ", IsActive = true };
                _context.Stores.Add(store);
                _context.SaveChanges();
            }

            var inventory = _context.Inventories
                .FirstOrDefault(i => i.VariantId == variantId && i.StoreId == store.Id);

            if (inventory == null)
            {
                // Tao moi neu chua co
                inventory = new Inventory
                {
                    StoreId       = store.Id,
                    VariantId     = variantId,
                    StockQuantity = 0,
                    ReservedQuantity = 0
                };
                _context.Inventories.Add(inventory);
                _context.SaveChanges();
            }

            // Ap dung thay doi so luong
            int before = inventory.StockQuantity;
            inventory.StockQuantity = Math.Max(0, inventory.StockQuantity + quantity);
            int actualChange = inventory.StockQuantity - before;

            _context.InventoryLogs.Add(new InventoryLog
            {
                InventoryId     = inventory.Id,
                ChangeType      = changeType,
                QuantityChanged = actualChange,
                Note            = string.IsNullOrEmpty(note) ? $"{changeType} thu cong" : note,
                CreatedAt       = DateTime.Now
            });

            _context.SaveChanges();

            TempData["SuccessMessage"] = $"Cap nhat ton kho thanh cong. So luong hien tai: {inventory.StockQuantity}";
            return RedirectToAction("Index");
        }

        // Dat lai so luong chinh xac (set = value)
        [HttpPost]
        public IActionResult SetQuantity(int variantId, int quantity, string note)
        {
            // Chỉ Admin mới được đặt lại số lượng
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Index");

            var store = _context.Stores.FirstOrDefault();
            if (store == null)
            {
                store = new Store { Name = "Kho chinh", Address = "BeautyShop HQ", IsActive = true };
                _context.Stores.Add(store);
                _context.SaveChanges();
            }

            var inventory = _context.Inventories
                .FirstOrDefault(i => i.VariantId == variantId && i.StoreId == store.Id);

            int before = inventory?.StockQuantity ?? 0;

            if (inventory == null)
            {
                inventory = new Inventory
                {
                    StoreId          = store.Id,
                    VariantId        = variantId,
                    StockQuantity    = quantity,
                    ReservedQuantity = 0
                };
                _context.Inventories.Add(inventory);
            }
            else
            {
                inventory.StockQuantity = quantity;
            }

            _context.SaveChanges();

            _context.InventoryLogs.Add(new InventoryLog
            {
                InventoryId     = inventory.Id,
                ChangeType      = "SetQuantity",
                QuantityChanged = quantity - before,
                Note            = string.IsNullOrEmpty(note) ? "Cap nhat so luong thu cong" : note,
                CreatedAt       = DateTime.Now
            });
            _context.SaveChanges();

            TempData["SuccessMessage"] = $"Da cap nhat so luong thanh {quantity}.";
            return RedirectToAction("Index");
        }

        // Lich su thay doi ton kho cua 1 bien the
        public IActionResult Logs(int variantId)
        {
            var variant = _context.ProductVariants
                .Include(v => v.Product)
                .FirstOrDefault(v => v.Id == variantId);

            if (variant == null) return NotFound();

            var inventory = _context.Inventories
                .FirstOrDefault(i => i.VariantId == variantId);

            var logs = inventory != null
                ? _context.InventoryLogs
                    .Where(l => l.InventoryId == inventory.Id)
                    .OrderByDescending(l => l.CreatedAt)
                    .ToList()
                : new List<InventoryLog>();

            ViewBag.Variant  = variant;
            ViewBag.Inventory = inventory;
            return View(logs);
        }
    }
}
