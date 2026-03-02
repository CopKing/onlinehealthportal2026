using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace online_health_portal.Models;

[Table("doctors")]
[Index("UserId", Name = "UQ__doctors__B9BE370EC8EC7F5B", IsUnique = true)]
public partial class Doctor
{
    [Key]
    [Column("doctor_id")]
    public int DoctorId { get; set; }

    [Column("user_id")]
    public int? UserId { get; set; }

    [Column("first_name")]
    [StringLength(50)]
    [Unicode(false)]
    public string FirstName { get; set; } = null!;

    [Column("last_name")]
    [StringLength(50)]
    [Unicode(false)]
    public string LastName { get; set; } = null!;

    [Column("specialization")]
    [StringLength(100)]
    [Unicode(false)]
    public string Specialization { get; set; } = null!;

    [Column("qualification")]
    [StringLength(100)]
    [Unicode(false)]
    public string Qualification { get; set; } = null!;

    [Column("experience_years")]
    public int? ExperienceYears { get; set; }

    [Column("phone")]
    [StringLength(20)]
    [Unicode(false)]
    public string? Phone { get; set; }

    [Column("consultation_fee", TypeName = "decimal(10, 2)")]
    public decimal? ConsultationFee { get; set; }

    [Column("bio", TypeName = "text")]
    public string? Bio { get; set; }

    [Column("rating", TypeName = "decimal(3, 2)")]
    public decimal? Rating { get; set; }

    [Column("location")]
    [StringLength(100)]
    [Unicode(false)]
    public string? Location { get; set; }

    [Column("languages_spoken")]
    [StringLength(100)]
    [Unicode(false)]
    public string? LanguagesSpoken { get; set; }

    [Column("profile_image")]
    [StringLength(255)]
    [Unicode(false)]
    public string? ProfileImage { get; set; }

    [InverseProperty("Doctor")]
    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    [InverseProperty("Doctor")]
    public virtual ICollection<DoctorSchedule> DoctorSchedules { get; set; } = new List<DoctorSchedule>();

    [InverseProperty("Doctor")]
    public virtual ICollection<MedicalRecord> MedicalRecords { get; set; } = new List<MedicalRecord>();

    [InverseProperty("Doctor")]
    public virtual ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();

    [InverseProperty("Doctor")]
    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    [ForeignKey("UserId")]
    [InverseProperty("Doctor")]
    public virtual User? User { get; set; }
}
