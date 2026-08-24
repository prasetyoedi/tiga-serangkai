using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using tiga.Services;
using System.Threading.Tasks;

namespace tiga.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly IBookingService _bookingService;

        public DashboardController(IBookingService bookingService)
        {
            _bookingService = bookingService;
        }

        public async Task<IActionResult> Index()
        {
            var summary = await _bookingService.GetDashboardSummaryAsync();
            return View(summary);
        }
    }
}