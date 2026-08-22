using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using online_health_portal.Models;
using System;
using System.Threading.Tasks;

namespace online_health_portal.Controllers
{
    public class AccountController : Controller
    {
        private readonly OnlineHealthPortalContext _context;

        public AccountController(OnlineHealthPortalContext context)
        {
            _context = context;
        }

        // GET: Login Page
        public IActionResult Login()
        {
            return View();
        }

        // POST: Login Logic
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email && u.PasswordHash == password);

            if (user != null)
            {
                if (user.Status == "PENDING")
                {
                    ViewBag.Error = "Your account is pending approval by an Administrator.";
                    return View();
                }

                // Storing Session Data
                HttpContext.Session.SetString("UserEmail", user.Email);
                HttpContext.Session.SetString("UserRole", user.Role);
                HttpContext.Session.SetInt32("UserId", user.UserId);

                if (user.Role == "ADMIN")
                {
                    return RedirectToAction("Index", "Admin");
                }
                else if (user.Role == "DOCTOR")
                {
                    return RedirectToAction("Index", "DoctorDashboard");
                }
                else
                {
                    // FIX: Redirect Patient to PatientDashboard instead of Home
                    return RedirectToAction("Index", "PatientDashboard");
                }
            }

            ViewBag.Error = "Invalid Email or Password";
            return View();
        }

        // GET: Register Page
        public IActionResult Register()
        {
            return View();
        }

        // POST: Register Logic
        [HttpPost]
        public async Task<IActionResult> Register(string email, string password, string confirmPassword, string role, string firstName, string lastName, string gender)
        {
            if (password != confirmPassword)
            {
                ViewBag.Error = "Passwords do not match.";
                return View();
            }

            if (await _context.Users.AnyAsync(u => u.Email == email))
            {
                ViewBag.Error = "Email already registered.";
                return View();
            }

            var user = new User
            {
                Email = email,
                PasswordHash = password,
                Role = role ?? "PATIENT",
                Status = "PENDING",
                CreatedAt = DateTime.Now,
                FirstName = firstName,
                LastName = lastName,
                Gender = gender
            };

            _context.Add(user);
            await _context.SaveChangesAsync();

            ViewBag.Success = "Registration successful! Please wait for an Administrator to approve your account.";
            return View();
        }

        // GET: Profile Page
        public async Task<IActionResult> Profile()
        {
            int? userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null) return RedirectToAction("Login");

            string role = HttpContext.Session.GetString("UserRole");

            if (role == "DOCTOR")
            {
                var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId.Value);
                if (doctor == null) return NotFound();
                return View("DoctorProfile", doctor);
            }
            else if (role == "ADMIN")
            {
                var user = await _context.Users.FindAsync(userId.Value);
                if (user == null) return NotFound();
                return View("AdminProfile", user);
            }
            else // PATIENT
            {
                var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId.Value);
                if (patient == null) return NotFound();
                return View("PatientProfile", patient);
            }
        }

        // POST: Update Patient Profile
        [HttpPost]
        public async Task<IActionResult> UpdatePatient(Patient model)
        {
            var patient = await _context.Patients.FindAsync(model.PatientId);
            if (patient == null) return NotFound();

            patient.Phone = model.Phone;
            patient.Dob = model.Dob;
            patient.Address = model.Address;
            patient.BloodGroup = model.BloodGroup;
            patient.InsuranceProvider = model.InsuranceProvider;
            patient.InsurancePolicyNo = model.InsurancePolicyNo;

            _context.Update(patient);
            await _context.SaveChangesAsync();

            ViewBag.Success = "Profile updated successfully!";
            return View("PatientProfile", patient);
        }

        // POST: Update Doctor Profile
        [HttpPost]
        public async Task<IActionResult> UpdateDoctor(Doctor model)
        {
            var doctor = await _context.Doctors.FindAsync(model.DoctorId);
            if (doctor == null) return NotFound();

            doctor.Phone = model.Phone;
            doctor.Bio = model.Bio;
            doctor.Location = model.Location;
            doctor.LanguagesSpoken = model.LanguagesSpoken;
            doctor.ConsultationFee = model.ConsultationFee;
            doctor.Specialization = model.Specialization;
            doctor.Qualification = model.Qualification;

            _context.Update(doctor);
            await _context.SaveChangesAsync();

            ViewBag.Success = "Profile updated successfully!";
            return View("DoctorProfile", doctor);
        }

        // Logout
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        // POST: Update Admin Profile
        [HttpPost]
        public async Task<IActionResult> UpdateAdmin(User model)
        {
            var user = await _context.Users.FindAsync(model.UserId);
            if (user == null) return NotFound();

            user.FirstName = model.FirstName;
            user.LastName = model.LastName;
            user.Phone = model.Phone;
            user.Gender = model.Gender;

            _context.Update(user);
            await _context.SaveChangesAsync();

            ViewBag.Success = "Profile updated successfully!";
            return View("AdminProfile", user);
        }
    }
}
