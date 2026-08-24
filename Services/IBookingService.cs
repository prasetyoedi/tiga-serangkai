using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using tiga.Models;
using tiga.Models.Enums;

namespace tiga.Services
{
    public interface IBookingService
    {
        Task<bool> IsRoomAvailableAsync(int roomId, DateTime start, DateTime end, int? excludeBookingId = null);
        Task<Booking> CreateBookingAsync(Booking booking);
        Task UpdateStatusAsync(int bookingId, BookingStatus status, string rejectionReason = null);
        Task<IEnumerable<Booking>> GetCalendarDataAsync(DateTime month, int? roomId = null, int? departmentId = null);
        Task<DashboardSummary> GetDashboardSummaryAsync();
    }

    public class DashboardSummary
    {
        public int TotalBookings { get; set; }
        public double TotalUsageHours { get; set; }
        public string FavoriteRoom { get; set; }
        public string MostActiveDepartment { get; set; }
        public Dictionary<string, int> BookingsByDepartment { get; set; }
        public List<RoomStatus> RoomStatuses { get; set; }
    }

    public class RoomStatus
    {
        public string RoomName { get; set; }
        public bool IsInUse { get; set; }
        public string CurrentBookingTime { get; set; } // e.g., "09:00-11:00"
    }
}