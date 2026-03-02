using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace online_health_portal.Models;

[Table("medical_records")]
public partial class MedicalRecord
{
    [Key]
    [Column("record_id")]
    public int RecordId { get; set; }

    [Column("patient_id")]
    public int? PatientId { get; set; }

    [Column("doctor_id")]
    public int? DoctorId { get; set; }

    [Column("appointment_id")]
    public int? AppointmentId { get; set; }

    [Column("diagnosis", TypeName = "text")]
    public string? Diagnosis { get; set; }

    [Column("symptoms", TypeName = "text")]
    public string? Symptoms { get; set; }

    [Column("approval_status")]
    [StringLength(20)]
    [Unicode(false)]
    public string? ApprovalStatus { get; set; }

    [Column("record_date", TypeName = "datetime")]
    public DateTime? RecordDate { get; set; }

    [ForeignKey("AppointmentId")]
    [InverseProperty("MedicalRecords")]
    public virtual Appointment? Appointment { get; set; }

    [ForeignKey("DoctorId")]
    [InverseProperty("MedicalRecords")]
    public virtual Doctor? Doctor { get; set; }

    [ForeignKey("PatientId")]
    [InverseProperty("MedicalRecords")]
    public virtual Patient? Patient { get; set; }

    [InverseProperty("Record")]
    public virtual ICollection<PatientDocument> PatientDocuments { get; set; } = new List<PatientDocument>();

    [InverseProperty("Record")]
    public virtual ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
}
