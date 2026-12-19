using System.ComponentModel.DataAnnotations;

namespace ZooManagement.Models
{
    public class Visitor
    {
        [Key]
        public int VisitorID { get; set; }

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

        // Navigation
        public ICollection<Visit> Visits { get; set; } = new List<Visit>();
    }

    public class Visit
    {
        [Key]
        public int VisitID { get; set; }

        [Required]
        [Display(Name = "Visitor")]
        public int VisitorID { get; set; }

        [Required(ErrorMessage = "Enclosure must be selected.")]
        [Display(Name = "Enclosure")]
        [StringLength(20)]
        public string EnclosureCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Visit date is required.")]
        [Display(Name = "Visit Date")]
        public DateOnly VisitDate { get; set; }

        [Required(ErrorMessage = "Group size is required.")]
        [Display(Name = "Group Size")]
        [Range(1, 100)]
        public int GroupSize { get; set; } = 1;

        // Navigation
        public Visitor? Visitor { get; set; }
        public Enclosure? Enclosure { get; set; }
    }
}
