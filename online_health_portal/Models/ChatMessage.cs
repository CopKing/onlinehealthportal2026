using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace online_health_portal.Models;

[Table("chat_messages")]
public partial class ChatMessage
{
    [Key]
    [Column("message_id")]
    public int MessageId { get; set; }

    [Column("appointment_id")]
    public int? AppointmentId { get; set; }

    [Column("sender_id")]
    public int? SenderId { get; set; }

    [Column("message_text", TypeName = "text")]
    public string MessageText { get; set; } = null!;

    [Column("timestamp", TypeName = "datetime")]
    public DateTime? Timestamp { get; set; }

    [ForeignKey("AppointmentId")]
    [InverseProperty("ChatMessages")]
    public virtual Appointment? Appointment { get; set; }

    [ForeignKey("SenderId")]
    [InverseProperty("ChatMessages")]
    public virtual User? Sender { get; set; }
}
