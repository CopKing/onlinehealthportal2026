using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using online_health_portal.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System;

namespace online_health_portal.Controllers
{
    public class ChatController : Controller
    {
        private readonly OnlineHealthPortalContext _context;

        public ChatController(OnlineHealthPortalContext context)
        {
            _context = context;
        }

        // GET: Chat/Index
        // Lists all conversations for the logged-in user
        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var appointments = _context.Appointments
                .Include(a => a.Patient)
                    .ThenInclude(p => p.User)
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.User)
                .Include(a => a.ChatMessages)
                .Where(a => a.ConsultationType == "Chat")
                .AsQueryable();

            if (userRole == "PATIENT")
            {
                var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId);
                if (patient != null)
                    appointments = appointments.Where(a => a.PatientId == patient.PatientId);
            }
            else if (userRole == "DOCTOR")
            {
                var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);
                if (doctor != null)
                    appointments = appointments.Where(a => a.DoctorId == doctor.DoctorId);
            }

            var list = await appointments.OrderByDescending(a => a.AppointmentDate).ToListAsync();

            return View(list);
        }

        // GET: Chat/Conversation/5 (Appointment ID)
        public async Task<IActionResult> Conversation(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                    .ThenInclude(p => p.User)
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.User)
                .Include(a => a.ChatMessages)
                    .ThenInclude(m => m.Sender)
                .FirstOrDefaultAsync(a => a.AppointmentId == id);

            if (appointment == null) return NotFound();

            // Security Check
            var userRole = HttpContext.Session.GetString("UserRole");
            bool isAuthorized = false;

            if (userRole == "PATIENT")
            {
                var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId);
                if (patient != null && appointment.PatientId == patient.PatientId)
                    isAuthorized = true;
            }
            else if (userRole == "DOCTOR")
            {
                var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);
                if (doctor != null && appointment.DoctorId == doctor.DoctorId)
                    isAuthorized = true;
            }
            else if (userRole == "ADMIN")
            {
                isAuthorized = true;
            }

            if (!isAuthorized) return Forbid();

            // NEW LOGIC: Mark messages as "SEEN/READ"
            // Find messages sent by the OTHER person that are currently unread
            if (appointment.ChatMessages != null && appointment.ChatMessages.Any())
            {
                var unreadMessages = appointment.ChatMessages
                    .Where(m => m.SenderId != userId.Value && !m.IsRead)
                    .ToList();

                if (unreadMessages.Any())
                {
                    foreach (var msg in unreadMessages)
                    {
                        msg.IsRead = true;
                    }
                    await _context.SaveChangesAsync();
                }
            }

            return View(appointment);
        }

        // POST: Chat/Send
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(int appointmentId, string messageText)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue || string.IsNullOrWhiteSpace(messageText))
                return RedirectToAction("Conversation", new { id = appointmentId });

            var message = new ChatMessage
            {
                AppointmentId = appointmentId,
                SenderId = userId.Value,
                MessageText = messageText,
                Timestamp = DateTime.Now,
                IsRead = false // Default is false when sending
            };

            _context.Add(message);
            await _context.SaveChangesAsync();

            return RedirectToAction("Conversation", new { id = appointmentId });
        }
    }
}