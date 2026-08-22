using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using online_health_portal.Models;
using online_health_portal.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace online_health_portal.Controllers
{
    public class HomeController : Controller
    {
        private readonly OnlineHealthPortalContext _context;

        public HomeController(OnlineHealthPortalContext context)
        {
            _context = context;
        }

        /// How many doctors appear in the hero availability panel.
        private const int PanelSize = 4;

        /// How many specialties appear in the directory section.
        private const int SpecialtyLimit = 6;

        public async Task<IActionResult> Index()
        {
            var vm = new HomeViewModel();
            var today = DateOnly.FromDateTime(DateTime.Now);

            // ── Headline counts, all real ──
            vm.DoctorCount = await _context.Doctors.CountAsync();
            vm.PatientCount = await _context.Patients.CountAsync();
            vm.AppointmentCount = await _context.Appointments.CountAsync();

            vm.SpecialtyCount = await _context.Doctors
                .Where(d => d.Specialization != null && d.Specialization != "")
                .Select(d => d.Specialization)
                .Distinct()
                .CountAsync();

            var reviews = await _context.Reviews.ToListAsync();
            vm.ReviewCount = reviews.Count;
            if (reviews.Count > 0)
            {
                var ratings = reviews.Select(r => (decimal?)r.Rating).Where(r => r.HasValue).ToList();
                if (ratings.Count > 0)
                {
                    vm.AverageRating = Math.Round(ratings.Average(r => r!.Value), 1);
                }
            }

            // ── Who actually has published hours ──
            var scheduledDoctorIds = await _context.DoctorSchedules
                .Select(s => s.DoctorId)
                .Distinct()
                .ToListAsync();

            vm.NoScheduleData = scheduledDoctorIds.Count == 0;

            if (vm.NoScheduleData)
            {
                // Nothing to compute, and the view says so plainly rather than
                // rendering an empty panel that looks broken.
                return View(vm);
            }

            var bookable = await _context.Doctors
                .Where(d => scheduledDoctorIds.Contains(d.DoctorId))
                .ToListAsync();

            // ── Availability per doctor ──
            // Bounded work: one pass over doctors who have hours, each looking at
            // most SearchDays ahead. Fine at clinic scale; if the roster ever grows
            // large this is the thing to cache.
            var rows = new List<AvailabilityRow>();

            foreach (var d in bookable)
            {
                var next = await Availability.NextFreeAsync(_context, d.DoctorId);
                var slotsToday = await Availability.FreeSlotsAsync(_context, d.DoctorId, today);

                var f = string.IsNullOrWhiteSpace(d.FirstName) ? "" : d.FirstName.Trim().Substring(0, 1);
                var l = string.IsNullOrWhiteSpace(d.LastName) ? "" : d.LastName.Trim().Substring(0, 1);
                var initials = (f + l).ToUpper();
                if (string.IsNullOrEmpty(initials)) initials = "DR";

                rows.Add(new AvailabilityRow
                {
                    DoctorId = d.DoctorId,
                    Name = $"Dr. {d.FirstName} {d.LastName}".Trim(),
                    Initials = initials,
                    Specialization = d.Specialization ?? "General",
                    Location = d.Location,
                    NextDate = next?.Date,
                    NextTime = next?.Time,
                    NextLabel = Availability.Describe(next),
                    SlotsToday = slotsToday.Count,
                    IsToday = next?.Date == today
                });
            }

            vm.AvailableTodayCount = rows.Count(r => r.SlotsToday > 0);

            // Soonest first; doctors with nothing free sink to the bottom
            vm.Panel = rows
                .OrderByDescending(r => r.NextDate.HasValue)
                .ThenBy(r => r.NextDate)
                .ThenBy(r => r.NextTime)
                .Take(PanelSize)
                .ToList();

            // ── Specialties, with the soonest slot across that specialty ──
            var bySpecialty = bookable
                .Where(d => !string.IsNullOrWhiteSpace(d.Specialization))
                .GroupBy(d => d.Specialization!.Trim())
                .ToList();

            var specialtyRows = new List<SpecialtyRow>();

            foreach (var g in bySpecialty)
            {
                var ids = g.Select(x => x.DoctorId).ToHashSet();

                var soonest = rows
                    .Where(r => ids.Contains(r.DoctorId) && r.NextDate.HasValue)
                    .OrderBy(r => r.NextDate)
                    .ThenBy(r => r.NextTime)
                    .FirstOrDefault();

                specialtyRows.Add(new SpecialtyRow
                {
                    Name = g.Key,
                    DoctorCount = g.Count(),
                    NextLabel = soonest?.NextLabel ?? "No availability",
                    IsToday = soonest?.IsToday ?? false
                });
            }

            vm.Specialties = specialtyRows
                .OrderByDescending(s => s.IsToday)
                .ThenByDescending(s => s.DoctorCount)
                .Take(SpecialtyLimit)
                .ToList();

            return View(vm);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
