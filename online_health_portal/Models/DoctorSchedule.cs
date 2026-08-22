using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace online_health_portal.Models
{
    /// <summary>
    /// A doctor's working window for one day of the week — "Dr. X is available
    /// Mondays 09:00–17:00". Slot length isn't stored in the table, so it's a
    /// convention in code (see AppointmentsController.SlotMinutes).
    ///
    /// Column attributes are required: this table is snake_case while `doctors`
    /// is PascalCase, so EF's conventions can't map it on their own.
    /// </summary>
    [Table("doctor_schedules")]
    public class DoctorSchedule
    {
        [Key]
        [Column("schedule_id")]
        public int ScheduleId { get; set; }

        [Column("doctor_id")]
        public int DoctorId { get; set; }

        /// Day name as stored in the database: "Monday" … "Sunday" (varchar(10)).
        [Column("available_day")]
        public string? AvailableDay { get; set; }

        // Nullable so a NULL in the database reads cleanly instead of throwing.
        // Rows missing either bound are skipped when generating slots.
        [Column("start_time")]
        public TimeOnly? StartTime { get; set; }

        [Column("end_time")]
        public TimeOnly? EndTime { get; set; }

        [ForeignKey("DoctorId")]
        public virtual Doctor? Doctor { get; set; }

        /// <summary>True when this row covers the given calendar date.</summary>
        public bool CoversDate(DateOnly date)
        {
            return !string.IsNullOrWhiteSpace(AvailableDay)
                && string.Equals(AvailableDay.Trim(),
                                 date.DayOfWeek.ToString(),
                                 StringComparison.OrdinalIgnoreCase);
        }
    }
}
