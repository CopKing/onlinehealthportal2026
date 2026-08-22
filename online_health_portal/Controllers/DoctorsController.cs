using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http; // Required for Session
using online_health_portal.Models;

namespace online_health_portal.Controllers
{
    public class DoctorsController : Controller
    {
        private readonly OnlineHealthPortalContext _context;

        public DoctorsController(OnlineHealthPortalContext context)
        {
            _context = context;
        }

        // Helper: Check if logged in
        private bool IsUserLoggedIn()
        {
            return HttpContext.Session.GetString("UserEmail") != null;
        }

        // Helper: Check if Admin
        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("UserRole") == "ADMIN";
        }

        // GET: Doctors (Public Access)
        public async Task<IActionResult> Index(string searchString)
        {
            var doctors = from d in _context.Doctors select d;

            if (!String.IsNullOrEmpty(searchString))
            {
                doctors = doctors.Where(s => s.FirstName.Contains(searchString)
                                         || s.LastName.Contains(searchString)
                                         || s.Specialization.Contains(searchString)
                                         || s.Location.Contains(searchString));
            }

            ViewData["CurrentFilter"] = searchString;

            // --- ADD THIS LINE ---
            // Check if user is admin and pass it to the view
            ViewBag.IsAdmin = IsAdmin();
            // ---------------------

            return View(await doctors.ToListAsync());
        }

        // GET: Doctors/Create (Admin Only)
        public IActionResult Create()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            ViewData["UserId"] = new SelectList(_context.Users, "UserId", "Email");
            return View();
        }

        // POST: Doctors/Create (Admin Only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("DoctorId,UserId,FirstName,LastName,Specialization,Qualification,ExperienceYears,Phone,ConsultationFee,Bio,Rating,Location,LanguagesSpoken,ProfileImage")] Doctor doctor)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                _context.Add(doctor);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["UserId"] = new SelectList(_context.Users, "UserId", "Email", doctor.UserId);
            return View(doctor);
        }

        // GET: Doctors/Edit/5 (Admin Only)
        public async Task<IActionResult> Edit(int? id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");
            if (id == null) return NotFound();

            var doctor = await _context.Doctors.FindAsync(id);
            if (doctor == null) return NotFound();

            ViewData["UserId"] = new SelectList(_context.Users, "UserId", "Email", doctor.UserId);
            return View(doctor);
        }

        // POST: Doctors/Edit/5 (Admin Only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("DoctorId,UserId,FirstName,LastName,Specialization,Qualification,ExperienceYears,Phone,ConsultationFee,Bio,Rating,Location,LanguagesSpoken,ProfileImage")] Doctor doctor)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");
            if (id != doctor.DoctorId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(doctor);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!DoctorExists(doctor.DoctorId)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["UserId"] = new SelectList(_context.Users, "UserId", "Email", doctor.UserId);
            return View(doctor);
        }

        // GET: Doctors/Delete/5 (Admin Only)
        public async Task<IActionResult> Delete(int? id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");
            if (id == null) return NotFound();

            var doctor = await _context.Doctors.Include(d => d.User).FirstOrDefaultAsync(m => m.DoctorId == id);
            if (doctor == null) return NotFound();

            return View(doctor);
        }

        // POST: Doctors/Delete/5 (Admin Only)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var doctor = await _context.Doctors.FindAsync(id);
            if (doctor != null) _context.Doctors.Remove(doctor);

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: Doctors/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var doctor = await _context.Doctors
                .Include(d => d.Reviews)         // Load Reviews
                    .ThenInclude(r => r.Patient) // Load Patient names for reviews
                .FirstOrDefaultAsync(m => m.DoctorId == id);

            if (doctor == null) return NotFound();

            return View(doctor);
        }

        private bool DoctorExists(int id)
        {
            return _context.Doctors.Any(e => e.DoctorId == id);
        }
    }

}