using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace online_health_portal.Models;

[Table("prescription_medicines")]
public partial class PrescriptionMedicine
{
    [Key]
    [Column("pm_id")]
    public int PmId { get; set; }

    [Column("prescription_id")]
    public int? PrescriptionId { get; set; }

    [Column("medicine_name")]
    [StringLength(100)]
    [Unicode(false)]
    public string MedicineName { get; set; } = null!;

    [Column("dosage")]
    [StringLength(50)]
    [Unicode(false)]
    public string Dosage { get; set; } = null!;

    [Column("duration")]
    [StringLength(50)]
    [Unicode(false)]
    public string? Duration { get; set; }

    [Column("frequency")]
    [StringLength(50)]
    [Unicode(false)]
    public string? Frequency { get; set; }

    [ForeignKey("PrescriptionId")]
    [InverseProperty("PrescriptionMedicines")]
    public virtual Prescription? Prescription { get; set; }
}
