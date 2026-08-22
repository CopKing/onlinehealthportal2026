using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace online_health_portal.Models;

[Table("prescriptions")]
public partial class Prescription
{
    [Key]
    [Column("PrescriptionId")] // FIX: Database is PascalCase
    public int PrescriptionId { get; set; }

    [Column("RecordId")] // FIX: Database is PascalCase
    public int? RecordId { get; set; }

    [Column("PatientId")] // FIX: Database is PascalCase
    public int? PatientId { get; set; }

    [Column("DoctorId")] // FIX: Database is PascalCase
    public int? DoctorId { get; set; }

    [Column("notes", TypeName = "text")] // This one is lowercase in DB, correct
    public string? Notes { get; set; }

    [Column("CreatedAt")] // FIX: Database is PascalCase
    public DateTime? CreatedAt { get; set; }

    [ForeignKey("DoctorId")]
    [InverseProperty("Prescriptions")]
    public virtual Doctor? Doctor { get; set; }

    [ForeignKey("PatientId")]
    [InverseProperty("Prescriptions")]
    public virtual Patient? Patient { get; set; }

    [InverseProperty("Prescription")]
    public virtual ICollection<PrescriptionMedicine> PrescriptionMedicines { get; set; } = new List<PrescriptionMedicine>();

    [ForeignKey("RecordId")]
    [InverseProperty("Prescriptions")]
    public virtual MedicalRecord? Record { get; set; }
}