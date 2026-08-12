using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CRMProject.Repositories;
using CRMProject.Models;
using System.Security.Claims;
using System.Threading.Tasks;
using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace CRMProject.Controllers
{
    [Authorize]
    public class ReminderController : Controller
    {
        private readonly IRepository<Reminder> _reminderRepository;
        private readonly IRepository<Customer> _customerRepository;
        private readonly IRepository<UserActivityLog> _activityLogRepository;

        public ReminderController(IRepository<Reminder> reminderRepository, IRepository<Customer> customerRepository, IRepository<UserActivityLog> activityLogRepository)
        {
            _reminderRepository = reminderRepository;
            _customerRepository = customerRepository;
            _activityLogRepository = activityLogRepository;
        }

        [HttpGet]
        public async Task<IActionResult> Index(DateTime? startDate, DateTime? endDate, [FromQuery] List<string> stateFilter = null, bool myRemindersOnly = false, bool showCompleted = false, int page = 1)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            var query = _reminderRepository.GetQueryable()
                            .Include(r => r.Customer)
                            .Include(r => r.AppUser)
                            .AsQueryable();

            if (!showCompleted)
                query = query.Where(r => r.Status != "Completed");

            if (myRemindersOnly)
                query = query.Where(r => r.AppUserId == userId);
                
            if (startDate.HasValue)
                query = query.Where(r => r.CallDate >= startDate.Value.Date);
                
            if (endDate.HasValue)
                query = query.Where(r => r.CallDate <= endDate.Value.Date);

            // Dynamically get states from the currently filtered reminders
            var availableStates = await query
                .Where(r => r.Customer != null && !string.IsNullOrEmpty(r.Customer.State))
                .Select(r => r.Customer.State!)
                .Distinct()
                .OrderBy(s => s)
                .ToListAsync();

            var selectedStatesList = new List<string>();
            if (stateFilter != null && stateFilter.Any())
            {
                selectedStatesList = stateFilter.Where(s => !string.IsNullOrEmpty(s)).SelectMany(s => s.Split(',')).Select(s => s.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToList();
            }

            if (selectedStatesList.Any())
            {
                query = query.Where(r => r.Customer != null && selectedStatesList.Contains(r.Customer.State));
            }

            var remindersList = await query.ToListAsync();
            var reminders = remindersList.OrderBy(r => r.CallDate).ThenBy(r => r.CallTime).ToList();
            
            int pageSize = 25;
            int totalCount = reminders.Count;
            var pagedReminders = reminders.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
            ViewBag.MyRemindersOnly = myRemindersOnly;
            ViewBag.ShowCompleted = showCompleted;
            ViewBag.AvailableStates = availableStates;
            ViewBag.StateFilter = string.Join(",", selectedStatesList);
            ViewBag.CurrentUserId = userId;
            ViewBag.TotalCount = totalCount;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            return View(pagedReminders);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleNotification(int id)
        {
            var reminder = await _reminderRepository.GetFirstOrDefaultAsync(r => r.Id == id);
            if (reminder == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (reminder.AppUserId != userId) return Forbid(); // Sadece oluşturan değiştirebilir

            reminder.IsNotificationEnabled = !reminder.IsNotificationEnabled;
            await _reminderRepository.SaveAsync();

            return Json(new { success = true, isEnabled = reminder.IsNotificationEnabled });
        }

        [HttpGet]
        public async Task<IActionResult> GetActiveNotifications()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var today = DateTime.Today;

            var query = _reminderRepository.GetQueryable()
                            .Include(r => r.Customer)
                            .Where(r => r.AppUserId == userId && 
                                        r.IsNotificationEnabled == true && 
                                        r.Status != "Completed" && 
                                        r.CallDate == today);

            var notificationsData = await query.ToListAsync();
            
            var notifications = notificationsData.OrderBy(r => r.CallTime).Select(r => new {
                id = r.Id,
                customerId = r.CustomerId,
                customerName = r.Customer.FirstName + " " + r.Customer.LastName,
                time = r.CallTime.ToString(@"hh\:mm"),
                note = r.Note,
                status = r.Status
            }).ToList();

            return Json(notifications);
        }
        public async Task<IActionResult> Create(int customerId, string returnUrl = null)
        {
            var customer = await _customerRepository.GetFirstOrDefaultAsync(c => c.Id == customerId);
            if (customer == null) return NotFound();

            ViewBag.CustomerName = $"{customer.FirstName} {customer.LastName} - {customer.Company}";
            
            var model = new Reminder
            {
                CustomerId = customerId,
                CallDate = DateTime.Today,
                CallTime = DateTime.Now.TimeOfDay
            };
            
            ViewBag.ReturnUrl = returnUrl;
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Create(Reminder model, string returnUrl = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            model.AppUserId = userId!;
            model.CreatedAt = DateTime.Now;

            // Remove AppUser and Customer validation errors since they are navigation properties
            ModelState.Remove("AppUser");
            ModelState.Remove("Customer");
            ModelState.Remove("AppUserId");

            if (ModelState.IsValid)
            {
                await _reminderRepository.AddAsync(model);
                await _reminderRepository.SaveAsync();

                if (userId != null)
                {
                    var logCustomer = await _customerRepository.GetFirstOrDefaultAsync(c => c.Id == model.CustomerId);
                    string customerName = logCustomer != null ? $"{logCustomer.FirstName} {logCustomer.LastName}" : "Unknown Customer";
                    
                    var log = new UserActivityLog
                    {
                        AppUserId = userId,
                        ActionType = "Add Reminder",
                        EntityName = "Customer",
                        EntityId = model.CustomerId.ToString(),
                        Description = $"New Reminder Created (ID: {model.Id})\nCustomer: {customerName} (ID: {model.CustomerId})\nDate: {model.CallDate:dd.MM.yyyy} {model.CallTime:hh\\:mm}\nStatus: {model.Status}\nNote: {model.Note}"
                    };
                    await _activityLogRepository.AddAsync(log);
                    await _activityLogRepository.SaveAsync();
                }

                if (!string.IsNullOrEmpty(returnUrl)) return Redirect(returnUrl);
                return RedirectToAction("Details", "Customer", new { id = model.CustomerId });
            }

            var customer = await _customerRepository.GetFirstOrDefaultAsync(c => c.Id == model.CustomerId);
            ViewBag.CustomerName = customer != null ? $"{customer.FirstName} {customer.LastName} - {customer.Company}" : "";
            
            ViewBag.ReturnUrl = returnUrl;
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, string returnUrl = null)
        {
            var reminder = await _reminderRepository.GetFirstOrDefaultAsync(r => r.Id == id, "Customer");
            if (reminder == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (reminder.AppUserId != userId) 
            {
                if (!string.IsNullOrEmpty(returnUrl)) return Redirect(returnUrl);
                return RedirectToAction("Details", "Customer", new { id = reminder.CustomerId });
            }
            
            if (reminder.Status == "Completed")
            {
                if (!string.IsNullOrEmpty(returnUrl)) return Redirect(returnUrl);
                return RedirectToAction("Details", "Customer", new { id = reminder.CustomerId });
            }

            ViewBag.CustomerName = $"{reminder.Customer.FirstName} {reminder.Customer.LastName} - {reminder.Customer.Company}";
            ViewBag.ReturnUrl = returnUrl;
            
            return View(reminder);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(Reminder model, string returnUrl = null)
        {
            var reminder = await _reminderRepository.GetFirstOrDefaultAsync(r => r.Id == model.Id);
            if (reminder == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (reminder.AppUserId != userId) 
            {
                if (!string.IsNullOrEmpty(returnUrl)) return Redirect(returnUrl);
                return RedirectToAction("Details", "Customer", new { id = reminder.CustomerId });
            }

            if (reminder.Status == "Completed")
            {
                if (!string.IsNullOrEmpty(returnUrl)) return Redirect(returnUrl);
                return RedirectToAction("Details", "Customer", new { id = reminder.CustomerId });
            }

            var changes = new System.Collections.Generic.List<string>();

            if (reminder.CallDate != model.CallDate)
            {
                changes.Add($"Date: '{reminder.CallDate:dd.MM.yyyy}' -> '{model.CallDate:dd.MM.yyyy}'");
                reminder.CallDate = model.CallDate;
            }
            if (reminder.CallTime != model.CallTime)
            {
                changes.Add($"Time: '{reminder.CallTime:hh\\:mm}' -> '{model.CallTime:hh\\:mm}'");
                reminder.CallTime = model.CallTime;
            }
            if (reminder.Note != model.Note)
            {
                changes.Add($"Note: '{reminder.Note ?? "null"}' -> '{model.Note ?? "null"}'");
                reminder.Note = model.Note;
            }
            if (reminder.Status != model.Status)
            {
                changes.Add($"Status: '{reminder.Status ?? "null"}' -> '{model.Status ?? "null"}'");
                reminder.Status = model.Status;
            }

            if (changes.Any())
            {
                reminder.UpdatedAt = DateTime.Now;
                await _reminderRepository.SaveAsync();

                var logCustomer = await _customerRepository.GetFirstOrDefaultAsync(c => c.Id == reminder.CustomerId);
                string customerName = logCustomer != null ? $"{logCustomer.FirstName} {logCustomer.LastName}" : "Unknown Customer";

                var log = new UserActivityLog
                {
                    AppUserId = userId,
                    ActionType = "Edit Reminder",
                    EntityName = "Customer",
                    EntityId = reminder.CustomerId.ToString(),
                    Description = $"Reminder Edited (ID: {reminder.Id})\nCustomer: {customerName} (ID: {reminder.CustomerId})\nChanges:\n" + string.Join("\n", changes)
                };
                await _activityLogRepository.AddAsync(log);
                await _activityLogRepository.SaveAsync();
            }

            if (!string.IsNullOrEmpty(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction("Details", "Customer", new { id = reminder.CustomerId });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, string returnUrl = null)
        {
            var reminder = await _reminderRepository.GetFirstOrDefaultAsync(r => r.Id == id);
            if (reminder == null) return NotFound();

            var customerId = reminder.CustomerId;
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            if (reminder.AppUserId == userId && reminder.Status != "Completed")
            {
                _reminderRepository.Remove(reminder);
                await _reminderRepository.SaveAsync();

                var logCustomer = await _customerRepository.GetFirstOrDefaultAsync(c => c.Id == customerId);
                string customerName = logCustomer != null ? $"{logCustomer.FirstName} {logCustomer.LastName}" : "Unknown Customer";

                var log = new UserActivityLog
                {
                    AppUserId = userId,
                    ActionType = "Delete Reminder",
                    EntityName = "Customer",
                    EntityId = customerId.ToString(),
                    Description = $"Reminder Deleted (ID: {reminder.Id})\nCustomer: {customerName} (ID: {customerId})\nDate: {reminder.CallDate:dd.MM.yyyy} {reminder.CallTime:hh\\:mm}\nStatus: {reminder.Status}"
                };
                await _activityLogRepository.AddAsync(log);
                await _activityLogRepository.SaveAsync();
            }

            if (!string.IsNullOrEmpty(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction("Details", "Customer", new { id = customerId });
        }
    }
}

