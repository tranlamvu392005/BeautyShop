using BeautyShop.Data;
using BeautyShop.Models;
using BeautyShop.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BeautyShop.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly GhnService _ghn;
        private readonly IEmailService _emailService;

        public OrdersController(ApplicationDbContext context, GhnService ghn, IEmailService emailService)
        {
            _context = context;
            _ghn = ghn;
            _emailService = emailService;
        }

        public IActionResult Index(string searchCode, string status)
        {
            var role = HttpContext.Session.GetString("Role");
            if (role != "Admin" && role != "Employee")
            {
                return RedirectToAction("Index", "Home", new { area = "" });
            }

            var query = _context.Orders.AsQueryable();

            // Tìm kiếm theo mã đơn hàng hoặc tên khách hàng hoặc SĐT
            if (!string.IsNullOrEmpty(searchCode))
            {
                query = query.Where(x =>
                    x.OrderCode.Contains(searchCode) ||
                    x.CustomerName.Contains(searchCode) ||
                    x.PhoneNumber.Contains(searchCode));
            }

            // Lọc theo trạng thái đơn hàng
            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(x => x.OrderStatus == status);
            }

            ViewBag.CurrentSearchCode = searchCode;
            ViewBag.CurrentStatus = status;

            var orders = query
                .OrderByDescending(x => x.CreatedAt)
                .ToList();

            return View(orders);
        }

        [HttpPost]
        public IActionResult UpdateStatus(int orderId, string paymentStatus, string orderStatus)
        {
            var order = _context.Orders
                .Include(x => x.OrderDetails!)
                    .ThenInclude(x => x.Variant!)
                        .ThenInclude(x => x!.Product)
                .FirstOrDefault(x => x.Id == orderId);

            if (order == null)
                return RedirectToAction(nameof(Index));

            string oldStatus = order.OrderStatus;

            // 1. Cập nhật trạng thái thanh toán
            order.PaymentStatus = paymentStatus;

            // 2. Cập nhật trạng thái vận đơn & Lưu lịch sử nếu có thay đổi
            if (oldStatus != orderStatus)
            {
                order.OrderStatus = orderStatus;

                _context.OrderHistories.Add(new OrderHistory
                {
                    OrderId = order.Id,
                    OldStatus = oldStatus,
                    NewStatus = orderStatus,
                    CreatedAt = DateTime.Now
                });

                // ============================================================
                // TRỪ TỒN KHO KHI ADMIN XÁC NHẬN/DUYỆT ĐƠN HÀNG
                // ============================================================
                var unapprovedStatuses = new[] { "Pending", "Cho xac nhan", "Chờ xác nhận", "Chờ duyệt" };
                bool wasUnapproved = unapprovedStatuses.Contains(oldStatus);
                bool isNowApproved = !unapprovedStatuses.Contains(orderStatus) && orderStatus != "Cancelled" && orderStatus != "Hủy bỏ đơn" && orderStatus != "Đã hủy";

                if (wasUnapproved && isNowApproved)
                {
                    var store = _context.Stores.FirstOrDefault();
                    foreach (var detail in order.OrderDetails ?? new List<OrderDetail>())
                    {
                        var inv = _context.Inventories.FirstOrDefault(i => i.VariantId == detail.VariantId);
                        if (inv == null)
                        {
                            inv = new Inventory
                            {
                                StoreId = store?.Id ?? 1,
                                VariantId = detail.VariantId,
                                StockQuantity = 0,
                                ReservedQuantity = 0
                            };
                            _context.Inventories.Add(inv);
                            _context.SaveChanges();
                        }

                        int deduct = Math.Min(detail.Quantity, inv.StockQuantity);
                        inv.StockQuantity -= deduct;

                        _context.InventoryLogs.Add(new InventoryLog
                        {
                            InventoryId = inv.Id,
                            ChangeType = "OrderApproved",
                            QuantityChanged = -deduct,
                            Note = $"Admin duyet don hang #{order.OrderCode}",
                            CreatedAt = DateTime.Now
                        });
                    }
                }
                else if (!wasUnapproved && (orderStatus == "Cancelled" || orderStatus == "Hủy bỏ đơn" || orderStatus == "Đã hủy"))
                {
                    // NẾU HỦY ĐƠN ĐÃ DUYỆT -> CỘNG HOÀN KHO
                    foreach (var detail in order.OrderDetails ?? new List<OrderDetail>())
                    {
                        var inv = _context.Inventories.FirstOrDefault(i => i.VariantId == detail.VariantId);
                        if (inv != null)
                        {
                            inv.StockQuantity += detail.Quantity;

                            _context.InventoryLogs.Add(new InventoryLog
                            {
                                InventoryId = inv.Id,
                                ChangeType = "OrderCancelled",
                                QuantityChanged = detail.Quantity,
                                Note = $"Huy don hang da duyet #{order.OrderCode}",
                                CreatedAt = DateTime.Now
                            });
                        }
                    }
                }

                // ============================================================
                // KHI ADMIN XÁC NHẬN ĐƠN → TỰ ĐỘNG TẠO ĐƠN TRÊN GHN
                // ============================================================
                if (orderStatus == "Confirmed" && string.IsNullOrEmpty(order.GhnOrderCode))
                {
                    try
                    {
                        int totalWeight = (order.OrderDetails?.Sum(x => x.Quantity) ?? 1) * 300;
                        if (totalWeight < 1) totalWeight = 300;

                        string? ghnCode = _ghn.CreateOrderAsync(
                            toName: order.CustomerName,
                            toPhone: order.PhoneNumber,
                            toAddress: order.ShippingAddress,
                            toDistrictId: order.ToDistrictId > 0 ? order.ToDistrictId : 1442,
                            toWardCode: !string.IsNullOrEmpty(order.ToWardCode) ? order.ToWardCode : "21307",
                            codAmount: order.PaymentMethod == "COD" ? (int)order.FinalAmount : 0,
                            weightGram: totalWeight,
                            clientOrderCode: order.OrderCode
                        ).GetAwaiter().GetResult();

                        if (!string.IsNullOrEmpty(ghnCode))
                        {
                            order.GhnOrderCode = ghnCode;
                        }
                    }
                    catch
                    {
                    }
                }

                // ============================================================
                // GỬI EMAIL THÔNG BÁO CẬP NHẬT TRẠNG THÁI TỰ ĐỘNG
                // ============================================================
                var userObj = order.UserId.HasValue ? _context.Users.FirstOrDefault(u => u.Id == order.UserId.Value) : null;
                string recipientEmail = userObj?.Email ?? "";
                if (!string.IsNullOrEmpty(recipientEmail))
                {
                    _emailService.SendOrderStatusUpdateEmailAsync(order, recipientEmail, oldStatus, orderStatus);
                }
            }

            order.UpdatedAt = DateTime.Now;
            _context.SaveChanges();

            return RedirectToAction(nameof(Details), new { id = orderId });
        }

        public IActionResult Details(int id)
        {
            var order = _context.Orders
                .Include(x => x.OrderDetails)
                .ThenInclude(x => x.Variant)
                .FirstOrDefault(x => x.Id == id);

            if (order == null)
                return RedirectToAction(nameof(Index));

            return View(order);
        }
    }
}