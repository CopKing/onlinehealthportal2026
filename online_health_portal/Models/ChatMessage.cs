using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace online_health_portal.Models
{
    [Table("chat_messages")]
    public class ChatMessage
    {
        [Column("is_read")]
        public bool IsRead { get; set; } = false;

        [Key]
        [Column("message_id")]
        public int MessageId { get; set; }

        [Column("appointment_id")]
        public int AppointmentId { get; set; }

        [Column("sender_id")]
        public int SenderId { get; set; }

        [Column("message_text")]
        public string? MessageText { get; set; }

        [Column("timestamp", TypeName = "datetime")]
        public DateTime Timestamp { get; set; } = DateTime.Now;

        // Navigation properties for easier access
        [ForeignKey("AppointmentId")]
        public virtual Appointment? Appointment { get; set; }

        [ForeignKey("SenderId")]
        public virtual User? Sender { get; set; }
    }
}