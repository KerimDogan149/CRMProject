using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CRMProject.Repositories;
using CRMProject.Models;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace CRMProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ActivityLogController : Controller
    {
        private readonly IRepository<UserActivityLog> _activityLogRepository;
        private readonly IRepository<AppUser> _userRepository;

        public ActivityLogController(IRepository<UserActivityLog> activityLogRepository, IRepository<AppUser> userRepository)
        {
            _activityLogRepository = activityLogRepository;
            _userRepository = userRepository;
        }

        public async Task<IActionResult> Index(int page = 1, string userFilter = null, string actionTypeFilter = null, DateTime? startDateFilter = null, DateTime? endDateFilter = null, int? recordIdFilter = null)
        {
            int pageSize = 25;
            
            var query = _activityLogRepository.GetQueryable()
                .Include(l => l.AppUser)
                .Where(l => l.AppUser.Role == null || l.AppUser.Role != "Admin");

            if (!string.IsNullOrEmpty(userFilter))
            {
                query = query.Where(l => l.AppUserId == userFilter);
            }

            if (!string.IsNullOrEmpty(actionTypeFilter))
            {
                query = query.Where(l => l.ActionType == actionTypeFilter);
            }

            if (recordIdFilter.HasValue)
            {
                var idString = recordIdFilter.Value.ToString();
                query = query.Where(l => l.EntityId == idString);
            }

            if (startDateFilter.HasValue)
            {
                query = query.Where(l => l.Timestamp >= startDateFilter.Value);
            }

            if (endDateFilter.HasValue)
            {
                var endDate = endDateFilter.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(l => l.Timestamp <= endDate);
            }

            int totalLogs = await query.CountAsync();
            var totalPages = (int)System.Math.Ceiling(totalLogs / (double)pageSize);

            if (page < 1) page = 1;
            if (page > totalPages && totalPages > 0) page = totalPages;

            var logs = await query
                .OrderByDescending(l => l.Timestamp)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalCount = totalLogs;
            ViewBag.UserFilter = userFilter;
            ViewBag.ActionTypeFilter = actionTypeFilter;
            ViewBag.StartDateFilter = startDateFilter?.ToString("yyyy-MM-dd");
            ViewBag.EndDateFilter = endDateFilter?.ToString("yyyy-MM-dd");
            ViewBag.RecordIdFilter = recordIdFilter;

            var users = await _userRepository.GetQueryable()
                .Where(u => u.Role == null || u.Role != "Admin")
                .OrderBy(u => u.FirstName)
                .ToListAsync();
            ViewBag.Users = users;

            var rawActionTypes = await _activityLogRepository.GetQueryable()
                .Select(l => l.ActionType)
                .Where(a => a != "Create")
                .Distinct()
                .OrderBy(a => a)
                .ToListAsync();

            var groupedActionTypes = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<string>>();
            foreach (var action in rawActionTypes)
            {
                string group = "Other";
                if (action.Contains("Termin")) group = "Termins";
                else if (action.Contains("Note")) group = "Notes";
                else if (action.Contains("Truck")) group = "Trucks";
                else if (action.Contains("Reminder")) group = "Reminders";
                else if (action.Contains("Customer") || action.Contains("Status") || action.Contains("Duplicate") || action.Contains("Snooze")) group = "Customers";
                else if (action.Contains("Excel")) group = "Exports";

                if (!groupedActionTypes.ContainsKey(group))
                    groupedActionTypes[group] = new System.Collections.Generic.List<string>();
                
                groupedActionTypes[group].Add(action);
            }
            ViewBag.GroupedActionTypes = groupedActionTypes;

            return View(logs);
        }
    }
}
