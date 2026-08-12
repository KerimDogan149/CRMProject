using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CRMProject.Repositories;
using CRMProject.Models;
using ClosedXML.Excel;
using System.Security.Claims;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System.Linq;
using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CRMProject.Controllers
{
    [Authorize]
    public class CustomerController : Controller
    {
        private readonly IRepository<Customer> _customerRepository;
        private readonly IRepository<CustomerNote> _noteRepository;
        private readonly IRepository<Reminder> _reminderRepository;
        private readonly IRepository<UserActivityLog> _activityLogRepository;
        private readonly IMemoryCache _cache;

        public CustomerController(IRepository<Customer> customerRepository, IRepository<CustomerNote> noteRepository, IRepository<Reminder> reminderRepository, IRepository<UserActivityLog> activityLogRepository, IMemoryCache cache)
        {
            _customerRepository = customerRepository;
            _noteRepository = noteRepository;
            _reminderRepository = reminderRepository;
            _activityLogRepository = activityLogRepository;
            _cache = cache;
        }

        public static readonly List<string> ZipGroups = new List<string>
        {
            "CALIFORNIA-CA 1 90001-92001",
            "CALIFORNIA-CA 2 92002-94002",
            "CALIFORNIA-CA 3 94003-96162",
            "TEXAS-TX 1 75001-77002",
            "TEXAS-TX 2 77003-78300",
            "NEW YORK-NY 1 10001-12002",
            "NEW YORK-NY 2 12003-14925",
            "FLORIDA-FL 1 32003-33350",
            "FLORIDA-FL 2 33351-34997"
        };

                private (IQueryable<Customer> Query, bool RequiresInMemory) ApplyCustomerFilters(
            List<string> selectedStatesList, 
            string levelFilter, 
            string zipGroupFilter, 
            string zipCodeFilter, 
            DateTime? trVisitStart, 
            DateTime? trVisitEnd, 
            int? idFilter, 
            string phoneFilter, 
            string snoozeFilter, 
            string passedByFilter, 
            string sortBy,
            string duplicateFilter)
        {
            var query = _customerRepository.GetQueryable().AsNoTracking();
            
            if (idFilter.HasValue)
                query = query.Where(c => c.Id == idFilter.Value);
            
            if (selectedStatesList != null && selectedStatesList.Any())
                query = query.Where(c => selectedStatesList.Contains(c.State));
                
            if (!string.IsNullOrEmpty(levelFilter))
            {
                if (string.Equals(levelFilter, "Normal", StringComparison.OrdinalIgnoreCase))
                    query = query.Where(c => string.IsNullOrEmpty(c.Level) || c.Level.ToLower() == "normal");
                else
                    query = query.Where(c => !string.IsNullOrEmpty(c.Level) && c.Level.ToLower() == levelFilter.ToLower());
            }

            if (!string.IsNullOrEmpty(passedByFilter))
                query = query.Where(c => c.PassedBy == passedByFilter);
                
            if (!string.IsNullOrEmpty(zipCodeFilter))
                query = query.Where(c => c.ZipCode != null && c.ZipCode.Contains(zipCodeFilter));
                
            if (!string.IsNullOrEmpty(phoneFilter))
            {
                query = query.Where(c => 
                    (c.CellPhone != null && c.CellPhone.StartsWith(phoneFilter)) || 
                    (c.HomePhone != null && c.HomePhone.StartsWith(phoneFilter)) ||
                    (c.Phone2 != null && c.Phone2.StartsWith(phoneFilter)) ||
                    (c.Phone3 != null && c.Phone3.StartsWith(phoneFilter)) ||
                    (c.Phone4 != null && c.Phone4.StartsWith(phoneFilter)));
            }

            if (snoozeFilter == "Snoozed")
                query = query.Where(c => c.IsSnoozed);
            else if (snoozeFilter == "Not Snoozed")
                query = query.Where(c => !c.IsSnoozed);
                
            if (trVisitStart.HasValue)
                query = query.Where(c => c.TrVisit >= trVisitStart.Value);
                
            if (trVisitEnd.HasValue)
                query = query.Where(c => c.TrVisit <= trVisitEnd.Value);

            if (sortBy == "LeastViewed")
                query = query.OrderBy(c => c.LastViewedAt != null).ThenBy(c => c.LastViewedAt).ThenByDescending(c => c.Id);
            else
                query = query.OrderByDescending(c => c.Id);

            if (!string.IsNullOrEmpty(zipGroupFilter))
            {
                var parts = zipGroupFilter.Split(' ').LastOrDefault()?.Split('-');
                if (parts != null && parts.Length == 2)
                {
                    string minZip = parts[0];
                    string maxZip = parts[1];
                    query = query.Where(c => c.ZipCode != null && c.ZipCode.CompareTo(minZip) >= 0 && c.ZipCode.CompareTo(maxZip) <= 0);
                }
            }
            
            bool requiresInMemory = duplicateFilter == "OnlyDuplicates";

            return (query, requiresInMemory);
        }

        private List<Customer> ApplyInMemoryFilters(List<Customer> allCustomers, string duplicateFilter)
        {
            if (duplicateFilter == "OnlyDuplicates")
            {
                var allPhones = allCustomers
                    .SelectMany(c => new[] { c.HomePhone, c.CellPhone, c.Phone2, c.Phone3, c.Phone4 }
                        .Where(p => !string.IsNullOrWhiteSpace(p))
                        .Distinct())
                    .GroupBy(p => p)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key)
                    .ToHashSet();

                return allCustomers.Where(c => 
                    (c.HomePhone != null && allPhones.Contains(c.HomePhone)) ||
                    (c.CellPhone != null && allPhones.Contains(c.CellPhone)) ||
                    (c.Phone2 != null && allPhones.Contains(c.Phone2)) ||
                    (c.Phone3 != null && allPhones.Contains(c.Phone3)) ||
                    (c.Phone4 != null && allPhones.Contains(c.Phone4))
                ).ToList();
            }
            return allCustomers;
        }

        [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> Index(int page = 1, [FromQuery] List<string> stateFilter = null, string levelFilter = "", string zipGroupFilter = "", string zipCodeFilter = "", DateTime? trVisitStart = null, DateTime? trVisitEnd = null, int? idFilter = null, string phoneFilter = "", string snoozeFilter = "All", string passedByFilter = "", string sortBy = "Default", string duplicateFilter = "All")
        {
            // Her Index sayfasına dönüldüğünde navigasyon önbelleğini (cache) sıfırla
            _cache.Set("CustomerCacheVersion", Guid.NewGuid().ToString(), TimeSpan.FromDays(1));

            int pageSize = 25;
            
            if (!_cache.TryGetValue("CustomerStates", out List<string> states))
            {
                states = await _customerRepository.GetQueryable()
                                .Where(c => !string.IsNullOrEmpty(c.State))
                                .Select(c => c.State!)
                                .Distinct()
                                .OrderBy(s => s)
                                .ToListAsync();
                _cache.Set("CustomerStates", states, TimeSpan.FromHours(1));
            }
            ViewBag.States = states;
            
            var selectedStatesList = new List<string>();
            if (stateFilter != null && stateFilter.Any())
            {
                selectedStatesList = stateFilter.Where(s => !string.IsNullOrEmpty(s)).SelectMany(s => s.Split(',')).Select(s => s.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToList();
            }
            ViewBag.StateFilter = string.Join(",", selectedStatesList);
            
            ViewBag.LevelFilter = levelFilter ?? "";

            if (!_cache.TryGetValue("CustomerPassedByOptions", out List<string> passedByOptions))
            {
                passedByOptions = await _customerRepository.GetQueryable()
                                .Where(c => !string.IsNullOrEmpty(c.PassedBy))
                                .Select(c => c.PassedBy!)
                                .Distinct()
                                .OrderBy(p => p)
                                .ToListAsync();
                _cache.Set("CustomerPassedByOptions", passedByOptions, TimeSpan.FromHours(1));
            }
            ViewBag.PassedByOptions = passedByOptions;
            ViewBag.PassedByFilter = passedByFilter ?? "";
            
            ViewBag.ZipGroups = ZipGroups;
            ViewBag.ZipGroupFilter = zipGroupFilter;
            ViewBag.ZipCodeFilter = zipCodeFilter;
            ViewBag.TrVisitStart = trVisitStart?.ToString("yyyy-MM-dd");
            ViewBag.TrVisitEnd = trVisitEnd?.ToString("yyyy-MM-dd");
            ViewBag.IdFilter = idFilter;
            ViewBag.PhoneFilter = phoneFilter;
            ViewBag.SnoozeFilter = snoozeFilter;
            ViewBag.SortBy = sortBy;
            ViewBag.DuplicateFilter = duplicateFilter;

            if (trVisitStart.HasValue && trVisitEnd.HasValue && trVisitStart.Value > trVisitEnd.Value)
            {
                TempData["ErrorMessage"] = "TR Visit Start date cannot be after the End date.";
                trVisitStart = null;
                trVisitEnd = null;
                ViewBag.TrVisitStart = null;
                ViewBag.TrVisitEnd = null;
            }

            var filterResult = ApplyCustomerFilters(selectedStatesList, levelFilter, zipGroupFilter, zipCodeFilter, trVisitStart, trVisitEnd, idFilter, phoneFilter, snoozeFilter, passedByFilter, sortBy, duplicateFilter);
            var query = filterResult.Query;
            
            int totalCount;
            List<Customer> pagedCustomers;

            if (filterResult.RequiresInMemory)
            {
                var allCustomers = await query.ToListAsync();
                allCustomers = ApplyInMemoryFilters(allCustomers, duplicateFilter);
                totalCount = allCustomers.Count;
                pagedCustomers = allCustomers.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            }
            else
            {
                totalCount = await query.CountAsync();
                pagedCustomers = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            }
            
            ViewBag.TotalCount = totalCount;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            
            return View(pagedCustomers);
        }

        public async Task<IActionResult> Details(int id, string source = "", int? activeReminderId = null, DateTime? remStartDate = null, DateTime? remEndDate = null, bool remMyRemindersOnly = false, bool remShowCompleted = false, string remStateFilter = "", [FromQuery] List<string> stateFilter = null, string levelFilter = "", string zipGroupFilter = "", string zipCodeFilter = "", DateTime? trVisitStart = null, DateTime? trVisitEnd = null, int? idFilter = null, string phoneFilter = "", string snoozeFilter = "All", string passedByFilter = "", string sortBy = "Default", string duplicateFilter = "All", bool clearCache = false)
        {
            var customer = await _customerRepository.GetFirstOrDefaultAsync(c => c.Id == id, "Notes.AppUser,Reminders.AppUser,Termins.AppUser,Termins.SalesmanTruck");
            if (customer == null)
            {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            // if (!string.IsNullOrEmpty(userId))
            // {
            //     var log = new UserActivityLog
            //     {
            //         AppUserId = userId,
            //         ActionType = "Details View",
            //         EntityName = "Customer",
            //         EntityId = id.ToString(),
            //         Description = $"Viewed customer details. (Customer ID: {id})"
            //     };
            //     await _activityLogRepository.AddAsync(log);
            //     await _activityLogRepository.SaveAsync();
            // }

            int? prevId = null;
            int? nextId = null;
            int? prevReminderId = null;
            int? nextReminderId = null;
            int computedPage = 1;
            int pageSize = 25;
            int currentPosition = 0;
            int totalFilteredCount = 0;

            var selectedStatesList = new List<string>();
            if (stateFilter != null && stateFilter.Any())
            {
                selectedStatesList = stateFilter.Where(s => !string.IsNullOrEmpty(s)).SelectMany(s => s.Split(',')).Select(s => s.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToList();
            }

            if (source == "reminders" && activeReminderId.HasValue)
            {
                string cacheKey = $"RemindersNav_{userId}_{remShowCompleted}_{remMyRemindersOnly}_{remStartDate?.Ticks}_{remEndDate?.Ticks}_{remStateFilter}";
                
                if (clearCache)
                {
                    _cache.Remove(cacheKey);
                }

                if (!_cache.TryGetValue(cacheKey, out List<int[]> cachedReminders) || cachedReminders.FindIndex(r => r[0] == id) < 0)
                {
                    var query = _reminderRepository.GetQueryable().AsQueryable();

                    if (!remShowCompleted) query = query.Where(r => r.Status != "Completed");
                    if (remMyRemindersOnly) query = query.Where(r => r.AppUserId == userId);
                    if (remStartDate.HasValue) query = query.Where(r => r.CallDate >= remStartDate.Value.Date);
                    if (remEndDate.HasValue) query = query.Where(r => r.CallDate <= remEndDate.Value.Date);

                    if (!string.IsNullOrEmpty(remStateFilter))
                    {
                        var stateList = remStateFilter.Split(',').Select(s => s.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToList();
                        if (stateList.Any())
                        {
                            query = query.Where(r => r.Customer != null && stateList.Contains(r.Customer.State));
                        }
                    }

                    var remindersList = await query.Select(r => new { r.Id, r.CustomerId, r.CallDate, r.CallTime }).ToListAsync();
                    var reminders = remindersList.OrderBy(r => r.CallDate).ThenBy(r => r.CallTime).ToList();

                    cachedReminders = reminders.GroupBy(r => r.CustomerId).Select(g => new int[] { g.First().CustomerId, g.First().Id }).ToList();
                    
                    var cacheEntryOptions = new MemoryCacheEntryOptions().SetSlidingExpiration(TimeSpan.FromMinutes(20));
                    _cache.Set(cacheKey, cachedReminders, cacheEntryOptions);
                }

                totalFilteredCount = cachedReminders.Count;
                var currentIndex = cachedReminders.FindIndex(r => r[0] == id);
                if (currentIndex >= 0)
                {
                    currentPosition = currentIndex + 1;
                    if (currentIndex > 0)
                    {
                        prevId = cachedReminders[currentIndex - 1][0];
                        prevReminderId = cachedReminders[currentIndex - 1][1];
                    }
                    if (currentIndex < cachedReminders.Count - 1)
                    {
                        nextId = cachedReminders[currentIndex + 1][0];
                        nextReminderId = cachedReminders[currentIndex + 1][1];
                    }
                    computedPage = (currentIndex / pageSize) + 1;
                }
            }
            else
            {
                var filterResult = ApplyCustomerFilters(selectedStatesList, levelFilter, zipGroupFilter, zipCodeFilter, trVisitStart, trVisitEnd, idFilter, phoneFilter, snoozeFilter, passedByFilter, sortBy, duplicateFilter);
                var query = filterResult.Query;
                
                if (filterResult.RequiresInMemory)
                {
                    var allCustomers = await query.ToListAsync();
                    allCustomers = ApplyInMemoryFilters(allCustomers, duplicateFilter);
                    
                    totalFilteredCount = allCustomers.Count;
                    var currentIndex = allCustomers.FindIndex(c => c.Id == id);
                    if (currentIndex >= 0)
                    {
                        currentPosition = currentIndex + 1;
                        if (currentIndex > 0) prevId = allCustomers[currentIndex - 1].Id;
                        if (currentIndex < allCustomers.Count - 1) nextId = allCustomers[currentIndex + 1].Id;
                        computedPage = (currentIndex / pageSize) + 1;
                    }
                }
                else
                {
                    var sqlQueryStr = query.ToQueryString();
                    string cacheVersion = _cache.GetOrCreate("CustomerCacheVersion", entry => {
                        entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(1);
                        return Guid.NewGuid().ToString();
                    });
                    string cacheKey = "CustomerIds_" + BitConverter.ToString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(sqlQueryStr))) + "_" + cacheVersion;

                    if (!_cache.TryGetValue(cacheKey, out List<int> allIds))
                    {
                        allIds = await query.Select(c => c.Id).ToListAsync();
                        _cache.Set(cacheKey, allIds, TimeSpan.FromMinutes(15));
                    }
                    
                    totalFilteredCount = allIds.Count;
                    var currentIndex = allIds.IndexOf(id);
                    if (currentIndex >= 0)
                    {
                        currentPosition = currentIndex + 1;
                        if (currentIndex > 0) prevId = allIds[currentIndex - 1];
                        if (currentIndex < allIds.Count - 1) nextId = allIds[currentIndex + 1];
                        computedPage = (currentIndex / pageSize) + 1;
                    }
                }
            }
            
            customer.LastViewedAt = DateTime.Now;
            await _customerRepository.GetQueryable()
                .Where(c => c.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.LastViewedAt, customer.LastViewedAt));
            
            ViewBag.PrevId = prevId;
            ViewBag.NextId = nextId;

            ViewBag.Source = source;
            ViewBag.ActiveReminderId = activeReminderId;
            ViewBag.PrevReminderId = prevReminderId;
            ViewBag.NextReminderId = nextReminderId;
            ViewBag.RemStartDate = remStartDate?.ToString("yyyy-MM-dd");
            ViewBag.RemEndDate = remEndDate?.ToString("yyyy-MM-dd");
            ViewBag.RemMyRemindersOnly = remMyRemindersOnly;
            ViewBag.RemShowCompleted = remShowCompleted;
            ViewBag.RemStateFilter = remStateFilter;
            
            ViewBag.StateFilter = string.Join(",", selectedStatesList);
            ViewBag.LevelFilter = levelFilter;
            ViewBag.ZipGroupFilter = zipGroupFilter;
            ViewBag.ZipCodeFilter = zipCodeFilter;
            ViewBag.TrVisitStart = trVisitStart?.ToString("yyyy-MM-dd");
            ViewBag.TrVisitEnd = trVisitEnd?.ToString("yyyy-MM-dd");
            ViewBag.IdFilter = idFilter;
            ViewBag.PhoneFilter = phoneFilter;
            ViewBag.SnoozeFilter = snoozeFilter;
                ViewBag.PassedByFilter = passedByFilter;
            ViewBag.SortBy = sortBy;
            ViewBag.DuplicateFilter = duplicateFilter;

            ViewBag.CurrentPage = computedPage;
            ViewBag.CurrentPosition = currentPosition;
            ViewBag.TotalFilteredCount = totalFilteredCount;

            var duplicates = new List<Customer>();
            var customerPhones = new[] { customer.HomePhone, customer.CellPhone, customer.Phone2, customer.Phone3, customer.Phone4 }
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .ToList();

            if (customerPhones.Any())
            {
                duplicates = await _customerRepository.GetQueryable()
                    .Where(c => c.Id != customer.Id && (
                        (c.HomePhone != null && customerPhones.Contains(c.HomePhone)) ||
                        (c.CellPhone != null && customerPhones.Contains(c.CellPhone)) ||
                        (c.Phone2 != null && customerPhones.Contains(c.Phone2)) ||
                        (c.Phone3 != null && customerPhones.Contains(c.Phone3)) ||
                        (c.Phone4 != null && customerPhones.Contains(c.Phone4))
                    ))
                    .ToListAsync();
            }

            ViewBag.Duplicates = duplicates;

            return View(customer);
        }

        [HttpGet]
        public async Task<IActionResult> JumpToPosition(int position, string source = "", int? activeReminderId = null, DateTime? remStartDate = null, DateTime? remEndDate = null, bool remMyRemindersOnly = false, bool remShowCompleted = false, string remStateFilter = "", [FromQuery] List<string> stateFilter = null, string levelFilter = "", string zipGroupFilter = "", string zipCodeFilter = "", DateTime? trVisitStart = null, DateTime? trVisitEnd = null, int? idFilter = null, string phoneFilter = "", string snoozeFilter = "All", string passedByFilter = "", string sortBy = "Default", string duplicateFilter = "All")
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int targetId = 0;
            int? targetReminderId = null;

            var selectedStatesList = new List<string>();
            if (stateFilter != null && stateFilter.Any())
            {
                selectedStatesList = stateFilter.Where(s => !string.IsNullOrEmpty(s)).SelectMany(s => s.Split(',')).Select(s => s.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToList();
            }

            if (source == "reminders" && activeReminderId.HasValue)
            {
                string cacheKey = $"RemindersNav_{userId}_{remShowCompleted}_{remMyRemindersOnly}_{remStartDate?.Ticks}_{remEndDate?.Ticks}_{remStateFilter}";
                if (_cache.TryGetValue(cacheKey, out List<int[]> cachedReminders))
                {
                    if (position > 0 && position <= cachedReminders.Count)
                    {
                        targetId = cachedReminders[position - 1][0];
                        targetReminderId = cachedReminders[position - 1][1];
                    }
                }
            }
            else
            {
                var filterResult = ApplyCustomerFilters(selectedStatesList, levelFilter, zipGroupFilter, zipCodeFilter, trVisitStart, trVisitEnd, idFilter, phoneFilter, snoozeFilter, passedByFilter, sortBy, duplicateFilter);
                var query = filterResult.Query;
                
                if (filterResult.RequiresInMemory)
                {
                    var allCustomers = await query.ToListAsync();
                    allCustomers = ApplyInMemoryFilters(allCustomers, duplicateFilter);
                    if (position > 0 && position <= allCustomers.Count)
                    {
                        targetId = allCustomers[position - 1].Id;
                    }
                }
                else
                {
                    var sqlQueryStr = query.ToQueryString();
                    string cacheVersion = _cache.GetOrCreate("CustomerCacheVersion", entry => {
                        entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(1);
                        return Guid.NewGuid().ToString();
                    });
                    string cacheKey = "CustomerIds_" + BitConverter.ToString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(sqlQueryStr))) + "_" + cacheVersion;

                    if (_cache.TryGetValue(cacheKey, out List<int> allIds))
                    {
                        if (position > 0 && position <= allIds.Count)
                        {
                            targetId = allIds[position - 1];
                        }
                    }
                    else
                    {
                        allIds = await query.Select(c => c.Id).ToListAsync();
                        if (position > 0 && position <= allIds.Count)
                        {
                            targetId = allIds[position - 1];
                        }
                    }
                }
            }

            if (targetId > 0)
            {
                var qb = new Microsoft.AspNetCore.Http.Extensions.QueryBuilder();
                foreach (var item in Request.Query)
                {
                    if (item.Key != "position" && item.Key != "activeReminderId")
                    {
                        qb.Add(item.Key, item.Value.ToString());
                    }
                }

                if (targetReminderId.HasValue)
                {
                    qb.Add("activeReminderId", targetReminderId.Value.ToString());
                }
                return Redirect($"/Customer/Details/{targetId}{qb.ToQueryString()}");
            }

            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.PassedByOptions = await _customerRepository.GetQueryable()
                            .Where(c => !string.IsNullOrEmpty(c.PassedBy))
                            .Select(c => c.PassedBy!)
                            .Distinct()
                            .OrderBy(p => p)
                            .ToListAsync();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Customer customer, bool IsNewPassedBy = false)
        {
            if (ModelState.IsValid)
            {
                if (IsNewPassedBy && !string.IsNullOrWhiteSpace(customer.PassedBy))
                {
                    var exists = await _customerRepository.GetQueryable()
                        .AnyAsync(c => c.PassedBy != null && c.PassedBy.ToLower() == customer.PassedBy.ToLower());
                    
                    if (exists)
                    {
                        ModelState.AddModelError("PassedBy", "This Passed By already exists in the system. Please select it from the dropdown instead of creating a new one.");
                        
                        ViewBag.PassedByOptions = await _customerRepository.GetQueryable()
                            .Where(c => !string.IsNullOrEmpty(c.PassedBy))
                            .Select(c => c.PassedBy!)
                            .Distinct()
                            .OrderBy(p => p)
                            .ToListAsync();
                            
                        return View(customer);
                    }
                }

                await _customerRepository.AddAsync(customer);
                await _customerRepository.SaveAsync();

                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!string.IsNullOrEmpty(userId))
                {
                    var log = new UserActivityLog
                    {
                        AppUserId = userId,
                        ActionType = "Customer Create",
                        EntityName = "Customer",
                        EntityId = customer.Id.ToString(),
                        Description = "Added new customer."
                    };
                    await _activityLogRepository.AddAsync(log);
                    await _activityLogRepository.SaveAsync();
                }

                TempData["SuccessMessage"] = "Customer added successfully.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.PassedByOptions = await _customerRepository.GetQueryable()
                            .Where(c => !string.IsNullOrEmpty(c.PassedBy))
                            .Select(c => c.PassedBy!)
                            .Distinct()
                            .OrderBy(p => p)
                            .ToListAsync();
            return View(customer);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, string returnUrl = null)
        {
            var customer = await _customerRepository.GetFirstOrDefaultAsync(c => c.Id == id);
            if (customer == null)
            {
                return NotFound();
            }

            ViewBag.PassedByOptions = await _customerRepository.GetQueryable()
                            .Where(c => !string.IsNullOrEmpty(c.PassedBy))
                            .Select(c => c.PassedBy!)
                            .Distinct()
                            .OrderBy(p => p)
                            .ToListAsync();
                            
            ViewBag.ReturnUrl = returnUrl;
            return View(customer);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, Customer customer, bool IsNewPassedBy = false, string returnUrl = null)
        {
            if (id != customer.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                if (IsNewPassedBy && !string.IsNullOrWhiteSpace(customer.PassedBy))
                {
                    var exists = await _customerRepository.GetQueryable()
                        .AnyAsync(c => c.Id != id && c.PassedBy != null && c.PassedBy.ToLower() == customer.PassedBy.ToLower());
                    
                    if (exists)
                    {
                        ModelState.AddModelError("PassedBy", "This Passed By already exists in the system. Please select it from the dropdown instead of creating a new one.");
                        
                        ViewBag.PassedByOptions = await _customerRepository.GetQueryable()
                            .Where(c => !string.IsNullOrEmpty(c.PassedBy))
                            .Select(c => c.PassedBy!)
                            .Distinct()
                            .OrderBy(p => p)
                            .ToListAsync();
                            
                        return View(customer);
                    }
                }

                var oldCustomer = await _customerRepository.GetQueryable().AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
                if (oldCustomer != null)
                {
                    var changes = new List<string>();
                    
                    if (oldCustomer.FirstName != customer.FirstName) changes.Add($"First Name: '{oldCustomer.FirstName}' -> '{customer.FirstName}'");
                    if (oldCustomer.LastName != customer.LastName) changes.Add($"Last Name: '{oldCustomer.LastName}' -> '{customer.LastName}'");
                    if (oldCustomer.Company != customer.Company) changes.Add($"Company: '{oldCustomer.Company}' -> '{customer.Company}'");
                    if (oldCustomer.Level != customer.Level) changes.Add($"Level: '{oldCustomer.Level}' -> '{customer.Level}'");
                    if (oldCustomer.Type != customer.Type) changes.Add($"Type: '{oldCustomer.Type}' -> '{customer.Type}'");
                    if (oldCustomer.Address != customer.Address) changes.Add($"Address: '{oldCustomer.Address}' -> '{customer.Address}'");
                    if (oldCustomer.City != customer.City) changes.Add($"City: '{oldCustomer.City}' -> '{customer.City}'");
                    if (oldCustomer.State != customer.State) changes.Add($"State: '{oldCustomer.State}' -> '{customer.State}'");
                    if (oldCustomer.ZipCode != customer.ZipCode) changes.Add($"ZipCode: '{oldCustomer.ZipCode}' -> '{customer.ZipCode}'");
                    if (oldCustomer.HomePhone != customer.HomePhone) changes.Add($"Home Phone: '{oldCustomer.HomePhone}' -> '{customer.HomePhone}'");
                    if (oldCustomer.CellPhone != customer.CellPhone) changes.Add($"Cell Phone: '{oldCustomer.CellPhone}' -> '{customer.CellPhone}'");
                    if (oldCustomer.PassedBy != customer.PassedBy) changes.Add($"Passed By: '{oldCustomer.PassedBy}' -> '{customer.PassedBy}'");
                    if (oldCustomer.IsSnoozed != customer.IsSnoozed) changes.Add($"Snoozed: '{oldCustomer.IsSnoozed}' -> '{customer.IsSnoozed}'");
                    if (oldCustomer.Purchase != customer.Purchase) changes.Add($"Purchase: '{oldCustomer.Purchase}' -> '{customer.Purchase}'");
                    if (oldCustomer.Directory != customer.Directory) changes.Add($"Directory: '{oldCustomer.Directory}' -> '{customer.Directory}'");
                    
                    if (changes.Any())
                    {
                        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                        if (!string.IsNullOrEmpty(userId))
                        {
                            var log = new UserActivityLog
                            {
                                AppUserId = userId,
                                ActionType = "Customer Edit",
                                EntityName = "Customer",
                                EntityId = id.ToString(),
                                Description = $"(Customer ID: {id}) Edited Updated Fields:\n" + string.Join("\n", changes)
                            };
                            await _activityLogRepository.AddAsync(log);
                        }
                    }
                }

                _customerRepository.Update(customer);
                await _customerRepository.SaveAsync();
                await _activityLogRepository.SaveAsync();
                
                TempData["SuccessMessage"] = "Customer updated successfully.";
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }
                return RedirectToAction(nameof(Details), new { id = customer.Id });
            }

            ViewBag.PassedByOptions = await _customerRepository.GetQueryable()
                            .Where(c => !string.IsNullOrEmpty(c.PassedBy))
                            .Select(c => c.PassedBy!)
                            .Distinct()
                            .OrderBy(p => p)
                            .ToListAsync();
            return View(customer);
        }

        [HttpPost]
        public async Task<IActionResult> AddNote(int customerId, string noteText, string returnUrl = null)
        {
            if (!string.IsNullOrWhiteSpace(noteText))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var note = new CustomerNote
                {
                    CustomerId = customerId,
                    NoteText = noteText,
                    AppUserId = userId!
                };
                await _noteRepository.AddAsync(note);
                
                if (!string.IsNullOrEmpty(userId))
                {
                    var log = new UserActivityLog
                    {
                        AppUserId = userId,
                        ActionType = "Add Note",
                        EntityName = "Customer",
                        EntityId = customerId.ToString(),
                        Description = $"(Customer ID: {customerId}) New Note Added:\n{noteText}"
                    };
                    await _activityLogRepository.AddAsync(log);
                }
                
                await _noteRepository.SaveAsync();
                await _activityLogRepository.SaveAsync();
            }
            if (!string.IsNullOrEmpty(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction(nameof(Details), new { id = customerId });
        }

        [HttpPost]
        public async Task<IActionResult> EditNote(int noteId, int customerId, string updatedText, string returnUrl = null)
        {
            var note = await _noteRepository.GetFirstOrDefaultAsync(n => n.Id == noteId);
            if (note != null && !string.IsNullOrWhiteSpace(updatedText))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (note.AppUserId == userId)
                {
                    string oldText = note.NoteText;
                    if (oldText != updatedText)
                    {
                        note.NoteText = updatedText;
                        note.UpdatedAt = DateTime.Now;
                        
                        var log = new UserActivityLog
                        {
                            AppUserId = userId,
                            ActionType = "Edit Note",
                            EntityName = "Customer",
                            EntityId = customerId.ToString(),
                            Description = $"(Customer ID: {customerId}) Note Edited:\n'{oldText}' -> '{updatedText}'"
                        };
                        await _activityLogRepository.AddAsync(log);
                        
                        await _noteRepository.SaveAsync();
                        await _activityLogRepository.SaveAsync();
                    }
                }
            }
            if (!string.IsNullOrEmpty(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction(nameof(Details), new { id = customerId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteNote(int noteId, int customerId, string returnUrl = null)
        {
            var note = await _noteRepository.GetFirstOrDefaultAsync(n => n.Id == noteId);
            if (note != null)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (User.IsInRole("Admin") || note.AppUserId == userId)
                {
                    string deletedText = note.NoteText;
                    _noteRepository.Remove(note);
                    
                    if (!string.IsNullOrEmpty(userId))
                    {
                        var log = new UserActivityLog
                        {
                            AppUserId = userId,
                            ActionType = "Delete Note",
                            EntityName = "Customer",
                            EntityId = customerId.ToString(),
                            Description = $"(Customer ID: {customerId}) Note Deleted:\n{deletedText}"
                        };
                        await _activityLogRepository.AddAsync(log);
                    }
                    
                    await _noteRepository.SaveAsync();
                    await _activityLogRepository.SaveAsync();
                }
            }
            if (!string.IsNullOrEmpty(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction(nameof(Details), new { id = customerId });
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult ImportExcel()
        {
            return View();
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult ExportExcel([FromQuery] List<string> stateFilter = null, string levelFilter = "", string zipGroupFilter = "", string zipCodeFilter = "", DateTime? trVisitStart = null, DateTime? trVisitEnd = null, int? idFilter = null, string phoneFilter = "", string snoozeFilter = "All", string passedByFilter = "", string sortBy = "Default", string duplicateFilter = "All")
        {
            ViewBag.StateFilter = stateFilter;
            ViewBag.LevelFilter = levelFilter;
            ViewBag.ZipGroupFilter = zipGroupFilter;
            ViewBag.ZipCodeFilter = zipCodeFilter;
            ViewBag.TrVisitStart = trVisitStart?.ToString("yyyy-MM-dd");
            ViewBag.TrVisitEnd = trVisitEnd?.ToString("yyyy-MM-dd");
            ViewBag.IdFilter = idFilter;
            ViewBag.PhoneFilter = phoneFilter;
            ViewBag.SnoozeFilter = snoozeFilter;
            ViewBag.PassedByFilter = passedByFilter;
            ViewBag.SortBy = sortBy;
            ViewBag.DuplicateFilter = duplicateFilter;
            
            return View();
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DownloadExportExcel([FromQuery] List<string> stateFilter = null, string levelFilter = "", string zipGroupFilter = "", string zipCodeFilter = "", DateTime? trVisitStart = null, DateTime? trVisitEnd = null, int? idFilter = null, string phoneFilter = "", string snoozeFilter = "All", string passedByFilter = "", string sortBy = "Default", string duplicateFilter = "All")
        {
            var selectedStatesList = new List<string>();
            if (stateFilter != null && stateFilter.Any())
            {
                selectedStatesList = stateFilter.Where(s => !string.IsNullOrEmpty(s)).SelectMany(s => s.Split(',')).Select(s => s.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToList();
            }

            var filterResult = ApplyCustomerFilters(selectedStatesList, levelFilter, zipGroupFilter, zipCodeFilter, trVisitStart, trVisitEnd, idFilter, phoneFilter, snoozeFilter, passedByFilter, sortBy, duplicateFilter);
            
            var exportQuery = filterResult.Query.AsNoTracking();

            List<Customer> customers;
            if (filterResult.RequiresInMemory)
            {
                customers = await exportQuery.ToListAsync();
                customers = ApplyInMemoryFilters(customers, duplicateFilter);
            }
            else
            {
                customers = await exportQuery.ToListAsync();
            }

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Customers");

                string[] headers = {
                    "Customer ID", "Company", "First Name", "Last Name", "Type", "Address", "City",
                    "State", "Zip Code", "Home Phone", "Cell Phone", "Phone 2", "Phone 3",
                    "Phone 4", "Directory", "PassedBy", "Purchase", "TR Visit Date"
                };

                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cell(1, i + 1).Value = headers[i];
                    worksheet.Cell(1, i + 1).Style.Font.Bold = true;
                }

                int row = 2;
                string? C(string? v) => string.Equals(v, "none", StringComparison.OrdinalIgnoreCase) ? "" : v;

                foreach (var customer in customers)
                {
                    worksheet.Cell(row, 1).Value = customer.Id;
                    worksheet.Cell(row, 2).Value = C(customer.Company);
                    worksheet.Cell(row, 3).Value = C(customer.FirstName);
                    worksheet.Cell(row, 4).Value = C(customer.LastName);
                    worksheet.Cell(row, 5).Value = C(customer.Type);
                    worksheet.Cell(row, 6).Value = C(customer.Address);
                    worksheet.Cell(row, 7).Value = C(customer.City);
                    worksheet.Cell(row, 8).Value = C(customer.State);
                    worksheet.Cell(row, 9).Value = C(customer.ZipCode);
                    worksheet.Cell(row, 10).Value = C(customer.HomePhone);
                    worksheet.Cell(row, 11).Value = C(customer.CellPhone);
                    worksheet.Cell(row, 12).Value = C(customer.Phone2);
                    worksheet.Cell(row, 13).Value = C(customer.Phone3);
                    worksheet.Cell(row, 14).Value = C(customer.Phone4);
                    worksheet.Cell(row, 15).Value = C(customer.Directory);
                    worksheet.Cell(row, 16).Value = C(customer.PassedBy);
                    worksheet.Cell(row, 17).Value = C(customer.Purchase);
                    
                    if (customer.TrVisit.HasValue)
                    {
                        worksheet.Cell(row, 18).Value = customer.TrVisit.Value;
                        worksheet.Cell(row, 18).Style.DateFormat.Format = "dd/MM/yyyy";
                    }
                    row++;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new System.IO.MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    
                    Response.Cookies.Append("exportExcelDone", "true", new CookieOptions { Path = "/", HttpOnly = false, SameSite = SameSiteMode.Lax });
                    
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Customers_Export_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
                }
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ImportExcel(IFormFile file)
        {
            if (file != null && file.Length > 0)
            {
                using var stream = new MemoryStream();
                await file.CopyToAsync(stream);
                
                try 
                {
                    using var workbook = new XLWorkbook(stream);
                    var worksheet = workbook.Worksheet(1);
                    
                    var headerRow = worksheet.Row(1);
                    string[] expectedHeaders = { "Company", "First Name", "Last Name", "Type", "Address", "City", "State", "Zip Code", "Home Phone", "Cell Phone", "Phone 2", "Phone 3", "Phone 4", "Directory", "PassedBy", "Purchase", "TR Visit Date" };
                    
                    var errors = new List<string>();

                    for (int i = 0; i < expectedHeaders.Length; i++)
                    {
                        var headerStr = headerRow.Cell(i + 1).GetString()?.Trim();
                        if (!string.Equals(headerStr, expectedHeaders[i], StringComparison.OrdinalIgnoreCase))
                        {
                            errors.Add($"&bull; {i + 1}. Sütun <b>'{expectedHeaders[i]}'</b> olmalı (Bulunan: '{headerStr}')");
                        }
                    }

                    var rows = worksheet.RangeUsed().RowsUsed().Skip(1);

                    var phoneRegex = new System.Text.RegularExpressions.Regex(@"^\(\d{3}\) \d{3}-\d{4}$");
                    int[] phoneColumns = { 9, 10, 11, 12, 13 };
                    string[] phoneColumnNames = { "Home Phone", "Cell Phone", "Phone 2", "Phone 3", "Phone 4" };

                    foreach (var row in rows)
                    {
                        var firstNameCell = row.Cell(2);
                        if (firstNameCell.IsEmpty() || string.IsNullOrWhiteSpace(firstNameCell.GetString()))
                        {
                            errors.Add($"&bull; {row.RowNumber()}. Satırdaki 'First Name' (2. Sütun) boş bırakılamaz.");
                        }

                        var lastNameCell = row.Cell(3);
                        if (lastNameCell.IsEmpty() || string.IsNullOrWhiteSpace(lastNameCell.GetString()))
                        {
                            errors.Add($"&bull; {row.RowNumber()}. Satırdaki 'Last Name' (3. Sütun) boş bırakılamaz.");
                        }

                        for (int c = 0; c < phoneColumns.Length; c++)
                        {
                            var phoneCell = row.Cell(phoneColumns[c]);
                            if (!phoneCell.IsEmpty())
                            {
                                var phoneStr = phoneCell.Value.ToString()?.Trim();
                                if (!string.IsNullOrWhiteSpace(phoneStr) && !phoneRegex.IsMatch(phoneStr))
                                {
                                    errors.Add($"&bull; {row.RowNumber()}. Satırdaki '{phoneColumnNames[c]}' ({phoneColumns[c]}. Sütun) numarası '(XXX) XXX-XXXX' formatında olmalıdır (Bulunan: '{phoneStr}')");
                                }
                            }
                        }

                        var trVisitCell = row.Cell(17);
                        if (!trVisitCell.IsEmpty() && trVisitCell.DataType != XLDataType.DateTime)
                        {
                            var foundValue = trVisitCell.Value.ToString();
                            errors.Add($"&bull; {row.RowNumber()}. Satırdaki 'TR Visit Date' (17. Sütun) hücresi TARİH (Date) formatında değil (Bulunan: '{foundValue}')");
                        }
                    }
                    
                    if (errors.Any())
                    {
                        ViewBag.ErrorMessage = "Excel dosyasında aşağıdaki hatalar tespit edildi:<br/><div class='text-start mt-3 text-danger p-3 border border-danger rounded' style='max-height: 40vh; overflow-y: scroll; display: block; background: rgba(255,255,255,0.9); font-size: 0.9em;'>" + string.Join("<hr class='my-1'/>", errors) + "</div>";
                        return View();
                    }

                    foreach (var row in rows)
                    {
                        var purchaseVal = row.Cell(16)?.Value.ToString();
                        
                        DateTime? trVisitDate = null;
                        var trVisitCell = row.Cell(17);
                        if (!trVisitCell.IsEmpty())
                        {
                            if (trVisitCell.TryGetValue<DateTime>(out var dt))
                            {
                                trVisitDate = dt;
                            }
                            else
                            {
                                var dateStr = trVisitCell.Value.ToString();
                                if (DateTime.TryParse(dateStr, new System.Globalization.CultureInfo("tr-TR"), System.Globalization.DateTimeStyles.None, out var dtTr))
                                {
                                    trVisitDate = dtTr;
                                }
                                else if (DateTime.TryParse(dateStr, new System.Globalization.CultureInfo("en-US"), System.Globalization.DateTimeStyles.None, out var dtEn))
                                {
                                    trVisitDate = dtEn;
                                }
                            }
                        }
                        
                        var customer = new Customer
                        {
                            Company = row.Cell(1)?.Value.ToString(),
                            FirstName = row.Cell(2)?.Value.ToString(),
                            LastName = row.Cell(3)?.Value.ToString(),
                            Type = row.Cell(4)?.Value.ToString(),
                            Address = row.Cell(5)?.Value.ToString(),
                            City = row.Cell(6)?.Value.ToString(),
                            State = row.Cell(7)?.Value.ToString(),
                            ZipCode = row.Cell(8)?.Value.ToString(),
                            HomePhone = FormatPhoneNumber(row.Cell(9)?.Value.ToString()),
                            CellPhone = FormatPhoneNumber(row.Cell(10)?.Value.ToString()),
                            Phone2 = FormatPhoneNumber(row.Cell(11)?.Value.ToString()),
                            Phone3 = FormatPhoneNumber(row.Cell(12)?.Value.ToString()),
                            Phone4 = FormatPhoneNumber(row.Cell(13)?.Value.ToString()),
                            Directory = row.Cell(14)?.Value.ToString(),
                            PassedBy = row.Cell(15)?.Value.ToString(),
                            Level = "Normal",
                            Purchase = string.IsNullOrWhiteSpace(purchaseVal) ? "NONE" : purchaseVal,
                            TrVisit = trVisitDate
                        };
                        await _customerRepository.AddAsync(customer);
                    }
                    await _customerRepository.SaveAsync();
                    
                    TempData["SuccessMessage"] = "Customers imported successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (System.Exception ex)
                {
                    ModelState.AddModelError("", "An error occurred while loading Excel: " + ex.Message);
                }
            }
            else
            {
                ModelState.AddModelError("", "Please select a valid Excel file.");
            }
            
            return View();
        }

        private string FormatPhoneNumber(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return phone;
            
            var digits = new string(phone.Where(char.IsDigit).ToArray());
            
            if (digits.Length == 10)
            {
                return $"({digits.Substring(0, 3)}) {digits.Substring(3, 3)}-{digits.Substring(6, 4)}";
            }
            if (digits.Length == 11 && digits.StartsWith("1"))
            {
                return $"({digits.Substring(1, 3)}) {digits.Substring(4, 3)}-{digits.Substring(7, 4)}";
            }
            if (digits.Length == 12 && (digits.StartsWith("9") || digits.StartsWith("8")))
            {
                var tenDigits = digits.Substring(2);
                return $"({tenDigits.Substring(0, 3)}) {tenDigits.Substring(3, 3)}-{tenDigits.Substring(6, 4)}";
            }
            
            return phone;
        }

        [HttpPost]
        public async Task<IActionResult> ToggleSnooze(int id, bool isSnoozed, string returnUrl = null)
        {
            var customer = await _customerRepository.GetFirstOrDefaultAsync(c => c.Id == id);
            if (customer == null)
            {
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest") return Json(new { success = false });
                return NotFound();
            }

            if (customer.IsSnoozed != isSnoozed)
            {
                customer.IsSnoozed = isSnoozed;
                await _customerRepository.SaveAsync();

                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!string.IsNullOrEmpty(userId))
                {
                    var statusStr = isSnoozed ? "Snoozed" : "Un-Snoozed";
                    var log = new UserActivityLog
                    {
                        AppUserId = userId,
                        ActionType = isSnoozed ? "Snooze Marked" : "Un-Snoozed Marked",
                        EntityName = "Customer",
                        EntityId = id.ToString(),
                        Description = $"Customer marked as {statusStr}. (Customer ID: {id})"
                    };
                    await _activityLogRepository.AddAsync(log);
                    await _activityLogRepository.SaveAsync();
                }
            }

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success = true, isSnoozed = isSnoozed });
            }

            TempData["SuccessMessage"] = isSnoozed ? "Customer has been marked as Snoozed." : "Customer is no longer Snoozed.";
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }
            return RedirectToAction(nameof(Details), new { id = id });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateLevel(int id, string level)
        {
            var customer = await _customerRepository.GetFirstOrDefaultAsync(c => c.Id == id);
            if (customer != null)
            {
                string? oldLevel = customer.Level;
                customer.Level = level;
                
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!string.IsNullOrEmpty(userId) && oldLevel != level)
                {
                    var log = new UserActivityLog
                    {
                        AppUserId = userId,
                        ActionType = "Customer Level Edit",
                        EntityName = "Customer",
                        EntityId = id.ToString(),
                        Description = $"(Customer ID: {id}) Edited Updated Fields:\nLevel: '{oldLevel}' -> '{level}'"
                    };
                    await _activityLogRepository.AddAsync(log);
                }
                
                await _customerRepository.SaveAsync();
                await _activityLogRepository.SaveAsync();
                return Json(new { success = true, newLevel = level });
            }
            return Json(new { success = false, message = "Customer not found" });
        }
    }
}
