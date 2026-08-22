using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using online_health_portal.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace online_health_portal.Controllers
{
    public class ReviewsController : Controller
    {
        private readonly OnlineHealthPortalContext _context;

        public ReviewsController(OnlineHealthPortalContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Recomputes doctors.Rating from every review that doctor has.
        /// Without this the column never changes, so the stars shown in the
        /// directory and on profiles stay stale no matter how many reviews land.
        /// </summary>
        private async Task RefreshDoctorRatingAsync(int doctorId)
        {
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.DoctorId == doctorId);
            if (doctor == null) return;

            var scores = await _context.Reviews
                .Where(r => r.DoctorId == doctorId && r.Rating != null)
                .Select(r => r.Rating!.Value)
                .ToListAsync();

            // doctors.Rating is decimal(3,2), so an average of 1–5 always fits
            doctor.Rating = scores.Count > 0
                ? Math.Round((decimal)scores.Average(), 2)
                : null;

            _context.Update(doctor);
        }

        // GET: Reviews/Create
        public async Task<IActionResult> Create(int appointmentId, int doctorId)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "PATIENT") return RedirectToAction("Login", "Account");

            var userId = HttpContext.Session.GetInt32("UserId");
            var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId);
            if (patient == null) return RedirectToAction("Login", "Account");

            var appointment = await _context.Appointments
                .Include(a => a.Doctor)
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);

            if (appointment == null) return NotFound();

            // You may only review your own appointment. Without this, any patient
            // could rate any doctor by editing the URL.
            if (appointment.PatientId != patient.PatientId) return Forbid();

            var existingReview = await _context.Reviews
                .FirstOrDefaultAsync(r => r.AppointmentId == appointmentId);

            if (existingReview != null)
            {
                return RedirectToAction("AlreadyReviewed");
            }

            ViewBag.DoctorName = $"Dr. {appointment.Doctor?.FirstName} {appointment.Doctor?.LastName}".Trim();
            ViewBag.Specialization = appointment.Doctor?.Specialization;
            ViewBag.AppointmentDate = appointment.AppointmentDate;
            ViewBag.AppointmentId = appointmentId;
            ViewBag.DoctorId = appointment.DoctorId ?? doctorId;

            return View();
        }

        // POST: Reviews/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int AppointmentId, int DoctorId, int Rating, string Comment)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "PATIENT") return RedirectToAction("Login", "Account");

            var userId = HttpContext.Session.GetInt32("UserId");
            var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId);
            if (patient == null) return RedirectToAction("Login", "Account");

            var appointment = await _context.Appointments
                .Include(a => a.Doctor)
                .FirstOrDefaultAsync(a => a.AppointmentId == AppointmentId);

            if (appointment == null) return NotFound();

            // Re-check ownership on POST. The GET check only controls what's shown;
            // this is what actually stops a forged submission.
            if (appointment.PatientId != patient.PatientId) return Forbid();

            // And re-check for a duplicate — two open tabs would otherwise create two
            // reviews for one appointment, skewing the doctor's average.
            var already = await _context.Reviews.AnyAsync(r => r.AppointmentId == AppointmentId);
            if (already) return RedirectToAction("AlreadyReviewed");

            if (Rating < 1 || Rating > 5)
            {
                ViewBag.Error = "Please choose a rating between 1 and 5 stars.";
                ViewBag.DoctorName = $"Dr. {appointment.Doctor?.FirstName} {appointment.Doctor?.LastName}".Trim();
                ViewBag.Specialization = appointment.Doctor?.Specialization;
                ViewBag.AppointmentDate = appointment.AppointmentDate;
                ViewBag.AppointmentId = AppointmentId;
                ViewBag.DoctorId = DoctorId;
                return View();
            }

            // Trust the appointment for who's being rated, not the posted field
            var realDoctorId = appointment.DoctorId ?? DoctorId;

            var review = new Review
            {
                AppointmentId = AppointmentId,
                DoctorId = realDoctorId,
                PatientId = patient.PatientId,
                Rating = Rating,
                Comment = string.IsNullOrWhiteSpace(Comment) ? null : Comment.Trim(),
                CreatedAt = DateTime.Now
            };

            _context.Add(review);
            await _context.SaveChangesAsync();

            await RefreshDoctorRatingAsync(realDoctorId);
            await _context.SaveChangesAsync();

            TempData["RatedDoctor"] = $"Dr. {appointment.Doctor?.FirstName} {appointment.Doctor?.LastName}".Trim();
            TempData["RatedStars"] = Rating;
            TempData["RatedDoctorId"] = realDoctorId;

            return RedirectToAction("ThankYou");
        }

        public IActionResult ThankYou()
        {
            return View();
        }

        public IActionResult AlreadyReviewed()
        {
            return View();
        }
    }
}
