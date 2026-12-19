using System.ComponentModel.DataAnnotations;

namespace ZooManagement.Models
{
    public class Pricing
    {
        [Key]
        public int PricingID { get; set; }

        [Required(ErrorMessage = "Package name is required.")]
        [Display(Name = "Package Name")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Description")]
        [StringLength(500)]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Price is required.")]
        [Display(Name = "Price ($)")]
        [Range(0, 100000)]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Category is required.")]
        [Display(Name = "Category")]
        [StringLength(50)]
        public string Category { get; set; } = string.Empty;

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Features")]
        [StringLength(1000)]
        public string? Features { get; set; }

        [Display(Name = "Sort Order")]
        public int SortOrder { get; set; } = 0;
    }
}
