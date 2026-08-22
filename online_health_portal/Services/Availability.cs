using Microsoft.EntityFrameworkCore;
using online_health_portal.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace online_health_portal.Services
{
    /// <summary>
    /// The single source of truth for what "available" means. Both the booking
    /// page and the home page read from here, so a slot can never be offered in
    /// one place and rejected in the other.
    ///
    /// Static rather than injected, so it needs no registration in Program.cs.
    /// </summary>
    public static class Availability
    {
        /// doctor_schedules stores a window but no slot length, so it lives here.
        public const int SlotMinutes = 30;

        /// How far ahead "next available" will look.
        public const int SearchDays = 14;

        /// <summary>
        /// Free slots for a doctor on one date: every slot inside their working
        /// windows, minus ones already booked, minus times already past today.
        /// </summary>
        public static async Task<List<TimeOnly>> FreeSlotsAsync(
            OnlineHealthPortalContext context, int doctorId, DateOnly date)
        {
            var dayName = date.DayOfWeek.ToString();

            var windows = await context.DoctorSchedules
                .Where(s => s.DoctorId == doctorId && s.AvailableDay == dayName)
                .ToListAsync();

            if (windows.Count == 0) return new List<TimeOnly>();

            var booked = await context.Appointments
                .Where(a => a.DoctorId == doctorId
                            && a.AppointmentDate == date
                            && a.Status != "Cancelled")
                .ToListAsync();

            // The cast compiles whether Appointment.StartTime is nullable or not.
            var taken = booked
                .Select(a => (TimeOnly?)a.StartTime)
                .Where(t => t.HasValue)
                .Select(t => t!.Value)
                .ToHashSet();

            var isToday = date == DateOnly.FromDateTime(DateTime.Now);
            var nowTime = TimeOnly.FromDateTime(DateTime.Now);

            var slots = new List<TimeOnly>();

            foreach (var w in windows)
            {
                if (!w.StartTime.HasValue || !w.EndTime.HasValue) continue;

                var cursor = w.StartTime.Value;
                var end = w.EndTime.Value;

                // A slot must finish inside the window, not merely start in it
                while (cursor.AddMinutes(SlotMinutes) <= end)
                {
                    if (!taken.Contains(cursor) && !(isToday && cursor <= nowTime))
                    {
                        slots.Add(cursor);
                    }
                    cursor = cursor.AddMinutes(SlotMinutes);
                }
            }

            return slots.Distinct().OrderBy(t => t).ToList();
        }

        /// <summary>Soonest free slot within SearchDays, or null if fully booked.</summary>
        public static async Task<(DateOnly Date, TimeOnly Time)?> NextFreeAsync(
            OnlineHealthPortalContext context, int doctorId)
        {
            var today = DateOnly.FromDateTime(DateTime.Now);

            for (var i = 0; i < SearchDays; i++)
            {
                var date = today.AddDays(i);
                var slots = await FreeSlotsAsync(context, doctorId, date);
                if (slots.Count > 0) return (date, slots[0]);
            }

            return null;
        }

        /// <summary>"Today · 15:40", "Tomorrow · 09:00", "Wed 12 Mar · 14:00".</summary>
        public static string Describe((DateOnly Date, TimeOnly Time)? slot)
        {
            if (slot == null) return "No availability";

            var today = DateOnly.FromDateTime(DateTime.Now);
            var d = slot.Value.Date;
            var t = slot.Value.Time.ToString("HH\\:mm");

            if (d == today) return $"Today · {t}";
            if (d == today.AddDays(1)) return $"Tomorrow · {t}";
            return $"{d:ddd dd MMM} · {t}";
        }
    }
}
