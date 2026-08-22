using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace online_health_portal.Models
{
    [Table("reviews")]
    public class Review
    {
        [Key]
        [Column("review_id")]
        public int ReviewId { get; set; }

        [Column("appointment_id")]
        public int? AppointmentId { get; set; }

        [Column("patient_id")]
        public int? PatientId { get; set; }

        [Column("doctor_id")]
        public int? DoctorId { get; set; }

        [Column("rating")]
        public int? Rating { get; set; }

        [Column("comment")]
        public string? Comment { get; set; }

        [Column("created_at")]
        public DateTime? CreatedAt { get; set; }

        // Navigation Properties
        [ForeignKey("AppointmentId")]
        public virtual Appointment? Appointment { get; set; }

        [ForeignKey("PatientId")]
        public virtual Patient? Patient { get; set; }

        // MAKE SURE THIS EXISTS:
        [ForeignKey("DoctorId")]
        public virtual Doctor? Doctor { get; set; }
    }
}
