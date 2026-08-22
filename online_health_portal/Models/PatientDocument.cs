using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace online_health_portal.Models;

[Table("patient_documents")]
public partial class PatientDocument
{
    [Key]
    [Column("DocumentId")] // FIX: Database is PascalCase
    public int DocumentId { get; set; }

    [Column("PatientId")] // FIX: Database is PascalCase
    public int? PatientId { get; set; }

    [Column("RecordId")] // FIX: Database is PascalCase
    public int? RecordId { get; set; }

    [Column("FileName")] // FIX: Database is PascalCase
    [StringLength(255)]
    public string FileName { get; set; } = null!;

    [Column("FilePath")] // FIX: Database is PascalCase
    [StringLength(255)]
    public string FilePath { get; set; } = null!;

    [Column("UploadedAt")] // FIX: Database is PascalCase
    public DateTime? UploadedAt { get; set; }

    [ForeignKey("PatientId")]
    [InverseProperty("PatientDocuments")]
    public virtual Patient? Patient { get; set; }

    [ForeignKey("RecordId")]
    [InverseProperty("PatientDocuments")]
    public virtual MedicalRecord? Record { get; set; }
}