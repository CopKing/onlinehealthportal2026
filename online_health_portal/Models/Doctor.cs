using System;
using System.Collections.Generic;

namespace online_health_portal.Models
{
    public partial class Doctor
    {
        public Doctor()
        {
            Appointments = new HashSet<Appointment>();
            DoctorSchedules = new HashSet<DoctorSchedule>();
            MedicalRecords = new HashSet<MedicalRecord>();
            Prescriptions = new HashSet<Prescription>();
            Reviews = new HashSet<Review>(); // This initializes the correct list
        }

        public int DoctorId { get; set; }
        public int? UserId { get; set; }
        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string Specialization { get; set; } = null!;
        public string Qualification { get; set; } = null!;
        public int? ExperienceYears { get; set; }
        public string? Phone { get; set; }
        public decimal? ConsultationFee { get; set; }
        public string? Bio { get; set; }
        public decimal? Rating { get; set; }
        public string? Location { get; set; }
        public string? LanguagesSpoken { get; set; }
        public string? ProfileImage { get; set; }
        public string? Gender { get; set; }

        // Navigation Properties
        public virtual User? User { get; set; }
        public virtual ICollection<Appointment> Appointments { get; set; }
        public virtual ICollection<DoctorSchedule> DoctorSchedules { get; set; }
        public virtual ICollection<MedicalRecord> MedicalRecords { get; set; }
        public virtual ICollection<Prescription> Prescriptions { get; set; }

        // KEEP THIS ONE: Matches the constructor initialization
        public virtual ICollection<Review> Reviews { get; set; }

        // REMOVE THIS ONE: This is the duplicate causing the error
        // public virtual ICollection<Review> DoctorReviews { get; set; } = new List<Review>();

    }
}