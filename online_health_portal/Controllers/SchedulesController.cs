using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using online_health_portal.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace online_health_portal.Controllers
{
    /// <summary>
    /// Lets a doctor declare the hours they work. Everything downstream — the
    /// booking slot picker, "next available" in the directory, the home page
    /// panel — reads from what's set here.
    /// </summary>
    public class SchedulesController : Controller
    {
        private readonly OnlineHealthPortalContext _context;

        public SchedulesController(OnlineHealthPortalContext context)
        {
            _context = context;
        }

        /// Days in week order. Stored as names because `available_day` is varchar(10).
        public static readonly string[] Days =
        {
            "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"
        };

        private async Task<Doctor?> CurrentDoctorAsync()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return null;
            return await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId.Value);
        }

        // GET: /Schedules  — the signed-in doctor's own hours.
        // Admins can manage any doctor's hours by passing ?doctorId=
        public async Task<IActionResult> Index(int? doctorId)
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (HttpContext.Session.GetInt32("UserId") == null)
            {
                return RedirectToAction("Login", "Account");
            }

            Doctor? doctor;

            if (role == "ADMIN" && doctorId.HasValue)
            {
                doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.DoctorId == doctorId.Value);
            }
            else if (role == "DOCTOR")
            {
                doctor = await CurrentDoctorAsync();
            }
            else
            {
                return Forbid();
            }

            if (doctor == null) return NotFound();

            ViewBag.Doctor = doctor;

            var schedules = await _context.DoctorSchedules
                .Where(s => s.DoctorId == doctor.DoctorId)
                .ToListAsync();

            // Order by weekday then start time, in memory — SQL can't sort day names
            var ordered = schedules
                .OrderBy(s => Array.IndexOf(Days, (s.AvailableDay ?? "").Trim()))
                .ThenBy(s => s.StartTime ?? TimeOnly.MinValue)
                .ToList();

            return View(ordered);
        }

        // POST: add one working window
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int doctorId, string availableDay, TimeOnly startTime, TimeOnly endTime)
        {
            var role = HttpContext.Session.GetString("UserRole");
            var mine = await CurrentDoctorAsync();

            // A doctor may only edit their own hours; admins may edit anyone's.
            if (role != "ADMIN" && (mine == null || mine.DoctorId != doctorId))
            {
                return Forbid();
            }

            if (!Days.Contains(availableDay))
            {
                TempData["Error"] = "Please choose a valid day.";
                return RedirectToAction(nameof(Index), new { doctorId });
            }

            if (endTime <= startTime)
            {
                TempData["Error"] = "The finish time has to be after the start time.";
                return RedirectToAction(nameof(Index), new { doctorId });
            }

            // Reject windows that overlap one already saved for that day, otherwise
            // the same slot would be generated twice.
            var sameDay = await _context.DoctorSchedules
                .Where(s => s.DoctorId == doctorId && s.AvailableDay == availableDay)
                .ToListAsync();

            bool overlaps = sameDay.Any(s =>
                s.StartTime.HasValue && s.EndTime.HasValue &&
                startTime < s.EndTime.Value && endTime > s.StartTime.Value);

            if (overlaps)
            {
                TempData["Error"] = $"That overlaps hours you already have on {availableDay}.";
                return RedirectToAction(nameof(Index), new { doctorId });
            }

            _context.DoctorSchedules.Add(new DoctorSchedule
            {
                DoctorId = doctorId,
                AvailableDay = availableDay,
                StartTime = startTime,
                EndTime = endTime
            });

            await _context.SaveChangesAsync();
            TempData["Success"] = $"Added {availableDay}, {startTime:HH\\:mm}–{endTime:HH\\:mm}.";

            return RedirectToAction(nameof(Index), new { doctorId });
        }

        // POST: remove a window
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int scheduleId)
        {
            var role = HttpContext.Session.GetString("UserRole");
            var schedule = await _context.DoctorSchedules.FindAsync(scheduleId);
            if (schedule == null) return NotFound();

            var mine = await CurrentDoctorAsync();
            if (role != "ADMIN" && (mine == null || mine.DoctorId != schedule.DoctorId))
            {
                return Forbid();
            }

            var doctorId = schedule.DoctorId;

            _context.DoctorSchedules.Remove(schedule);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Removed those hours. Appointments already booked are unaffected.";
            return RedirectToAction(nameof(Index), new { doctorId });
        }

        // POST: apply a Mon–Fri block in one go — the common case, and much less
        // tedious than adding five identical rows by hand.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddWeekdays(int doctorId, TimeOnly startTime, TimeOnly endTime)
        {
            var role = HttpContext.Session.GetString("UserRole");
            var mine = await CurrentDoctorAsync();

            if (role != "ADMIN" && (mine == null || mine.DoctorId != doctorId))
            {
                return Forbid();
            }

            if (endTime <= startTime)
            {
                TempData["Error"] = "The finish time has to be after the start time.";
                return RedirectToAction(nameof(Index), new { doctorId });
            }

            var existing = await _context.DoctorSchedules
                .Where(s => s.DoctorId == doctorId)
                .ToListAsync();

            var added = 0;

            foreach (var day in Days.Take(5))   // Monday–Friday
            {
                bool clash = existing.Any(s =>
                    (s.AvailableDay ?? "").Trim() == day &&
                    s.StartTime.HasValue && s.EndTime.HasValue &&
                    startTime < s.EndTime.Value && endTime > s.StartTime.Value);

                if (clash) continue;

                _context.DoctorSchedules.Add(new DoctorSchedule
                {
                    DoctorId = doctorId,
                    AvailableDay = day,
                    StartTime = startTime,
                    EndTime = endTime
                });
                added++;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = added == 0
                ? "Those hours were already covered on every weekday."
                : $"Added {added} weekday {(added == 1 ? "block" : "blocks")}.";

            return RedirectToAction(nameof(Index), new { doctorId });
        }
    }
}
