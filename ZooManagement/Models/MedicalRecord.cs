using System.ComponentModel.DataAnnotations;

namespace ZooManagement.Models
{
    public class MedicalRecord
    {
        [Key]
        public int RecordID { get; set; }

        [Required]
        [Display(Name = "Animal")]
        public int AnimalID { get; set; }

        [Display(Name = "Staff")]
        public int? StaffID { get; set; }

        [Required(ErrorMessage = "Intervention date is required.")]
        [Display(Name = "Intervention Date")]
        public DateTime InterventionDate { get; set; }

        [Display(Name = "Record Date")]
        public DateOnly RecordDate { get; set; }

        [Display(Name = "Diagnosis")]
        public string? Diagnosis { get; set; }

        [Display(Name = "Treatment")]
        public string? Treatment { get; set; }

        [Display(Name = "Description")]
        public string? Description { get; set; }

        // Navigation
        public Animal? Animal { get; set; }
        public Staff? Staff { get; set; }
    }

    public class FeedingSchedule
    {
        [Key]
        public int FeedingID { get; set; }

        [Required]
        [Display(Name = "Animal")]
        public int AnimalID { get; set; }

        [Required(ErrorMessage = "Feeding time is required.")]
        [Display(Name = "Feeding Time")]
        public TimeSpan FeedingTime { get; set; }

        [Display(Name = "Feed Time")]
        public TimeSpan FeedTime { get; set; }

        [Required(ErrorMessage = "Food type is required.")]
        [Display(Name = "Food Type")]
        [StringLength(100)]
        public string FoodType { get; set; } = string.Empty;

        [Display(Name = "Notes")]
        public string? Notes { get; set; }

        // Navigation
        public Animal? Animal { get; set; }
    }
}
