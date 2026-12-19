using System.ComponentModel.DataAnnotations;

namespace ZooManagement.Models
{
    public class Team
    {
        [Key]
        public int TeamID { get; set; }


        [Required(ErrorMessage = "Responsible species is required.")]
        [Display(Name = "Responsible Species")]
        [StringLength(100)]
        public string ResponsibleSpecies { get; set; } = string.Empty;

        public int StaffCount { get; set; }
        public int AnimalCount { get; set; }

        // Navigation
        public ICollection<Staff> Staff { get; set; } = new List<Staff>();
        public ICollection<Animal> Animals { get; set; } = new List<Animal>();
    }
}
