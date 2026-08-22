using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using online_health_portal.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace online_health_portal.Controllers
{
    public class DoctorDashboardController : Controller
    {
        private readonly OnlineHealthPortalContext _context;

        public DoctorDashboardController(OnlineHealthPortalContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // 1. Check Session
            int? userId = HttpContext.Session.GetInt32("UserId");
            string userRole = HttpContext.Session.GetString("UserRole");

            if (!userId.HasValue || userRole != "DOCTOR")
            {
                return RedirectToAction("Login", "Account");
            }

            // 2. Find the Doctor Profile
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId.Value);
            if (doctor == null)
            {
                return RedirectToAction("Create", "Doctors");
            }

            int doctorId = doctor.DoctorId;

            // 3. Statistics
            ViewBag.DoctorName = $"Dr. {doctor.FirstName} {doctor.LastName}";
            ViewBag.TotalAppointments = await _context.Appointments.CountAsync(a => a.DoctorId == doctorId);

            // FIX: Count where status is Scheduled OR NULL
            ViewBag.PendingAppointments = await _context.Appointments.CountAsync(a => a.DoctorId == doctorId && (a.Status == "Scheduled" || a.Status == null));

            ViewBag.CompletedAppointments = await _context.Appointments.CountAsync(a => a.DoctorId == doctorId && a.Status == "Completed");
            ViewBag.TotalPatients = await _context.Appointments
                .Where(a => a.DoctorId == doctorId)
                .Select(a => a.PatientId)
                .Distinct()
                .CountAsync();

            // 4. Upcoming Appointments
            // FIX: Filter for Scheduled OR NULL status, and include Patient data
            var upcomingAppointments = await _context.Appointments
                .Include(a => a.Patient)
                .Where(a => a.DoctorId == doctorId && (a.Status == "Scheduled" || a.Status == null))
                .OrderBy(a => a.AppointmentDate)
                .Take(10)
                .ToListAsync();

            return View(upcomingAppointments);
        }
    }
}