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
    [Column("document_id")]
    public int DocumentId { get; set; }

    [Column("patient_id")]
    public int? PatientId { get; set; }

    [Column("record_id")]
    public int? RecordId { get; set; }

    [Column("file_name")]
    [StringLength(255)]
    [Unicode(false)]
    public string FileName { get; set; } = null!;

    [Column("file_path")]
    [StringLength(255)]
    [Unicode(false)]
    public string FilePath { get; set; } = null!;

    [Column("uploaded_at", TypeName = "datetime")]
    public DateTime? UploadedAt { get; set; }

    [ForeignKey("PatientId")]
    [InverseProperty("PatientDocuments")]
    public virtual Patient? Patient { get; set; }

    [ForeignKey("RecordId")]
    [InverseProperty("PatientDocuments")]
    public virtual MedicalRecord? Record { get; set; }
}
