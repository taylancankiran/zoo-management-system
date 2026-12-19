using System.ComponentModel.DataAnnotations;

namespace ZooManagement.Models
{
    public class Animal
    {
        [Key]
        public int AnimalID { get; set; }

        [Required(ErrorMessage = "Animal name is required.")]
        [Display(Name = "Name")]
        [StringLength(50)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Species is required.")]
        [Display(Name = "Species")]
        [StringLength(100)]
        public string Species { get; set; } = string.Empty;

        [Required(ErrorMessage = "Category is required.")]
        [Display(Name = "Category")]
        [StringLength(100)]
        public string Category { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enclosure code is required.")]
        [Display(Name = "Enclosure")]
        [StringLength(20)]
        public string EnclosureCode { get; set; } = string.Empty;


        [Display(Name = "Team")]
        public int? TeamID { get; set; }

        // Navigation
        public Enclosure? Enclosure { get; set; }
        public Team? Team { get; set; }
        public ICollection<MedicalRecord> MedicalRecords { get; set; } = new List<MedicalRecord>();
        public ICollection<FeedingSchedule> FeedingSchedules { get; set; } = new List<FeedingSchedule>();
    }
}
