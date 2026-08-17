using BeautyShop.Data;
using BeautyShop.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BeautyShop.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class VouchersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VouchersController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _context.Vouchers
                .OrderByDescending(x => x.Id)
                .ToListAsync());
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Create(Voucher model)
        {
            if (!ModelState.IsValid)
                return View(model);

            _context.Vouchers.Add(model);
            _context.SaveChanges();

            return RedirectToAction(nameof(Index));
        }

        public IActionResult Edit(int id)
        {
            var voucher = _context.Vouchers.Find(id);

            if (voucher == null)
                return NotFound();

            return View(voucher);
        }

        [HttpPost]
        public IActionResult Edit(Voucher model)
        {
            if (!ModelState.IsValid)
                return View(model);

            _context.Vouchers.Update(model);
            _context.SaveChanges();

            return RedirectToAction(nameof(Index));
        }

        public IActionResult ToggleStatus(int id)
        {
            var voucher = _context.Vouchers.Find(id);

            if (voucher == null)
                return RedirectToAction(nameof(Index));

            voucher.IsActive = !voucher.IsActive;

            _context.SaveChanges();

            return RedirectToAction(nameof(Index));
        }

        public IActionResult Delete(int id)
        {
            var voucher = _context.Vouchers.Find(id);

            if (voucher != null)
            {
                _context.Vouchers.Remove(voucher);
                _context.SaveChanges();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}