using System.ComponentModel.DataAnnotations;

namespace BeautyShop.Models
{
    public class Role
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Name { get; set; }

        public ICollection<User>? Users { get; set; }
    }
}