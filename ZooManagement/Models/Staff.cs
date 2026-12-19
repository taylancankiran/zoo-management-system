using System.ComponentModel.DataAnnotations;

namespace ZooManagement.Models
{
    public class Staff
    {
        [Key]
        public int StaffID { get; set; }

        [Required(ErrorMessage = "First name is required.")]
        [Display(Name = "First Name")]
        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required.")]
        [Display(Name = "Last Name")]
        [StringLength(50)]
        public string LastName { get; set; } = string.Empty;

        [Display(Name = "Contact Info")]
        [StringLength(255)]
        public string? ContactInfo { get; set; }

        [Required(ErrorMessage = "Role is required.")]
        [Display(Name = "Role")]
        [StringLength(50)]
        public string Role { get; set; } = string.Empty;

        [Display(Name = "Team")]
        public int? TeamID { get; set; }

        // Navigation
        public Team? Team { get; set; }
        public ICollection<MedicalRecord> MedicalRecords { get; set; } = new List<MedicalRecord>();
    }
}
