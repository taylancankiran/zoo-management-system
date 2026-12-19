using System.ComponentModel.DataAnnotations;

namespace ZooManagement.Models
{
    public class BusSchedule
    {
        [Key]
        public int BusScheduleID { get; set; }

        [Required(ErrorMessage = "Hat adı gereklidir.")]
        [Display(Name = "Hat Adı")]
        [StringLength(100)]
        public string RouteName { get; set; } = string.Empty;

        [Display(Name = "Hat Açıklaması")]
        [StringLength(500)]
        public string? RouteDescription { get; set; }

        [Display(Name = "Duraklar")]
        [StringLength(500)]
        public string? Stops { get; set; }

        [Required(ErrorMessage = "Kalkış saatleri gereklidir.")]
        [Display(Name = "Kalkış Saatleri")]
        [StringLength(500)]
        public string DepartureTimes { get; set; } = string.Empty;

        [Display(Name = "Renk Kodu")]
        [StringLength(20)]
        public string? ColorCode { get; set; }

        [Display(Name = "Aktif")]
        public bool IsActive { get; set; } = true;
    }
}
