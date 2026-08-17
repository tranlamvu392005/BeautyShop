using BeautyShop.Data;
using BeautyShop.Models;
using BeautyShop.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BeautyShop.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class EmployeesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public EmployeesController(ApplicationDbContext context)
        {
            _context = context;
        }

        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("Role") == "Admin";
        }

        // ===== DANH SÁCH NHÂN VIÊN =====
        public async Task<IActionResult> Index(string keyword)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home", new { area = "" });

            var query = _context.Users
                .Include(x => x.Role)
                .Where(x => x.Role != null && (x.Role.Name == "Employee" || x.Role.Name == "Admin"))
                .AsQueryable();

            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(x =>
                    x.FullName.Contains(keyword) ||
                    x.Email.Contains(keyword) ||
                    (x.PhoneNumber != null && x.PhoneNumber.Contains(keyword)));
            }

            ViewBag.Keyword = keyword;
            return View(await query.OrderByDescending(x => x.CreatedAt).ToListAsync());
        }

        // ===== TẠO NHÂN VIÊN MỚI =====
        public IActionResult Create()
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home", new { area = "" });

            ViewBag.Roles = _context.Roles.Where(r => r.Name == "Admin" || r.Name == "Employee").ToList();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(AdminUserViewModel model)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home", new { area = "" });

            if (!ModelState.IsValid)
                return View(model);

            // Kiểm tra email trùng
            if (await _context.Users.AnyAsync(u => u.Email == model.Email))
            {
                ModelState.AddModelError("Email", "Email này đã được sử dụng.");
                return View(model);
            }

            var user = new User
            {
                FullName = model.FullName,
                Email = model.Email,
                PhoneNumber = model.PhoneNumber,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                RoleId = model.RoleId, // Lấy RoleId từ form
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đã tạo tài khoản nhân viên \"{user.FullName}\" thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ===== SỬA THÔNG TIN NHÂN VIÊN =====
        public async Task<IActionResult> Edit(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home", new { area = "" });

            var user = await _context.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id);
            if (user == null || (user.Role?.Name != "Employee" && user.Role?.Name != "Admin"))
                return RedirectToAction(nameof(Index));

            var vm = new AdminUserViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                RoleId = user.RoleId,
                IsActive = user.IsActive
            };

            ViewBag.Roles = _context.Roles.Where(r => r.Name == "Admin" || r.Name == "Employee").ToList();
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(AdminUserViewModel model)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home", new { area = "" });

            var user = await _context.Users.FindAsync(model.Id);
            if (user == null) return NotFound();

            // Kiểm tra email trùng (trừ chính mình)
            if (await _context.Users.AnyAsync(u => u.Email == model.Email && u.Id != model.Id))
            {
                ModelState.AddModelError("Email", "Email này đã được sử dụng bởi tài khoản khác.");
                return View(model);
            }

            user.FullName = model.FullName;
            user.Email = model.Email;
            user.PhoneNumber = model.PhoneNumber;
            user.IsActive = model.IsActive;
            user.RoleId = model.RoleId; // Cập nhật RoleId

            // Đổi mật khẩu nếu có nhập mới
            if (!string.IsNullOrEmpty(model.Password))
            {
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đã cập nhật thông tin nhân viên \"{user.FullName}\" thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ===== KHÓA / MỞ TÀI KHOẢN =====
        public async Task<IActionResult> ToggleStatus(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home", new { area = "" });

            var user = await _context.Users.FindAsync(id);
            if (user == null) return RedirectToAction(nameof(Index));

            user.IsActive = !user.IsActive;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = user.IsActive
                ? $"Đã mở khóa tài khoản \"{user.FullName}\"."
                : $"Đã khóa tài khoản \"{user.FullName}\".";

            return RedirectToAction(nameof(Index));
        }

        // ===== XEM CHI TIẾT NHÂN VIÊN =====
        public async Task<IActionResult> Detail(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home", new { area = "" });

            var user = await _context.Users
                .Include(x => x.Role)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (user == null || user.Role?.Name != "Employee")
                return RedirectToAction(nameof(Index));

            // Lấy số đơn hàng Employee đã xử lý (thông qua OrderHistory hoặc đếm đơn)
            ViewBag.TotalOrdersProcessed = await _context.Orders.CountAsync();

            return View(user);
        }
    }
}
