namespace BeautyShop.Models
{
    public class Order
    {

        public int Id { get; set; }

        public string OrderCode { get; set; } = string.Empty;

        public int? UserId { get; set; }

        public int? StoreId { get; set; }

        public int? CartId { get; set; }


        public string CustomerName { get; set; } = string.Empty;

        public string PhoneNumber { get; set; } = string.Empty;
        public string ShippingAddress { get; set; } = string.Empty;

        public decimal TotalAmount { get; set; }

        public decimal DeliveryFee { get; set; }

        public decimal DiscountAmount { get; set; }

        public decimal FinalAmount { get; set; }

        public string OrderStatus { get; set; } = string.Empty;

        public string PaymentMethod { get; set; } = string.Empty;

        public string PaymentStatus { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        public User? User { get; set; }

        public Store? Store { get; set; }

        public Cart? Cart { get; set; }

        public ICollection<OrderDetail>? OrderDetails { get; set; }
        public string? GhnOrderCode { get; set; }
        // Mã vận đơn GHN (được gán khi Admin xác nhận đơn hàng)
     
        public int ToDistrictId { get; set; }
        public string? ToWardCode { get; set; }
    }
}