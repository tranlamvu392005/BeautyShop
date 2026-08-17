using System.ComponentModel.DataAnnotations;

namespace BeautyShop.ViewModels
{
    public class AdminUserViewModel
    {
        public int Id { get; set; }

        [Required]
        public string FullName { get; set; } = "";

        [Required]
        public string Email { get; set; } = "";

        public string? PhoneNumber { get; set; }

        public string Password { get; set; } = "";

        public int RoleId { get; set; }

        public bool IsActive { get; set; }
    }
}