using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using online_health_portal.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace online_health_portal.Controllers
{
    public class PatientDashboardController : Controller
    {
        private readonly OnlineHealthPortalContext _context;

        public PatientDashboardController(OnlineHealthPortalContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // 1. Check Session
            int? userId = HttpContext.Session.GetInt32("UserId");
            string userRole = HttpContext.Session.GetString("UserRole");

            if (!userId.HasValue || userRole != "PATIENT")
            {
                return RedirectToAction("Login", "Account");
            }

            // 2. Find Patient Profile
            var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId.Value);
            if (patient == null)
            {
                return Content("Patient profile not found. Please contact support.");
            }

            int patientId = patient.PatientId;

            // 3. Statistics
            ViewBag.PatientName = $"{patient.FirstName} {patient.LastName}";
            ViewBag.TotalAppointments = await _context.Appointments.CountAsync(a => a.PatientId == patientId);
            ViewBag.UpcomingAppointments = await _context.Appointments.CountAsync(a => a.PatientId == patientId && (a.Status == "Scheduled" || a.Status == null) && a.AppointmentDate >= DateOnly.FromDateTime(DateTime.Today));
            ViewBag.CompletedConsultations = await _context.Appointments.CountAsync(a => a.PatientId == patientId && a.Status == "Completed");
            ViewBag.MedicalRecords = await _context.MedicalRecords.CountAsync(m => m.PatientId == patientId);

            // 4. Next Upcoming Appointment
            var nextAppointment = await _context.Appointments
                .Include(a => a.Doctor)
                .Where(a => a.PatientId == patientId && (a.Status == "Scheduled" || a.Status == null) && a.AppointmentDate >= DateOnly.FromDateTime(DateTime.Today))
                .OrderBy(a => a.AppointmentDate)
                .FirstOrDefaultAsync();

            ViewBag.NextAppointment = nextAppointment;

            // 5. Recent Medical Records
            var recentRecords = await _context.MedicalRecords
                .Include(m => m.Doctor)
                .Where(m => m.PatientId == patientId)
                .OrderByDescending(m => m.RecordDate)
                .Take(5)
                .ToListAsync();

            return View(recentRecords);
        }
    }
}