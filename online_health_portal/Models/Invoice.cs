using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace online_health_portal.Models;

[Table("invoices")]
public partial class Invoice
{
    [Key]
    [Column("invoice_id")]
    public int InvoiceId { get; set; }

    [Column("appointment_id")]
    public int? AppointmentId { get; set; }

    [Column("patient_id")]
    public int? PatientId { get; set; }

    [Column("amount", TypeName = "decimal(10, 2)")]
    public decimal Amount { get; set; }

    [Column("tax", TypeName = "decimal(10, 2)")]
    public decimal? Tax { get; set; }

    [Column("total_amount", TypeName = "decimal(10, 2)")]
    public decimal TotalAmount { get; set; }

    [Column("status")]
    [StringLength(20)]
    [Unicode(false)]
    public string? Status { get; set; }

    [Column("generated_at", TypeName = "datetime")]
    public DateTime? GeneratedAt { get; set; }

    [ForeignKey("AppointmentId")]
    [InverseProperty("Invoices")]
    public virtual Appointment? Appointment { get; set; }

    [ForeignKey("PatientId")]
    [InverseProperty("Invoices")]
    public virtual Patient? Patient { get; set; }
}
