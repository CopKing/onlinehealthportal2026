using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using online_health_portal.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System.IO;
using System;

namespace online_health_portal.Controllers
{
    public class PatientDocumentsController : Controller
    {
        private readonly OnlineHealthPortalContext _context;
        private readonly IWebHostEnvironment _hostEnvironment;

        public PatientDocumentsController(OnlineHealthPortalContext context, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
        }

        // GET: List Documents
        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId);
            if (patient == null) return NotFound();

            var documents = await _context.PatientDocuments
                .Where(d => d.PatientId == patient.PatientId)
                .OrderByDescending(d => d.UploadedAt)
                .ToListAsync();

            return View(documents);
        }

        // GET: Upload Form
        public IActionResult Upload()
        {
            return View();
        }

        // POST: Upload File
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(IFormFile file, string fileName)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId);

            if (patient == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (file == null || file.Length == 0)
            {
                ViewBag.Error = "Please select a valid file.";
                return View();
            }

            // 1. Save File to wwwroot/uploads
            string uploadsFolder = Path.Combine(_hostEnvironment.WebRootPath, "uploads");

            // Create folder if it doesn't exist
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            // Create unique filename
            string uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
            string filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            // 2. Save Record to Database
            var document = new PatientDocument
            {
                PatientId = patient.PatientId,
                FileName = fileName ?? file.FileName, // Use provided name or file name
                FilePath = "/uploads/" + uniqueFileName, // Virtual path for web access
                UploadedAt = DateTime.Now
            };

            _context.Add(document);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // GET: Delete Confirmation
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var document = await _context.PatientDocuments
                .FirstOrDefaultAsync(d => d.DocumentId == id);

            if (document == null) return NotFound();

            return View(document);
        }

        // POST: Delete Confirmed
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var document = await _context.PatientDocuments.FindAsync(id);

            if (document != null)
            {
                // Delete file from server
                var filePath = Path.Combine(_hostEnvironment.WebRootPath, "uploads", Path.GetFileName(document.FilePath));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }

                _context.PatientDocuments.Remove(document);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: View Patient Files (For Doctors)
        public async Task<IActionResult> PatientFiles(int patientId)
        {
            // 1. Security Check: Is user a Doctor?
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "DOCTOR") return RedirectToAction("Login", "Account");

            var userId = HttpContext.Session.GetInt32("UserId");
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null) return NotFound();

            // 2. RELATIONSHIP CHECK: Does this doctor have an appointment with this patient?
            bool hasRelationship = await _context.Appointments
                .AnyAsync(a => a.DoctorId == doctor.DoctorId && a.PatientId == patientId);

            if (!hasRelationship)
            {
                // If no appointment exists, deny access
                return View("AccessDenied");
            }

            // 3. Load documents only if check passes
            var documents = await _context.PatientDocuments
                .Where(d => d.PatientId == patientId)
                .OrderByDescending(d => d.UploadedAt)
                .ToListAsync();

            var patient = await _context.Patients.FindAsync(patientId);
            ViewBag.PatientName = patient != null ? $"{patient.FirstName} {patient.LastName}" : "Patient";
            ViewBag.IsDoctor = true;

            return View("Index", documents);
        }
    }
}