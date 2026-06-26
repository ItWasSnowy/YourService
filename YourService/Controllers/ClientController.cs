using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YourService.Data;
using YourService.Helpers;
using YourService.Models;
using YourService.ViewModels;

namespace YourService.Controllers
{
    public class ClientController : Controller
    {
        private readonly ApplicationDbContext _db;

        public ClientController(ApplicationDbContext db) => _db = db;

        private IActionResult? RequireClient()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var roleInt = HttpContext.Session.GetInt32("UserRole");
            if (userId == null || roleInt == null || (Role)roleInt.Value != Role.Client)
                return RedirectToAction("Login", "Account");
            return null;
        }

        private async Task<Client?> GetCurrentClientAsync()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return null;
            return await _db.Clients.FirstOrDefaultAsync(c => c.UserId == userId.Value);
        }

        public async Task<IActionResult> Orders()
        {
            var check = RequireClient();
            if (check != null) return check;

            var client = await GetCurrentClientAsync();
            if (client == null) return RedirectToAction("Login", "Account");

            var orders = await _db.RepairOrders
                .Include(r => r.Master).ThenInclude(m => m!.User)
                .Where(r => r.ClientId == client.Id)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(orders);
        }

        public async Task<IActionResult> Details(int id)
        {
            var check = RequireClient();
            if (check != null) return check;

            var client = await GetCurrentClientAsync();
            if (client == null) return RedirectToAction("Login", "Account");

            var order = await _db.RepairOrders
                .Include(r => r.Client).ThenInclude(c => c.User)
                .Include(r => r.Master).ThenInclude(m => m!.User)
                .Include(r => r.WorkEntries)
                .FirstOrDefaultAsync(r => r.Id == id && r.ClientId == client.Id);

            if (order == null) return NotFound();

            return View(order);
        }

        public async Task<IActionResult> DownloadInvoice(int id)
        {
            var check = RequireClient();
            if (check != null) return check;

            var client = await GetCurrentClientAsync();
            if (client == null) return RedirectToAction("Login", "Account");

            var order = await _db.RepairOrders
                .Include(r => r.Client).ThenInclude(c => c.User)
                .Include(r => r.Master).ThenInclude(m => m!.User)
                .Include(r => r.WorkEntries)
                .FirstOrDefaultAsync(r => r.Id == id && r.ClientId == client.Id);

            if (order == null) return NotFound();

            if (order.Status != RepairStatus.Completed && order.Status != RepairStatus.Issued)
            {
                TempData["Error"] = "Счёт можно скачать только после завершения заказа";
                return RedirectToAction("Details", new { id });
            }

            var pdfBytes = PdfInvoiceGenerator.GenerateInvoice(order);
            return File(pdfBytes, "application/pdf", $"invoice-order-{order.Id}.pdf");
        }

        public async Task<IActionResult> CreateOrder()
        {
            var check = RequireClient();
            if (check != null) return check;

            var client = await GetCurrentClientAsync();
            if (client == null) return RedirectToAction("Login", "Account");

            return View(new CreateOrderViewModel { ClientId = client.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOrder(CreateOrderViewModel model)
        {
            var check = RequireClient();
            if (check != null) return check;

            var client = await GetCurrentClientAsync();
            if (client == null) return RedirectToAction("Login", "Account");

            model.ClientId = client.Id;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var order = new RepairOrder
            {
                ClientId = client.Id,
                DeviceModel = model.DeviceModel,
                DeviceSerial = model.DeviceSerial,
                ProblemDescription = model.ProblemDescription,
                Status = RepairStatus.New,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            _db.RepairOrders.Add(order);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Заявка отправлена руководителю";
            return RedirectToAction("Details", new { id = order.Id });
        }
    }
}
