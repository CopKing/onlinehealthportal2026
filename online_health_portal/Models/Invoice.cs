using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace online_health_portal.Models
{
    /// <summary>
    /// One bill per appointment. Amount is a SNAPSHOT of the doctor's fee at the
    /// time of booking — never a live lookup, or last month's invoices would change
    /// whenever a doctor updates their price.
    ///
    /// Table is snake_case, so every column needs an explicit mapping.
    /// </summary>
    [Table("invoices")]
    public class Invoice
    {
        [Key]
        [Column("invoice_id")]
        public int InvoiceId { get; set; }

        [Column("appointment_id")]
        public int AppointmentId { get; set; }

        [Column("patient_id")]
        public int? PatientId { get; set; }

        /// Consultation fee before tax.
        [Column("amount")]
        public decimal? Amount { get; set; }

        [Column("tax")]
        public decimal? Tax { get; set; }

        /// Stored rather than computed, so the total can never drift from what
        /// the patient was actually shown at the time.
        [Column("total_amount")]
        public decimal? TotalAmount { get; set; }

        /// Unpaid | Paid | Cancelled | Refunded  (varchar(20))
        [Column("status")]
        public string? Status { get; set; }

        [Column("generated_at")]
        public DateTime? GeneratedAt { get; set; }

        [ForeignKey("AppointmentId")]
        public virtual Appointment? Appointment { get; set; }

        [ForeignKey("PatientId")]
        public virtual Patient? Patient { get; set; }

        [NotMapped]
        public bool IsPaid => string.Equals(Status, "Paid", StringComparison.OrdinalIgnoreCase);

        [NotMapped]
        public string DisplayStatus => string.IsNullOrWhiteSpace(Status) ? "Unpaid" : Status;
    }
}
