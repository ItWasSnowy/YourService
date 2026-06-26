using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YourService.Data;
using YourService.Helpers;
using YourService.Models;
using YourService.ViewModels;

namespace YourService.Controllers
{
    public class ManagerController : Controller
    {
        private readonly ApplicationDbContext _db;

        public ManagerController(ApplicationDbContext db) => _db = db;

        private IActionResult? RequireManager()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var roleInt = HttpContext.Session.GetInt32("UserRole");
            if (userId == null || roleInt == null || (Role)roleInt.Value != Role.Manager)
                return RedirectToAction("Login", "Account");
            return null;
        }

        public async Task<IActionResult> Clients()
        {
            var check = RequireManager();
            if (check != null) return check;

            var clients = await _db.Clients
                .Include(c => c.User)
                .Include(c => c.RepairOrders)
                .Select(c => new ClientViewModel
                {
                    ClientId = c.Id,
                    FullName = c.User.FullName,
                    Email = c.User.Email,
                    Phone = c.Phone,
                    OrderCount = c.RepairOrders.Count
                })
                .ToListAsync();

            return View(clients);
        }

        public async Task<IActionResult> Orders(string? status = null)
        {
            var check = RequireManager();
            if (check != null) return check;

            var query = _db.RepairOrders
                .Include(r => r.Client).ThenInclude(c => c.User)
                .Include(r => r.Master).ThenInclude(m => m!.User)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status) && Enum.TryParse<RepairStatus>(status, out var st))
                query = query.Where(r => r.Status == st);

            var orders = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
            ViewBag.CurrentStatus = status;
            return View(orders);
        }

        public async Task<IActionResult> ExportOrdersReport()
        {
            var check = RequireManager();
            if (check != null) return check;

            var orders = await _db.RepairOrders
                .Include(r => r.Client).ThenInclude(c => c.User)
                .Include(r => r.Master).ThenInclude(m => m!.User)
                .Include(r => r.WorkEntries)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            var fileBytes = ExcelReportGenerator.GenerateOrdersReport(orders);
            var fileName = $"orders-report-{DateTime.Now:yyyyMMdd-HHmm}.xlsx";
            return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        public async Task<IActionResult> OrderDetails(int id)
        {
            var check = RequireManager();
            if (check != null) return check;

            var order = await _db.RepairOrders
                .Include(r => r.Client).ThenInclude(c => c.User)
                .Include(r => r.Master).ThenInclude(m => m!.User)
                .Include(r => r.WorkEntries)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (order == null) return NotFound();

            ViewBag.Masters = await _db.Masters.Include(m => m.User).ToListAsync();
            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignMaster(int orderId, int? masterId)
        {
            var check = RequireManager();
            if (check != null) return check;

            var order = await _db.RepairOrders.FindAsync(orderId);
            if (order == null) return NotFound();

            order.MasterId = masterId;
            order.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            TempData["Success"] = masterId.HasValue ? "Мастер назначен" : "Мастер откреплён";
            return RedirectToAction("OrderDetails", new { id = orderId });
        }

        public async Task<IActionResult> CreateOrder()
        {
            var check = RequireManager();
            if (check != null) return check;

            ViewBag.Clients = await _db.Clients.Include(c => c.User).ToListAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOrder(CreateOrderViewModel model)
        {
            var check = RequireManager();
            if (check != null) return check;

            if (!ModelState.IsValid)
            {
                ViewBag.Clients = await _db.Clients.Include(c => c.User).ToListAsync();
                return View(model);
            }

            var order = new RepairOrder
            {
                ClientId = model.ClientId,
                DeviceModel = model.DeviceModel,
                DeviceSerial = model.DeviceSerial,
                ProblemDescription = model.ProblemDescription,
                Status = RepairStatus.New,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };
            _db.RepairOrders.Add(order);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Заказ успешно создан";
            return RedirectToAction("OrderDetails", new { id = order.Id });
        }
    }
}
