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

        public ReminderController(IRepository<Reminder> reminderRepository, IRepository<Customer> customerRepository)
        {
            _reminderRepository = reminderRepository;
            _customerRepository = customerRepository;
        }

        [HttpGet]
        public async Task<IActionResult> Index(DateTime? startDate, DateTime? endDate, bool myRemindersOnly = false, bool showCompleted = false, int page = 1)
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

            var remindersList = await query.ToListAsync();
            var reminders = remindersList.OrderBy(r => r.CallDate).ThenBy(r => r.CallTime).ToList();
            
            int pageSize = 25;
            int totalCount = reminders.Count;
            var pagedReminders = reminders.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
            ViewBag.MyRemindersOnly = myRemindersOnly;
            ViewBag.ShowCompleted = showCompleted;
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

            reminder.CallDate = model.CallDate;
            reminder.CallTime = model.CallTime;
            reminder.Note = model.Note;
            reminder.Status = model.Status;
            reminder.UpdatedAt = DateTime.Now;

            await _reminderRepository.SaveAsync();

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
            }

            if (!string.IsNullOrEmpty(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction("Details", "Customer", new { id = customerId });
        }
    }
}

