using Microsoft.EntityFrameworkCore;
using tiga.Data;
using tiga.Models;
using tiga.Models.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace tiga.Services
{
    public class BookingService : IBookingService
    {
        private readonly ApplicationDbContext _context;

        public BookingService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> IsRoomAvailableAsync(int roomId, DateTime start, DateTime end, int? excludeBookingId = null)
        {
            var query = _context.Bookings
                .Where(b => b.RoomId == roomId && b.Status != BookingStatus.Rejected && b.Status != BookingStatus.Cancelled);

            if (excludeBookingId.HasValue)
                query = query.Where(b => b.BookingId != excludeBookingId.Value);

            // Overlap check: existing booking starts before end and ends after start
            return !await query.AnyAsync(b => b.StartTime < end && b.EndTime > start);
        }

        public async Task<Booking> CreateBookingAsync(Booking booking)
        {
            // Validate availability
            bool available = await IsRoomAvailableAsync(booking.RoomId, booking.StartTime, booking.EndTime);
            if (!available)
                throw new InvalidOperationException("Room is not available for the selected time slot.");

            booking.CreatedAt = DateTime.UtcNow;
            booking.Status = BookingStatus.Pending;
            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();
            return booking;
        }

        public async Task UpdateStatusAsync(int bookingId, BookingStatus status, string rejectionReason = null)
        {
            var booking = await _context.Bookings.FindAsync(bookingId);
            if (booking == null) throw new Exception("Booking not found");

            // If approving, ensure no collision (re-check)
            if (status == BookingStatus.Approved)
            {
                bool available = await IsRoomAvailableAsync(booking.RoomId, booking.StartTime, booking.EndTime, booking.BookingId);
                if (!available)
                    throw new InvalidOperationException("Cannot approve: room is now occupied by another booking.");
            }

            booking.Status = status;
            if (status == BookingStatus.Rejected)
                booking.RejectionReason = rejectionReason;
            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<Booking>> GetCalendarDataAsync(DateTime month, int? roomId = null, int? departmentId = null)
        {
            var query = _context.Bookings
                .Include(b => b.Room)
                .Include(b => b.User)
                .Include(b => b.Department)
                .Where(b => b.StartTime.Month == month.Month && b.StartTime.Year == month.Year);

            if (roomId.HasValue)
                query = query.Where(b => b.RoomId == roomId.Value);
            if (departmentId.HasValue)
                query = query.Where(b => b.DepartmentId == departmentId.Value);

            return await query.ToListAsync();
        }

        public async Task<DashboardSummary> GetDashboardSummaryAsync()
        {
            var now = DateTime.UtcNow;
            var startOfMonth = new DateTime(now.Year, now.Month, 1);
            var endOfMonth = startOfMonth.AddMonths(1);

            var bookings = await _context.Bookings
                .Include(b => b.Room)
                .Include(b => b.Department)
                .Where(b => b.StartTime >= startOfMonth && b.EndTime < endOfMonth && b.Status == BookingStatus.Approved)
                .ToListAsync();

            var summary = new DashboardSummary();
            summary.TotalBookings = bookings.Count;

            // Total usage hours
            summary.TotalUsageHours = bookings.Sum(b => (b.EndTime - b.StartTime).TotalHours);

            // Favorite room
            var roomGroups = bookings.GroupBy(b => b.Room.RoomName)
                .Select(g => new { RoomName = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count);
            summary.FavoriteRoom = roomGroups.FirstOrDefault()?.RoomName ?? "-";

            // Most active department
            var deptGroups = bookings.GroupBy(b => b.Department.DepartmentName)
                .Select(g => new { DeptName = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count);
            summary.MostActiveDepartment = deptGroups.FirstOrDefault()?.DeptName ?? "-";

            // Bookings by department for chart
            summary.BookingsByDepartment = deptGroups.ToDictionary(x => x.DeptName, x => x.Count);

            // Room statuses for today (real-time)
            var today = DateTime.UtcNow.Date;
            var rooms = await _context.Rooms.ToListAsync();
            summary.RoomStatuses = new List<RoomStatus>();
            foreach (var room in rooms)
            {
                var activeBooking = await _context.Bookings
                    .Where(b => b.RoomId == room.RoomId && b.Status == BookingStatus.Approved
                                && b.StartTime <= DateTime.UtcNow && b.EndTime >= DateTime.UtcNow)
                    .FirstOrDefaultAsync();
                var status = new RoomStatus
                {
                    RoomName = $"{room.RoomCode} ({room.RoomName})",
                    IsInUse = activeBooking != null,
                    CurrentBookingTime = activeBooking != null ? $"{activeBooking.StartTime:HH:mm}-{activeBooking.EndTime:HH:mm}" : ""
                };
                summary.RoomStatuses.Add(status);
            }

            return summary;
        }
    }
}