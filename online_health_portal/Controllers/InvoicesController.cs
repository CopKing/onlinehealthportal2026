using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using online_health_portal.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace online_health_portal.Controllers
{
    /// <summary>
    /// Billing. Invoices are created automatically when an appointment is booked
    /// (see AppointmentsController.Create) — nothing here issues them by hand.
    /// </summary>
    public class InvoicesController : Controller
    {
        private readonly OnlineHealthPortalContext _context;

        public InvoicesController(OnlineHealthPortalContext context)
        {
            _context = context;
        }

        private bool IsLoggedIn() => HttpContext.Session.GetInt32("UserId") != null;
        private string Role() => HttpContext.Session.GetString("UserRole") ?? "";

        /// <summary>
        /// Everything a given user is allowed to see. Scoping lives in one place so
        /// no action can accidentally leak another patient's billing.
        /// </summary>
        private async Task<IQueryable<Invoice>?> ScopedAsync()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return null;

            var q = _context.Invoices
                .Include(i => i.Patient)
                .Include(i => i.Appointment)
                    .ThenInclude(a => a!.Doctor)
                .AsQueryable();

            var role = Role();

            if (role == "ADMIN") return q;

            if (role == "DOCTOR")
            {
                var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId.Value);
                if (doctor == null) return q.Where(i => false);
                return q.Where(i => i.Appointment != null && i.Appointment.DoctorId == doctor.DoctorId);
            }

            var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId.Value);
            if (patient == null) return q.Where(i => false);
            return q.Where(i => i.PatientId == patient.PatientId);
        }

        // GET: /Invoices?status=Unpaid
        public async Task<IActionResult> Index(string? status)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var scoped = await ScopedAsync();
            if (scoped == null) return RedirectToAction("Login", "Account");

            var all = await scoped.OrderByDescending(i => i.InvoiceId).ToListAsync();

            // Totals are computed from everything in scope, not from the filtered
            // view — otherwise "Outstanding" would change when you click a filter.
            ViewBag.TotalOutstanding = all
                .Where(i => !i.IsPaid && !string.Equals(i.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                .Sum(i => i.TotalAmount ?? 0M);

            ViewBag.TotalPaid = all.Where(i => i.IsPaid).Sum(i => i.TotalAmount ?? 0M);
            ViewBag.CountAll = all.Count;
            ViewBag.CountUnpaid = all.Count(i => !i.IsPaid && !string.Equals(i.Status, "Cancelled", StringComparison.OrdinalIgnoreCase));
            ViewBag.CountPaid = all.Count(i => i.IsPaid);
            ViewBag.Status = status;
            ViewBag.Role = Role();

            var shown = string.IsNullOrWhiteSpace(status)
                ? all
                : all.Where(i => string.Equals(i.DisplayStatus, status, StringComparison.OrdinalIgnoreCase)).ToList();

            return View(shown);
        }

        // GET: /Invoices/Details/5
        public async Task<IActionResult> Details(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var scoped = await ScopedAsync();
            if (scoped == null) return RedirectToAction("Login", "Account");

            // Reading through the scoped query means a patient guessing another
            // invoice id gets a 404 rather than someone else's bill.
            var invoice = await scoped.FirstOrDefaultAsync(i => i.InvoiceId == id);
            if (invoice == null) return NotFound();

            ViewBag.Role = Role();
            return View(invoice);
        }

        // POST: patient settles their own invoice.
        // No card details are collected — this records that payment was made and how.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Pay(int id, string method)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var scoped = await ScopedAsync();
            if (scoped == null) return RedirectToAction("Login", "Account");

            var invoice = await scoped.FirstOrDefaultAsync(i => i.InvoiceId == id);
            if (invoice == null) return NotFound();

            if (invoice.IsPaid)
            {
                TempData["Error"] = "That invoice is already settled.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (string.Equals(invoice.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "A cancelled invoice can't be paid.";
                return RedirectToAction(nameof(Details), new { id });
            }

            invoice.Status = "Paid";
            _context.Update(invoice);
            await _context.SaveChangesAsync();

            TempData["Success"] = string.IsNullOrWhiteSpace(method)
                ? "Payment recorded. Thank you."
                : $"Payment recorded ({method}). Thank you.";

            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: admin front-desk actions
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(int id, string status)
        {
            if (Role() != "ADMIN") return Forbid();

            var allowed = new[] { "Unpaid", "Paid", "Cancelled", "Refunded" };
            if (!allowed.Contains(status))
            {
                TempData["Error"] = "That isn't a valid invoice status.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var invoice = await _context.Invoices.FirstOrDefaultAsync(i => i.InvoiceId == id);
            if (invoice == null) return NotFound();

            invoice.Status = status;
            _context.Update(invoice);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Invoice #{invoice.InvoiceId} marked {status}.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
