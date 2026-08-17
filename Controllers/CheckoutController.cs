using BeautyShop.Data;
using BeautyShop.Helpers;
using BeautyShop.Models;
using BeautyShop.Services;
using BeautyShop.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BeautyShop.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;

        public CheckoutController(ApplicationDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        public IActionResult Index()
        {
            if (HttpContext.Session.GetInt32("UserId") == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var cart = HttpContext.Session.GetObject<List<CartItemViewModel>>("CART") ?? new List<CartItemViewModel>();

            if (!cart.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            decimal cartTotal = cart.Sum(x => x.Total);
            ViewBag.CartTotal = cartTotal;

            return View(new CheckoutViewModel());
        }

        [HttpPost]
        public IActionResult Index(CheckoutViewModel model, string? OrderCode, string? VoucherCode)
        {
            if (!ModelState.IsValid)
            {
                var currentCart = HttpContext.Session.GetObject<List<CartItemViewModel>>("CART") ?? new List<CartItemViewModel>();
                ViewBag.CartTotal = currentCart.Sum(x => x.Total);
                return View(model);
            }

            var cart = HttpContext.Session.GetObject<List<CartItemViewModel>>("CART") ?? new List<CartItemViewModel>();

            if (!cart.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            int? userId = HttpContext.Session.GetInt32("UserId");
            decimal total = cart.Sum(x => x.Total);

            decimal deliveryFee = 30000;
            if (int.TryParse(Request.Form["ShippingFee"], out int parsedFee) && parsedFee > 0)
                deliveryFee = parsedFee;

            int toDistrictId = 0;
            int.TryParse(Request.Form["ToDistrictId"], out toDistrictId);
            string toWardCode = Request.Form["ToWardCode"].ToString() ?? "";

            string finalOrderCode = !string.IsNullOrEmpty(OrderCode)
                ? OrderCode
                : "ORD" + DateTime.Now.ToString("yyyyMMddHHmmss");

            decimal discountAmount = 0;
            if (!string.IsNullOrEmpty(VoucherCode))
            {
                var voucher = _context.Vouchers.FirstOrDefault(v => v.Code == VoucherCode && v.IsActive);
                if (voucher != null && DateTime.Now >= voucher.StartDate && DateTime.Now <= voucher.EndDate)
                {
                    if (voucher.TotalUsageLimit == null || voucher.UsedCount < voucher.TotalUsageLimit)
                    {
                        if (total >= voucher.MinOrderValue)
                        {
                            if (voucher.DiscountType == "Fixed") discountAmount = voucher.DiscountValue;
                            else if (voucher.DiscountType == "Percent") 
                            {
                                discountAmount = total * (voucher.DiscountValue / 100m);
                                if (voucher.MaxDiscountAmount.HasValue && discountAmount > voucher.MaxDiscountAmount.Value)
                                    discountAmount = voucher.MaxDiscountAmount.Value;
                            }
                            voucher.UsedCount += 1;
                        }
                    }
                }
            }

            // 1. Tạo và lưu thông tin Đơn hàng
            Order order = new Order
            {
                OrderCode = finalOrderCode,
                UserId = userId,
                CustomerName = model.CustomerName,
                PhoneNumber = model.PhoneNumber,
                ShippingAddress = model.ShippingAddress,
                TotalAmount = total,
                DeliveryFee = deliveryFee,
                DiscountAmount = discountAmount,
                FinalAmount = total + deliveryFee - discountAmount,
                OrderStatus = "Pending",
                PaymentMethod = model.PaymentMethod,
                PaymentStatus = model.PaymentMethod == "ChuyenKhoan" ? "Awaiting Payment" : "Unpaid",
                ToDistrictId = toDistrictId,
                ToWardCode = toWardCode,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            _context.Orders.Add(order);
            _context.SaveChanges();

            // 2. Lưu Chi tiết đơn hàng
            foreach (var item in cart)
            {
                OrderDetail detail = new OrderDetail
                {
                    OrderId = order.Id,
                    VariantId = item.VariantId,
                    Quantity = item.Quantity,
                    UnitPrice = item.Price
                };

                _context.OrderDetails.Add(detail);
            }
            _context.SaveChanges();

            // 3. Xóa sạch giỏ hàng dưới Database
            if (userId.HasValue)
            {
                var dbCart = _context.Carts.FirstOrDefault(c => c.UserId == userId.Value);
                if (dbCart != null)
                {
                    var dbCartItems = _context.CartItems.Where(ci => ci.CartId == dbCart.Id).ToList();
                    if (dbCartItems.Any())
                    {
                        _context.CartItems.RemoveRange(dbCartItems);
                        _context.SaveChanges();
                    }
                }
            }

            // 4. Xóa sạch giỏ hàng trên Session
            HttpContext.Session.Remove("CART");

            // 5. GỬI EMAIL XÁC NHẬN ĐẶT HÀNG TỰ ĐỘNG KHÔNG LÀM CHẬM RESPONSE
            var userObj = userId.HasValue ? _context.Users.FirstOrDefault(u => u.Id == userId.Value) : null;
            string recipientEmail = userObj?.Email ?? "";
            if (!string.IsNullOrEmpty(recipientEmail))
            {
                var fullOrder = _context.Orders
                    .Include(o => o.OrderDetails!)
                        .ThenInclude(d => d.Variant!)
                            .ThenInclude(v => v.Product)
                    .FirstOrDefault(o => o.Id == order.Id);

                if (fullOrder != null)
                {
                    _emailService.SendOrderConfirmationEmailAsync(fullOrder, recipientEmail);
                }
            }

            return RedirectToAction("Success", new { id = order.Id });
        }

        public IActionResult Success(int id)
        {
            var order = _context.Orders
                .Include(x => x.OrderDetails!)
                    .ThenInclude(x => x.Variant!)
                        .ThenInclude(x => x.Product)
                .FirstOrDefault(x => x.Id == id);

            if (order == null)
                return RedirectToAction("Index", "Home");

            return View(order);
        }
    }
}