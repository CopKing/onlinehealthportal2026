using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using online_health_portal.Models;
using System.IO;
using Microsoft.AspNetCore.Hosting;

namespace online_health_portal.Controllers
{
    public class AppointmentsController : Controller
    {
        private readonly OnlineHealthPortalContext _context;
        private readonly IWebHostEnvironment _hostEnvironment;

        public AppointmentsController(OnlineHealthPortalContext context, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
        }

        // ══════════════════════════════════════════════════════════════════
        //  SCHEDULING RULES
        //  Slot generation lives in Services/Availability so the booking page and
        //  the home page can never disagree about what's free.
        // ══════════════════════════════════════════════════════════════════
        public const int SlotMinutes = online_health_portal.Services.Availability.SlotMinutes;
        public const decimal TaxRate = 0.05M;   // 5% — used when generating invoices
        private const int BookableDaysAhead = 30;

        private bool IsUserLoggedIn() => HttpContext.Session.GetString("UserEmail") != null;

        private Task<List<TimeOnly>> GetFreeSlotsAsync(int doctorId, DateOnly date)
            => online_health_portal.Services.Availability.FreeSlotsAsync(_context, doctorId, date);

        // GET: Appointments
        public async Task<IActionResult> Index()
        {
            if (!IsUserLoggedIn()) return RedirectToAction("Login", "Account");

            var userRole = HttpContext.Session.GetString("UserRole");
            var userId = HttpContext.Session.GetInt32("UserId");
            var userEmail = HttpContext.Session.GetString("UserEmail");

            // Rebuild UserId from the email if the session lost it
            if (!userId.HasValue && !string.IsNullOrEmpty(userEmail))
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
                if (user != null)
                {
                    userId = user.UserId;
                    HttpContext.Session.SetInt32("UserId", user.UserId);
                }
            }

            var appointments = _context.Appointments
                .Include(a => a.Doctor)
                .Include(a => a.Patient)
                .Include(a => a.MedicalRecords)
                    .ThenInclude(m => m.Prescriptions)
                .AsQueryable();

