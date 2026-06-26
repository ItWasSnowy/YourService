using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YourService.Data;
using YourService.Models;
using YourService.ViewModels;

namespace YourService.Controllers
{
    public class MasterController : Controller
    {
        private readonly ApplicationDbContext _db;

        public MasterController(ApplicationDbContext db) => _db = db;

        private IActionResult? RequireMaster()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var roleInt = HttpContext.Session.GetInt32("UserRole");
            if (userId == null || roleInt == null || (Role)roleInt.Value != Role.Master)
                return RedirectToAction("Login", "Account");
            return null;
        }

        private async Task<Master?> GetCurrentMasterAsync()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return null;
            return await _db.Masters.FirstOrDefaultAsync(m => m.UserId == userId.Value);
        }

        public async Task<IActionResult> Orders()
        {
            var check = RequireMaster();
            if (check != null) return check;

            var master = await GetCurrentMasterAsync();
            if (master == null) return RedirectToAction("Login", "Account");

            var orders = await _db.RepairOrders
                .Include(r => r.Client).ThenInclude(c => c.User)
                .Where(r => r.MasterId == master.Id)
                .OrderByDescending(r => r.UpdatedAt)
                .ToListAsync();

            return View(orders);
        }

        public async Task<IActionResult> Details(int id)
        {
            var check = RequireMaster();
            if (check != null) return check;

            var master = await GetCurrentMasterAsync();
            if (master == null) return RedirectToAction("Login", "Account");

            var order = await _db.RepairOrders
                .Include(r => r.Client).ThenInclude(c => c.User)
                .Include(r => r.Master).ThenInclude(m => m!.User)
                .Include(r => r.WorkEntries)
                .FirstOrDefaultAsync(r => r.Id == id && r.MasterId == master.Id);

            if (order == null) return NotFound();

            ViewBag.WorkModel = new WorkEntryViewModel { RepairOrderId = id };
            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(int id, RepairStatus status)
        {
            var check = RequireMaster();
            if (check != null) return check;

            var master = await GetCurrentMasterAsync();
            if (master == null) return RedirectToAction("Login", "Account");

            var order = await _db.RepairOrders
                .FirstOrDefaultAsync(r => r.Id == id && r.MasterId == master.Id);
            if (order == null) return NotFound();

            order.Status = status;
            order.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Статус заказа обновлён";
            return RedirectToAction("Details", new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddWork(WorkEntryViewModel model)
        {
            var check = RequireMaster();
            if (check != null) return check;

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Проверьте введённые данные";
                return RedirectToAction("Details", new { id = model.RepairOrderId });
            }

            var master = await GetCurrentMasterAsync();
            if (master == null) return RedirectToAction("Login", "Account");

            var order = await _db.RepairOrders
                .FirstOrDefaultAsync(r => r.Id == model.RepairOrderId && r.MasterId == master.Id);
            if (order == null) return NotFound();

            _db.WorkEntries.Add(new WorkEntry
            {
                RepairOrderId = model.RepairOrderId,
                Description = model.Description,
                Price = model.Price,
                CreatedAt = DateTime.Now
            });
            order.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Работа успешно добавлена";
            return RedirectToAction("Details", new { id = model.RepairOrderId });
        }
    }
}
