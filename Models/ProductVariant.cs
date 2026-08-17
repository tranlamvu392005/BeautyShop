using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace BeautyShop.Models
{
    public class ProductVariant
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        [Required]
        [MaxLength(100)]
        public string SKU { get; set; }

        [MaxLength(100)]
        public string? Barcode { get; set; }

        [MaxLength(20)]
        public string? ColorCode { get; set; }

        [MaxLength(100)]
        public string? ColorName { get; set; }

        [MaxLength(50)]
        public string? Volume { get; set; }

        // BỔ SUNG THÊM TRƯỜNG NÀY ĐỂ LƯU GIÁ GỐC CHƯA GIẢM
        [Required]
        public decimal OriginalPrice { get; set; }

        [Required]
        public decimal RetailPrice { get; set; }

        public string? ImageUrl { get; set; }

        public Product? Product { get; set; }
        public ICollection<Inventory>? Inventories { get; set; }
        public ICollection<CartItem>? CartItems { get; set; }
    }
}