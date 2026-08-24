using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tiga.Data;
using tiga.Models;
using tiga.Models.Enums;
using tiga.Services;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace tiga.Controllers
{
    [Authorize]
    public class BookingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IBookingService _bookingService;

        public BookingsController(ApplicationDbContext context, IBookingService bookingService)
        {
            _context = context;
            _bookingService = bookingService;
        }

        // GET: /Bookings/Calendar?month=2025-01
        public async Task<IActionResult> Calendar(DateTime? month)
        {
            var targetMonth = month ?? DateTime.UtcNow;
            var bookings = await _bookingService.GetCalendarDataAsync(targetMonth);
            ViewBag.Month = targetMonth;
            ViewBag.Rooms = await _context.Rooms.ToListAsync();
            ViewBag.Departments = await _context.Departments.ToListAsync();
            return View(bookings);
        }

        // GET: /Bookings/Create
        public async Task<IActionResult> Create()
        {
            ViewBag.Rooms = await _context.Rooms.ToListAsync();
            ViewBag.Departments = await _context.Departments.ToListAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Booking booking)
        {
            if (ModelState.IsValid)
            {
                // Ensure DepartmentId is set if user is admin, else use user's department
                var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier).Value);
                var user = await _context.Users.FindAsync(userId);
                booking.UserId = userId;
                if (booking.DepartmentId == null)
                    booking.DepartmentId = user.DepartmentId;

                try
                {
                    var created = await _bookingService.CreateBookingAsync(booking);
                    TempData["Success"] = "Booking submitted for approval.";
                    return RedirectToAction(nameof(Calendar));
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            ViewBag.Rooms = await _context.Rooms.ToListAsync();
            ViewBag.Departments = await _context.Departments.ToListAsync();
            return View(booking);
        }

        // POST: /Bookings/Approve/{id}
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Approve(int id)
        {
            try
            {
                await _bookingService.UpdateStatusAsync(id, BookingStatus.Approved);
                TempData["Success"] = "Booking approved.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Calendar));
        }

        // POST: /Bookings/Reject
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Reject(int id, string reason)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(reason))
                {
                    TempData["Error"] = "Rejection reason is required.";
                    return RedirectToAction(nameof(Calendar));
                }
                await _bookingService.UpdateStatusAsync(id, BookingStatus.Rejected, reason);
                TempData["Success"] = "Booking rejected.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Calendar));
        }

        // POST: /Bookings/Cancel/{id} (for user's own booking)
        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier).Value);
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null || booking.UserId != userId)
            {
                TempData["Error"] = "You can only cancel your own bookings.";
                return RedirectToAction(nameof(Calendar));
            }
            if (booking.Status != BookingStatus.Pending)
            {
                TempData["Error"] = "Only pending bookings can be cancelled.";
                return RedirectToAction(nameof(Calendar));
            }
            booking.Status = BookingStatus.Cancelled;
            await _context.SaveChangesAsync();
            TempData["Success"] = "Booking cancelled.";
            return RedirectToAction(nameof(Calendar));
        }

        // GET: /Bookings/Details/{id} (modal content)
        public async Task<IActionResult> Details(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.Room)
                .Include(b => b.User)
                .Include(b => b.Department)
                .FirstOrDefaultAsync(b => b.BookingId == id);
            if (booking == null) return NotFound();
            return PartialView("_BookingDetails", booking);
        }
    }
}