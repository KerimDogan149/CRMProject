using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CRMProject.Data;
using CRMProject.Models;
using System.Security.Claims;
using System;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.AspNetCore.Authorization;

namespace CRMProject.Controllers
{
    [Authorize]
    public class UserTimeController : Controller
    {
        private readonly AppDbContext _context;

        public UserTimeController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> Heartbeat()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var role = User.FindFirstValue(ClaimTypes.Role);
            
            // Sadece Worker'ları takip edelim (veya Adminleri de edebiliriz, ama isteğe bağlı)
            // if (role != "Worker") return Ok(new { success = true, ignored = true });
            
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var today = DateTime.Today;
            var session = await _context.UserSessions
                .Where(s => s.AppUserId == userId && s.SessionStart >= today)
                .OrderByDescending(s => s.LastPingTime)
                .FirstOrDefaultAsync();

            var now = DateTime.Now;

            // Eğer 5 dakikadan fazla sessizlik varsa veya ilk oturumsa, yeni oturum başlat
            if (session == null || (now - session.LastPingTime).TotalMinutes > 5)
            {
                session = new UserSession
                {
                    AppUserId = userId,
                    SessionStart = now,
                    LastPingTime = now
                };
                _context.UserSessions.Add(session);
            }
            else
            {
                // Mevcut oturumu güncelle
                session.LastPingTime = now;
                _context.UserSessions.Update(session);
            }

            await _context.SaveChangesAsync();

            return Ok(new { success = true });
        }

        public async Task<IActionResult> Timesheet(DateTime? dateFilter = null, string workerId = null)
        {
            var userRole = User.FindFirstValue(ClaimTypes.Role);
            if (userRole != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var selectedDate = dateFilter ?? DateTime.Today;

            var workersQuery = _context.AppUsers.Where(u => u.Role == "Worker");
            if (!string.IsNullOrEmpty(workerId))
            {
                workersQuery = workersQuery.Where(u => u.Id == workerId);
            }
            var workers = await workersQuery.ToListAsync();
            
            // Ayrıca dropdown için tüm workerları ViewBag'e atalım
            var allWorkers = await _context.AppUsers.Where(u => u.Role == "Worker").OrderBy(u => u.FirstName).ToListAsync();
            
            var startOfDay = selectedDate.Date;
            var endOfDay = startOfDay.AddDays(1).AddTicks(-1);

            var sessions = await _context.UserSessions
                .Include(s => s.AppUser)
                .Where(s => s.SessionStart >= startOfDay && s.SessionStart <= endOfDay)
                .ToListAsync();

            ViewBag.SelectedDate = selectedDate;
            ViewBag.Workers = workers;
            ViewBag.Sessions = sessions;
            ViewBag.AllWorkers = allWorkers;
            ViewBag.SelectedWorkerId = workerId;

            return View();
        }
    }
}
