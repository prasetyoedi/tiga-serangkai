using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using iTextSharp.text;
using iTextSharp.text.pdf;
using tiga.Data;
using tiga.Models;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace tiga.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReportsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> ExportExcel(DateTime? from, DateTime? to)
        {
            var start = from ?? DateTime.UtcNow.AddMonths(-1);
            var end = to ?? DateTime.UtcNow;

            var bookings = await _context.Bookings
                .Include(b => b.Room)
                .Include(b => b.User)
                .Include(b => b.Department)
                .Where(b => b.StartTime >= start && b.EndTime <= end)
                .ToListAsync();

            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("Bookings");
                worksheet.Cells["A1"].Value = "Booking ID";
                worksheet.Cells["B1"].Value = "Room";
                worksheet.Cells["C1"].Value = "User";
                worksheet.Cells["D1"].Value = "Department";
                worksheet.Cells["E1"].Value = "Start Time";
                worksheet.Cells["F1"].Value = "End Time";
                worksheet.Cells["G1"].Value = "Status";

                int row = 2;
                foreach (var b in bookings)
                {
                    worksheet.Cells[row, 1].Value = b.BookingId;
                    worksheet.Cells[row, 2].Value = b.Room?.RoomName;
                    worksheet.Cells[row, 3].Value = b.User?.FullName;
                    worksheet.Cells[row, 4].Value = b.Department?.DepartmentName;
                    worksheet.Cells[row, 5].Value = b.StartTime.ToString("yyyy-MM-dd HH:mm");
                    worksheet.Cells[row, 6].Value = b.EndTime.ToString("yyyy-MM-dd HH:mm");
                    worksheet.Cells[row, 7].Value = b.Status.ToString();
                    row++;
                }

                worksheet.Cells["A1:G1"].Style.Font.Bold = true;
                worksheet.Cells.AutoFitColumns();

                var stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;
                return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "BookingsReport.xlsx");
            }
        }

        public async Task<IActionResult> ExportPdf(DateTime? from, DateTime? to)
        {
            var start = from ?? DateTime.UtcNow.AddMonths(-1);
            var end = to ?? DateTime.UtcNow;

            var bookings = await _context.Bookings
                .Include(b => b.Room)
                .Include(b => b.User)
                .Include(b => b.Department)
                .Where(b => b.StartTime >= start && b.EndTime <= end)
                .ToListAsync();

            using (var stream = new MemoryStream())
            {
                Document document = new Document(PageSize.A4, 10, 10, 10, 10);
                PdfWriter.GetInstance(document, stream);
                document.Open();

                var title = new Paragraph("Room Booking Report");
                title.Alignment = Element.ALIGN_CENTER;
                document.Add(title);
                document.Add(new Paragraph($"Period: {start:yyyy-MM-dd} to {end:yyyy-MM-dd}"));
                document.Add(new Paragraph(" "));

                PdfPTable table = new PdfPTable(7);
                table.WidthPercentage = 100;
                table.AddCell("Booking ID");
                table.AddCell("Room");
                table.AddCell("User");
                table.AddCell("Department");
                table.AddCell("Start");
                table.AddCell("End");
                table.AddCell("Status");

                foreach (var b in bookings)
                {
                    table.AddCell(b.BookingId.ToString());
                    table.AddCell(b.Room?.RoomName ?? "-");
                    table.AddCell(b.User?.FullName ?? "-");
                    table.AddCell(b.Department?.DepartmentName ?? "-");
                    table.AddCell(b.StartTime.ToString("yyyy-MM-dd HH:mm"));
                    table.AddCell(b.EndTime.ToString("yyyy-MM-dd HH:mm"));
                    table.AddCell(b.Status.ToString());
                }

                document.Add(table);
                document.Close();

                return File(stream.ToArray(), "application/pdf", "BookingsReport.pdf");
            }
        }
    }
}