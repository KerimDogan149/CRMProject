using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CRMProject.Repositories;
using CRMProject.Models;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace CRMProject.Controllers
{
    [Authorize]
    public class ActivityLogController : Controller
    {
        private readonly IRepository<UserActivityLog> _activityLogRepository;

        public ActivityLogController(IRepository<UserActivityLog> activityLogRepository)
        {
            _activityLogRepository = activityLogRepository;
        }

        public async Task<IActionResult> Index()
        {
            var logs = await _activityLogRepository.GetQueryable()
                .Include(l => l.AppUser)
                .Where(l => l.AppUser.Role == null || l.AppUser.Role != "Admin")
                .OrderByDescending(l => l.Timestamp)
                .Take(200)
                .ToListAsync();

            return View(logs);
        }
    }
}
