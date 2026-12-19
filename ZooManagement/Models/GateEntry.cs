using System.ComponentModel.DataAnnotations;

namespace ZooManagement.Models
{
    /// <summary>
    /// Zoo gate entry record.
    /// Created when reserved visitors' physical entry is confirmed.
    /// </summary>
    public class GateEntry
    {
        [Key]
        public int GateEntryID { get; set; }

        [Required]
        [Display(Name = "Appointment")]
        public int AppointmentID { get; set; }

        [Display(Name = "Entry Time")]
        public DateTime EntryTime { get; set; } = DateTime.Now;

        [Display(Name = "Checked In By")]
        [StringLength(100)]
        public string? CheckedInBy { get; set; }

        [Display(Name = "Notes")]
        [StringLength(500)]
        public string? Notes { get; set; }

        // Navigation
        public Appointment? Appointment { get; set; }
    }

    /// <summary>
    /// ViewModel for fake payment process
    /// </summary>
    public class PaymentViewModel
    {
        public int AppointmentID { get; set; }

        // Multiple appointment IDs (multi-enclosure)
        public List<int> AppointmentIDs { get; set; } = new();

        [Required(ErrorMessage = "Card number is required.")]
        [Display(Name = "Card Number")]
        [StringLength(19, MinimumLength = 16)]
        [RegularExpression(@"[\d\s]{16,19}", ErrorMessage = "Please enter a valid card number.")]
        public string CardNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Card holder name is required.")]
        [Display(Name = "Card Holder")]
        [StringLength(100)]
        public string CardHolder { get; set; } = string.Empty;

        [Required(ErrorMessage = "Expiry date is required.")]
        [Display(Name = "Expiry (MM/YY)")]
        [RegularExpression(@"(0[1-9]|1[0-2])\/\d{2}", ErrorMessage = "Valid format: MM/YY")]
        public string ExpiryDate { get; set; } = string.Empty;

        [Required(ErrorMessage = "CVV is required.")]
        [Display(Name = "CVV")]
        [StringLength(4, MinimumLength = 3)]
        [RegularExpression(@"\d{3,4}", ErrorMessage = "CVV must be 3 or 4 digits.")]
        public string CVV { get; set; } = string.Empty;

        // For display (filled from controller)
        public decimal TotalAmount { get; set; }
        public List<Appointment> Appointments { get; set; } = new();
    }

    /// <summary>
    /// ViewModel for gate control form
    /// </summary>
    public class GateControlViewModel
    {
        public string? SearchQuery { get; set; }
        public Appointment? FoundAppointment { get; set; }
        public List<GateEntry> RecentEntries { get; set; } = new();
        public string? Message { get; set; }
        public bool IsSuccess { get; set; }
    }
}
