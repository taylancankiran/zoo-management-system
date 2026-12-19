using System.ComponentModel.DataAnnotations;

namespace ZooManagement.Models
{
    public class Enclosure
    {
        [Key]
        [Required(ErrorMessage = "Enclosure code is required.")]
        [Display(Name = "Enclosure Code")]
        [StringLength(20)]
        public string EnclosureCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Capacity is required.")]
        [Display(Name = "Capacity")]
        [Range(1, 1000)]
        public int Capacity { get; set; }

        [Required(ErrorMessage = "Species is required.")]
        [Display(Name = "Species")]
        [StringLength(100)]
        public string SpeciesType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Visit start time is required.")]
        [Display(Name = "Visit Start Time")]
        public TimeSpan VisitStartTime { get; set; }

        [Required(ErrorMessage = "Visit end time is required.")]
        [Display(Name = "Visit End Time")]
        public TimeSpan VisitEndTime { get; set; }

        [Display(Name = "Visit Days")]
        [StringLength(200)]
        public string VisitDays { get; set; } = "Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday";

        // Navigation
        public ICollection<Animal> Animals { get; set; } = new List<Animal>();
        public ICollection<Visit> Visits { get; set; } = new List<Visit>();

        // Tür bazlı kapasite kontrolü: bu barınakta kaç hayvan var?
        public int CurrentAnimalCount { get; set; }

        // Bugün ziyaret günü mü?
        public bool IsOpenToday
        {
            get
            {
                var today = DateTime.Now.DayOfWeek.ToString();
                return !string.IsNullOrEmpty(VisitDays) && VisitDays.Contains(today, StringComparison.OrdinalIgnoreCase);
            }
        }

        // Şu an ziyarete açık mı? (hem gün hem saat kontrolü)
        public bool IsOpenNow
        {
            get
            {
                if (!IsOpenToday) return false;
                var now = DateTime.Now.TimeOfDay;
                return now >= VisitStartTime && now <= VisitEndTime;
            }
        }
    }
}