            if (userRole == "PATIENT")
            {
                if (userId.HasValue)
                {
                    var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId);
                    if (patient != null)
                    {
                        appointments = appointments.Where(a => a.PatientId == patient.PatientId);
                    }
                    else
                    {
                        return Content("Error: Your user account is not linked to a Patient profile. Contact Admin.");
                    }
                }
                else
                {
                    appointments = appointments.Where(a => false);
                }
            }
            else if (userRole == "DOCTOR")
            {
                if (userId.HasValue)
                {
                    var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);
                    if (doctor != null)
                    {
                        appointments = appointments.Where(a => a.DoctorId == doctor.DoctorId);
                    }
                    else
                    {
                        return Content("Error: Your user account is not linked to a Doctor profile. Contact Admin.");
                    }
                }
                else
                {
                    appointments = appointments.Where(a => false);
                }
            }

            return View(await appointments.OrderByDescending(a => a.AppointmentDate).ToListAsync());
        }

        // GET: Appointments/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (!IsUserLoggedIn()) return RedirectToAction("Login", "Account");
            if (id == null) return NotFound();

            var appointment = await _context.Appointments
                .Include(a => a.Doctor)
                .Include(a => a.Patient)
                .FirstOrDefaultAsync(m => m.AppointmentId == id);

            if (appointment == null) return NotFound();

            return View(appointment);
        }

        // ══════════════════════════════════════════════════════════════════
        //  JSON: free slots for the picker
        // ══════════════════════════════════════════════════════════════════
        [HttpGet]
        public async Task<IActionResult> Slots(int doctorId, string date)
        {
            if (!IsUserLoggedIn()) return Unauthorized();

            if (!DateOnly.TryParse(date, out var parsed))
            {
                return Json(new { ok = false, reason = "bad-date", slots = Array.Empty<string>() });
            }

            var today = DateOnly.FromDateTime(DateTime.Now);
            if (parsed < today)
            {
                return Json(new { ok = false, reason = "past", slots = Array.Empty<string>() });
            }

            var worksThatDay = await _context.DoctorSchedules
                .AnyAsync(s => s.DoctorId == doctorId && s.AvailableDay == parsed.DayOfWeek.ToString());

            var free = await GetFreeSlotsAsync(doctorId, parsed);

            return Json(new
            {
                ok = true,
                worksThatDay,                       // lets the view say "doesn't work Sundays" vs "fully booked"
                day = parsed.DayOfWeek.ToString(),
                slots = free.Select(t => t.ToString("HH\\:mm")).ToArray()
            });
        }

        // GET: Appointments/Create
        public async Task<IActionResult> Create(int? doctorId)
        {
            if (!IsUserLoggedIn()) return RedirectToAction("Login", "Account");

            var userRole = HttpContext.Session.GetString("UserRole");
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userRole == "PATIENT")
            {
                var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId);
                if (patient != null)
                {
                    ViewData["PatientId"] = new SelectList(new[] { patient }, "PatientId", "FirstName", patient.PatientId);
                    ViewBag.IsPatient = true;
                }
            }
            else
            {
                ViewData["PatientId"] = new SelectList(_context.Patients, "PatientId", "FirstName");
            }

            // Only offer doctors who have declared hours — booking with someone who
            // has none would show an empty slot list with no explanation.
            var bookable = await _context.Doctors
                .Where(d => _context.DoctorSchedules.Any(s => s.DoctorId == d.DoctorId))
                .OrderBy(d => d.FirstName)
                .ToListAsync();

            ViewBag.BookableDoctors = bookable;
            ViewBag.SlotMinutes = SlotMinutes;
            ViewBag.MaxDate = DateOnly.FromDateTime(DateTime.Now).AddDays(BookableDaysAhead).ToString("yyyy-MM-dd");
            ViewBag.MinDate = DateOnly.FromDateTime(DateTime.Now).ToString("yyyy-MM-dd");

            if (doctorId.HasValue)
            {
                ViewBag.PreSelectedDoctorId = doctorId.Value;
                var doc = await _context.Doctors.FirstOrDefaultAsync(d => d.DoctorId == doctorId.Value);
                ViewBag.PreSelectedDoctor = doc;

                if (doc != null && !bookable.Any(b => b.DoctorId == doc.DoctorId))
                {
                    ViewBag.DoctorHasNoHours = true;
                }
            }

            return View();
        }

        // POST: Appointments/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("AppointmentId,PatientId,DoctorId,AppointmentDate,StartTime,ConsultationType,Status,MeetingLink,IsFollowUp")] Appointment appointment,
            IFormFile? medicalFile)
        {
            if (!IsUserLoggedIn()) return RedirectToAction("Login", "Account");

            var userRole = HttpContext.Session.GetString("UserRole");
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userRole == "PATIENT")
            {
                var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId);
                if (patient != null)
                {
                    appointment.PatientId = patient.PatientId;
                }
                else
                {
                    ModelState.AddModelError("", "Patient profile not found.");
                }
            }

            // ── Availability is enforced here, not just hidden in the UI. ──
            // Anyone can POST a time that was never offered; the slot list is a
            // convenience, this is the actual rule.
            // The casts make this compile whether the model declares these
            // properties as nullable or not.
            var chosenTime = (TimeOnly?)appointment.StartTime;
            var chosenDoctor = (int?)appointment.DoctorId;

            if (chosenDoctor.HasValue && chosenDoctor.Value > 0 && chosenTime.HasValue)
            {
                var doctorId = chosenDoctor.Value;
                var dayName = appointment.AppointmentDate.DayOfWeek.ToString();

                var free = await GetFreeSlotsAsync(doctorId, appointment.AppointmentDate);

                if (!free.Contains(chosenTime.Value))
                {
                    var worksThatDay = await _context.DoctorSchedules.AnyAsync(
                        s => s.DoctorId == doctorId && s.AvailableDay == dayName);

                    ModelState.AddModelError("StartTime", worksThatDay
                        ? "That time was taken while you were booking. Please pick another slot."
                        : "This doctor doesn't work on that day. Please choose a different date.");
                }
            }
            else if (!chosenDoctor.HasValue || chosenDoctor.Value <= 0)
            {
                ModelState.AddModelError("DoctorId", "Please choose a doctor.");
            }
            else
            {
                ModelState.AddModelError("StartTime", "Please choose an available time slot.");
            }

            if (ModelState.IsValid)
            {
                if (string.IsNullOrEmpty(appointment.Status))
                {
                    appointment.Status = "Scheduled";
                }

                _context.Add(appointment);
                await _context.SaveChangesAsync();   // need the ID for the meeting link

                var randomString = Guid.NewGuid().ToString("n").Substring(0, 8);
                appointment.MeetingLink = $"https://meet.jit.si/HealthConnect_{appointment.AppointmentId}_{randomString}";
                _context.Update(appointment);

                // ── Invoice ──
                // Fee is copied, never referenced: if the doctor changes their price
                // next month this bill must still say what the patient agreed to.
                var billDoctorId = chosenDoctor ?? 0;
                var doctor = await _context.Doctors
                    .FirstOrDefaultAsync(d => d.DoctorId == billDoctorId);

                var fee = doctor?.ConsultationFee ?? 0M;
                var tax = Math.Round(fee * TaxRate, 2);

                _context.Add(new Invoice
                {
                    AppointmentId = appointment.AppointmentId,
                    PatientId = appointment.PatientId,
                    Amount = fee,
                    Tax = tax,
                    TotalAmount = fee + tax,
                    Status = "Unpaid",
                    GeneratedAt = DateTime.Now
                });

                if (medicalFile != null && medicalFile.Length > 0)
                {
                    string uploadsFolder = Path.Combine(_hostEnvironment.WebRootPath, "uploads");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + medicalFile.FileName;
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await medicalFile.CopyToAsync(fileStream);
                    }

                    _context.Add(new PatientDocument
                    {
                        PatientId = appointment.PatientId,
                        FileName = medicalFile.FileName,
                        FilePath = "/uploads/" + uniqueFileName,
                        UploadedAt = DateTime.Now
                    });
                }

                await _context.SaveChangesAsync();

                TempData["Success"] = "Appointment booked. An invoice has been added to your billing page.";
                return RedirectToAction(nameof(Index));
            }

            // Rebuild everything the picker needs before redisplaying
            var bookable = await _context.Doctors
                .Where(d => _context.DoctorSchedules.Any(s => s.DoctorId == d.DoctorId))
                .OrderBy(d => d.FirstName)
                .ToListAsync();

            ViewBag.BookableDoctors = bookable;
            ViewBag.SlotMinutes = SlotMinutes;
            ViewBag.MinDate = DateOnly.FromDateTime(DateTime.Now).ToString("yyyy-MM-dd");
            ViewBag.MaxDate = DateOnly.FromDateTime(DateTime.Now).AddDays(BookableDaysAhead).ToString("yyyy-MM-dd");
            ViewBag.PreSelectedDoctorId = appointment.DoctorId;

            if (userRole != "PATIENT")
            {
                ViewData["PatientId"] = new SelectList(_context.Patients, "PatientId", "FirstName", appointment.PatientId);
            }
            else
            {
                ViewBag.IsPatient = true;
            }

            return View(appointment);
        }

        // GET: Appointments/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (!IsUserLoggedIn()) return RedirectToAction("Login", "Account");
            if (id == null) return NotFound();

            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null) return NotFound();

            ViewData["PatientId"] = new SelectList(_context.Patients, "PatientId", "FirstName", appointment.PatientId);
            ViewData["DoctorId"] = new SelectList(_context.Doctors, "DoctorId", "FirstName", appointment.DoctorId);
            return View(appointment);
        }

        // POST: Appointments/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("AppointmentId,PatientId,DoctorId,AppointmentDate,StartTime,ConsultationType,Status,MeetingLink,IsFollowUp")] Appointment appointment)
        {
            if (!IsUserLoggedIn()) return RedirectToAction("Login", "Account");
            if (id != appointment.AppointmentId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(appointment);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AppointmentExists(appointment.AppointmentId)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["PatientId"] = new SelectList(_context.Patients, "PatientId", "FirstName", appointment.PatientId);
            ViewData["DoctorId"] = new SelectList(_context.Doctors, "DoctorId", "FirstName", appointment.DoctorId);
            return View(appointment);
        }

        // GET: Appointments/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (!IsUserLoggedIn()) return RedirectToAction("Login", "Account");
            if (id == null) return NotFound();

            var appointment = await _context.Appointments
                .Include(a => a.Doctor)
                .Include(a => a.Patient)
                .FirstOrDefaultAsync(m => m.AppointmentId == id);
            if (appointment == null) return NotFound();

            return View(appointment);
        }

        // POST: Appointments/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!IsUserLoggedIn()) return RedirectToAction("Login", "Account");
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment != null) _context.Appointments.Remove(appointment);

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool AppointmentExists(int id) => _context.Appointments.Any(e => e.AppointmentId == id);
    }
}
