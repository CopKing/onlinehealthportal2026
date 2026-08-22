using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using online_health_portal.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace online_health_portal.Controllers
{
    public class PrescriptionsController : Controller
    {
        private readonly OnlineHealthPortalContext _context;

        public PrescriptionsController(OnlineHealthPortalContext context)
        {
            _context = context;
        }

        // GET: Prescriptions/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var prescription = await _context.Prescriptions
                .Include(p => p.Patient)
                .Include(p => p.Doctor)
                .Include(p => p.PrescriptionMedicines)
                .FirstOrDefaultAsync(p => p.PrescriptionId == id);

            if (prescription == null) return NotFound();

            // ── Authorisation ──
            // This action previously had none: any visitor, signed in or not, could
            // read any patient's prescription by incrementing the id in the URL.
            var role = HttpContext.Session.GetString("UserRole");
            var allowed = false;

            if (role == "ADMIN")
            {
                allowed = true;
            }
            else if (role == "DOCTOR")
            {
                var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId.Value);
                allowed = doctor != null && prescription.DoctorId == doctor.DoctorId;
            }
            else
            {
                var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId.Value);
                allowed = patient != null && prescription.PatientId == patient.PatientId;
            }

            if (!allowed) return Forbid();

            ViewBag.Role = role;
            return View(prescription);
        }

        // GET: Prescriptions/Create
        public async Task<IActionResult> Create(int appointmentId)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "DOCTOR") return RedirectToAction("Login", "Account");

            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);

            if (appointment == null) return NotFound();

            // A doctor may only prescribe against their own appointment
            var userId = HttpContext.Session.GetInt32("UserId");
            var me = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);
            if (me == null || appointment.DoctorId != me.DoctorId) return Forbid();

            ViewBag.Appointment = appointment;
            return View();
        }

        // POST: Prescriptions/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int AppointmentId, string Notes,
            string[] MedicineName, string[] Dosage, string[] Duration, string[] Frequency)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);
            var appointment = await _context.Appointments.FindAsync(AppointmentId);

            if (doctor == null || appointment == null) return NotFound();
            if (appointment.DoctorId != doctor.DoctorId) return Forbid();

            var record = await _context.MedicalRecords.FirstOrDefaultAsync(m => m.AppointmentId == AppointmentId);

            if (record == null)
            {
                record = new MedicalRecord
                {
                    AppointmentId = AppointmentId,
                    PatientId = appointment.PatientId,
                    DoctorId = doctor.DoctorId,
                    RecordDate = DateTime.Now,
                    ApprovalStatus = "Approved",
                    Symptoms = "Consultation Notes"
                };
                _context.Add(record);
                await _context.SaveChangesAsync();
            }

            var prescription = new Prescription
            {
                PatientId = appointment.PatientId,
                DoctorId = doctor.DoctorId,
                Notes = Notes,
                CreatedAt = DateTime.Now,
                RecordId = record.RecordId
            };

            _context.Add(prescription);
            await _context.SaveChangesAsync();

            // Read the parallel arrays defensively — a row edited by hand in
            // DevTools can leave them different lengths and index out of range.
            var count = MedicineName?.Length ?? 0;

            for (int i = 0; i < count; i++)
            {
                if (string.IsNullOrWhiteSpace(MedicineName![i])) continue;

                _context.Add(new PrescriptionMedicine
                {
                    PrescriptionId = prescription.PrescriptionId,
                    MedicineName = MedicineName[i].Trim(),
                    Dosage = (Dosage != null && i < Dosage.Length ? Dosage[i] : "") ?? "",
                    Duration = Duration != null && i < Duration.Length ? Duration[i] : null,
                    Frequency = Frequency != null && i < Frequency.Length ? Frequency[i] : null
                });
            }

            await _context.SaveChangesAsync();

            appointment.Status = "Completed";
            _context.Update(appointment);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Prescription saved and the appointment marked complete.";
            return RedirectToAction("Index", "DoctorDashboard");
        }
    }
}
