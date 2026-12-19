using System.ComponentModel.DataAnnotations;

namespace ZooManagement.Models
{
    // Archived deleted staff
    public class DeletedStaff
    {
        [Key] public int DeletedID { get; set; }
        public int? OriginalStaffID { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? ContactInfo { get; set; }
        public string? Role { get; set; }
        public int? TeamID { get; set; }
        public DateTime DeletedAt { get; set; }
    }

    // Archived deleted animals
    public class DeletedAnimal
    {
        [Key] public int DeletedID { get; set; }
        public int? OriginalAnimalID { get; set; }
        public string? Name { get; set; }
        public string? Category { get; set; }
        public string? Species { get; set; }
        public string? EnclosureCode { get; set; }
        public int? TeamID { get; set; }
        public string? DeleteReason { get; set; }  // Reason for deletion
        public DateTime DeletedAt { get; set; }
    }

    // Archived deleted enclosures
    public class DeletedEnclosure
    {
        [Key] public int DeletedID { get; set; }
        public string? OriginalEnclosureCode { get; set; }
        public int? Capacity { get; set; }
        public string? SpeciesType { get; set; }
        public TimeSpan? VisitStartTime { get; set; }
        public TimeSpan? VisitEndTime { get; set; }
        public DateTime DeletedAt { get; set; }
    }

    // Archived deleted visitors
    public class DeletedVisitor
    {
        [Key] public int DeletedID { get; set; }
        public int? OriginalVisitorID { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? ContactInfo { get; set; }
        public DateTime DeletedAt { get; set; } = DateTime.Now;
    }

    // Archived deleted visits
    public class DeletedVisit
    {
        [Key] public int DeletedID { get; set; }
        public int? OriginalVisitID { get; set; }
        public int? VisitorID { get; set; }
        public string? EnclosureCode { get; set; }
        public DateOnly? VisitDate { get; set; }
        public int? GroupSize { get; set; }
        public DateTime DeletedAt { get; set; } = DateTime.Now;
    }
}
