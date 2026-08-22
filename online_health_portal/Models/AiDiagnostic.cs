using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema; // Required for attributes

namespace online_health_portal.Models
{
    [Table("ai_diagnostics")] // Maps C# class to SQL table name
    public partial class AiDiagnostic
    {
        // Database column is [DiagnosisId]
        [Column("DiagnosisId")]
        public int AiDiagnosticId { get; set; }

        // Database column is [PatientId]
        [Column("PatientId")]
        public int? PatientId { get; set; }

        // Database column is [SymptomText]
        [Column("SymptomText")]
        public string SymptomText { get; set; } = null!;

        // Database column is [PredictedCondition]
        [Column("PredictedCondition")]
        public string? PredictedCondition { get; set; }

        // Database column is [ConfidenceScore]
        [Column("ConfidenceScore")]
        public decimal? ConfidenceScore { get; set; }

        // Database column is [recommendation] (lowercase in your SQL script)
        [Column("recommendation")]
        public string? Recommendation { get; set; }

        // Database column is [CreatedAt]
        [Column("CreatedAt")]
        public DateTime? CreatedAt { get; set; }

        public virtual Patient? Patient { get; set; }
    }
}