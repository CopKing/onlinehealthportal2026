using System;
using System.Collections.Generic;

namespace online_health_portal.Models
{
    public partial class User
    {
        public User()
        {
            // Initialize lists to prevent null errors
            ChatMessages = new HashSet<ChatMessage>();
            Notifications = new HashSet<Notification>();
        }

        public int UserId { get; set; }
        public string Email { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
        public string Role { get; set; } = null!;
        public DateTime? CreatedAt { get; set; }
        public string? Status { get; set; }

        // New Fields added for Registration
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Phone { get; set; }
        public string? Gender { get; set; }
        public DateTime? Dob { get; set; }

        // Navigation Properties (Links to other tables)
        public virtual Doctor? Doctor { get; set; }
        public virtual Patient? Patient { get; set; }

        // These were missing and causing the error:
        public virtual ICollection<ChatMessage> ChatMessages { get; set; }
        public virtual ICollection<Notification> Notifications { get; set; }
    }
}
