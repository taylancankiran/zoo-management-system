using System.ComponentModel.DataAnnotations;

namespace ZooManagement.Models
{
    public class Appointment
    {
        [Key]
        public int AppointmentID { get; set; }

        [Required]
        [Display(Name = "User")]
        public int UserID { get; set; }

        [Required(ErrorMessage = "Enclosure must be selected.")]
        [Display(Name = "Enclosure")]
        [StringLength(20)]
        public string EnclosureCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Appointment date is required.")]
        [Display(Name = "Appointment Date")]
        public DateOnly AppointmentDate { get; set; }

        [Required(ErrorMessage = "Appointment time is required.")]
        [Display(Name = "Appointment Time")]
        public TimeSpan AppointmentTime { get; set; }

        [Required(ErrorMessage = "Group size is required.")]
        [Display(Name = "Number of People")]
        [Range(1, 50)]
        public int GroupSize { get; set; } = 1;

        [Display(Name = "Status")]
        [StringLength(20)]
        public string Status { get; set; } = "Waiting";

        [Display(Name = "Creation Date")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Payment info
        [Display(Name = "Is Paid?")]
        public bool IsPaid { get; set; } = false;

        [Display(Name = "Payment Date")]
        public DateTime? PaymentDate { get; set; }

        [Display(Name = "Payment Reference")]
        [StringLength(100)]
        public string? PaymentRef { get; set; }

        [Display(Name = "Note")]
        [StringLength(500)]
        public string? Notes { get; set; }

        // Navigation
        public AppUser? User { get; set; }
        public Enclosure? Enclosure { get; set; }
    }
}
