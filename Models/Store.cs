using System.ComponentModel.DataAnnotations;

namespace BeautyShop.Models
{
    public class Store
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(255)]
        public string Name { get; set; }

        [Required]
        public string Address { get; set; }

        [MaxLength(20)]
        public string? Phone { get; set; }

        public decimal? Latitude { get; set; }

        public decimal? Longitude { get; set; }

        public bool IsActive { get; set; } = true;

        public ICollection<Inventory>? Inventories { get; set; }
    }
}