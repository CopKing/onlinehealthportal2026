using System;
using System.Collections.Generic;

namespace online_health_portal.Models
{
    /// <summary>Everything the landing page shows, all of it read from the database.</summary>
    public class HomeViewModel
    {
        public List<AvailabilityRow> Panel { get; set; } = new List<AvailabilityRow>();
        public List<SpecialtyRow> Specialties { get; set; } = new List<SpecialtyRow>();

        public int DoctorCount { get; set; }
        public int PatientCount { get; set; }
        public int AppointmentCount { get; set; }
        public int SpecialtyCount { get; set; }
        public int ReviewCount { get; set; }
        public decimal? AverageRating { get; set; }

        /// Doctors with at least one free slot today.
        public int AvailableTodayCount { get; set; }

        /// True when nobody has published hours yet — the page then says so
        /// rather than showing an empty panel with no explanation.
        public bool NoScheduleData { get; set; }
    }

    public class AvailabilityRow
    {
        public int DoctorId { get; set; }
        public string Name { get; set; } = "";
        public string Initials { get; set; } = "";
        public string Specialization { get; set; } = "";
        public string? Location { get; set; }

        public DateOnly? NextDate { get; set; }
        public TimeOnly? NextTime { get; set; }
        public string NextLabel { get; set; } = "No availability";

        /// Free slots remaining today — drives the "3 OPEN" / "FULL" pill.
        public int SlotsToday { get; set; }
        public bool IsToday { get; set; }
    }

    public class SpecialtyRow
    {
        public string Name { get; set; } = "";
        public int DoctorCount { get; set; }
        public string NextLabel { get; set; } = "No availability";
        public bool IsToday { get; set; }
    }
}
