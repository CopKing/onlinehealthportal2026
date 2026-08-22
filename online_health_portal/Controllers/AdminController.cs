using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using online_health_portal.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System.Text.Json; // ADDED: Built-in JSON handling
using System; // ADDED: For DateTime and Linq

namespace online_health_portal.Controllers
{
    public class AdminController : Controller
    {
        private readonly OnlineHealthPortalContext _context;

        public AdminController(OnlineHealthPortalContext context)
        {
            _context = context;
        }

        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("UserRole") == "ADMIN";
        }

        /// GET: Admin Dashboard
        public async Task<IActionResult> Index()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            // 1. Basic Statistics
            ViewBag.DoctorCount = await _context.Doctors.CountAsync();
            ViewBag.PatientCount = await _context.Patients.CountAsync();
            ViewBag.AppointmentCount = await _context.Appointments.CountAsync();
            ViewBag.PendingRecords = await _context.MedicalRecords.CountAsync(r => r.ApprovalStatus == "Pending");

            // 2. Data for Appointment Status Chart (Doughnut)
            var statusData = await _context.Appointments
                .GroupBy(a => a.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();

            ViewBag.StatusLabels = JsonSerializer.Serialize(statusData.Select(s => s.Status).ToList());
            ViewBag.StatusCounts = JsonSerializer.Serialize(statusData.Select(s => s.Count).ToList());

            // 3. Data for Weekly Trends (Line Chart)
            // FIX: Use DateOnly instead of DateTime
            DateOnly startDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-6));

            var appointmentsLastWeek = await _context.Appointments
                .Where(a => a.AppointmentDate >= startDate)
                .ToListAsync();

            // Group in memory
            var weeklyData = appointmentsLastWeek
                .GroupBy(a => a.AppointmentDate) // Group by DateOnly directly
                .Select(g => new { Date = g.Key, Count = g.Count() })
                .ToList();

            // Ensure all 7 days exist in the list
            var labels = new List<string>();
            var counts = new List<int>();
            for (int i = 0; i < 7; i++)
            {
                var date = startDate.AddDays(i);
                labels.Add(date.ToString("dd MMM"));
                var dataPoint = weeklyData.FirstOrDefault(d => d.Date == date);
                counts.Add(dataPoint?.Count ?? 0);
            }

            ViewBag.WeeklyLabels = JsonSerializer.Serialize(labels);
            ViewBag.WeeklyCounts = JsonSerializer.Serialize(counts);

            // 4. Recent Activity
            var recentAppointments = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .OrderByDescending(a => a.AppointmentDate)
                .Take(5)
                .ToListAsync();

            return View(recentAppointments);
        }

        // GET: Medical Records for Approval
        public async Task<IActionResult> Records()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var records = await _context.MedicalRecords
                .Include(m => m.Patient)
                .Include(m => m.Doctor)
                .OrderByDescending(m => m.RecordDate)
                .ToListAsync();

            return View(records);
        }

        // POST: Approve Record
        [HttpPost]
        public async Task<IActionResult> ApproveRecord(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var record = await _context.MedicalRecords.FindAsync(id);
            if (record != null)
            {
                record.ApprovalStatus = "Approved";
                _context.Update(record);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Records");
        }

        // GET: Admin/EditRecord/5
        public async Task<IActionResult> EditRecord(int? id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");
            if (id == null) return NotFound();

            // Use RecordId to find the record
            var record = await _context.MedicalRecords
                .Include(m => m.Patient)
                .Include(m => m.Doctor)
                .FirstOrDefaultAsync(m => m.RecordId == id);

            if (record == null) return NotFound();

            return View(record);
        }

        // POST: Admin/EditRecord/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditRecord(int id, [Bind("RecordId,Diagnosis,Symptoms,ApprovalStatus")] MedicalRecord record)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            // Ensure the ID from URL matches the ID from the Form
            if (id != record.RecordId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    // Fetch the existing record from DB
                    var recordInDb = await _context.MedicalRecords.FindAsync(id);
                    if (recordInDb == null) return NotFound();

                    // Update allowed fields only
                    recordInDb.Diagnosis = record.Diagnosis;
                    recordInDb.Symptoms = record.Symptoms;
                    recordInDb.ApprovalStatus = record.ApprovalStatus;

                    _context.Update(recordInDb);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.MedicalRecords.Any(e => e.RecordId == record.RecordId))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(Records));
            }
            return View(record);
        }


        // GET: AI Diagnostics History
        public async Task<IActionResult> Diagnostics()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var diagnostics = await _context.AiDiagnostics
                .Include(a => a.Patient)
                .OrderByDescending(d => d.CreatedAt)
                .ToListAsync();

            return View(diagnostics);
        }

        // GET: List of Pending Users
        public async Task<IActionResult> PendingUsers()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var pendingUsers = await _context.Users
                .Where(u => u.Status == "PENDING")
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            return View(pendingUsers);
        }

        // GET: Approve Doctor Form
        public async Task<IActionResult> ApproveDoctor(int userId)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound();

            return View(user);
        }

        // POST: Approve Doctor (Simplified)
        [HttpPost]
        [ActionName("ApproveDoctor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmApproveDoctor(int userId)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound();

            var doctor = new Doctor
            {
                UserId = userId,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Specialization = "Not Specified",
                Qualification = "Not Specified",
                ConsultationFee = 0
            };

            _context.Add(doctor);
            user.Status = "ACTIVE";
            _context.Update(user);

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(PendingUsers));
        }

        // GET: Approve Patient Form
        public async Task<IActionResult> ApprovePatient(int userId)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound();

            return View(user);
        }

        // POST: Approve Patient
        [HttpPost]
        [ActionName("ApprovePatient")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmApprovePatient(int userId)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound();

            var patient = new Patient
            {
                UserId = userId,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Gender = user.Gender
            };

            _context.Add(patient);
            user.Status = "ACTIVE";
            _context.Update(user);

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(PendingUsers));
        }
    }
}
