using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace online_health_portal.Models;

[Table("patients")]
[Index("UserId", Name = "UQ__patients__B9BE370E235FBD8C", IsUnique = true)]
public partial class Patient
{
    [Key]
    [Column("patient_id")]
    public int PatientId { get; set; }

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

    [Column("dob")]
    public DateOnly? Dob { get; set; }

    [Column("gender")]
    [StringLength(20)]
    [Unicode(false)]
    public string? Gender { get; set; }

    [Column("phone")]
    [StringLength(20)]
    [Unicode(false)]
    public string? Phone { get; set; }

    [Column("address", TypeName = "text")]
    public string? Address { get; set; }

    [Column("blood_group")]
    [StringLength(5)]
    [Unicode(false)]
    public string? BloodGroup { get; set; }

    [Column("insurance_provider")]
    [StringLength(100)]
    [Unicode(false)]
    public string? InsuranceProvider { get; set; }

    [Column("insurance_policy_no")]
    [StringLength(50)]
    [Unicode(false)]
    public string? InsurancePolicyNo { get; set; }

    [Column("profile_image")]
    [StringLength(255)]
    [Unicode(false)]
    public string? ProfileImage { get; set; }

    [InverseProperty("Patient")]
    public virtual ICollection<AiDiagnostic> AiDiagnostics { get; set; } = new List<AiDiagnostic>();

    [InverseProperty("Patient")]
    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    [InverseProperty("Patient")]
    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();

    [InverseProperty("Patient")]
    public virtual ICollection<MedicalRecord> MedicalRecords { get; set; } = new List<MedicalRecord>();

    [InverseProperty("Patient")]
    public virtual ICollection<PatientDocument> PatientDocuments { get; set; } = new List<PatientDocument>();

    [InverseProperty("Patient")]
    public virtual ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();

    [InverseProperty("Patient")]
    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();


    [ForeignKey("UserId")]
    [InverseProperty("Patient")]
    public virtual User? User { get; set; }


}
