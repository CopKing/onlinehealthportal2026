using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace online_health_portal.Models;

[Table("ai_diagnostics")]
public partial class AiDiagnostic
{
    [Key]
    [Column("diagnosis_id")]
    public int DiagnosisId { get; set; }

    [Column("patient_id")]
    public int? PatientId { get; set; }

    [Column("symptom_text", TypeName = "text")]
    public string SymptomText { get; set; } = null!;

    [Column("predicted_condition")]
    [StringLength(255)]
    [Unicode(false)]
    public string? PredictedCondition { get; set; }

    [Column("confidence_score", TypeName = "decimal(5, 2)")]
    public decimal? ConfidenceScore { get; set; }

    [Column("recommendation", TypeName = "text")]
    public string? Recommendation { get; set; }

    [Column("created_at", TypeName = "datetime")]
    public DateTime? CreatedAt { get; set; }

    [ForeignKey("PatientId")]
    [InverseProperty("AiDiagnostics")]
    public virtual Patient? Patient { get; set; }
}
