using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CRMProject.Repositories;
using CRMProject.Models;
using System.Threading.Tasks;
using System.Security.Claims;

namespace CRMProject.Controllers
{
    [Authorize]
    public class SalesmanTruckController : Controller
    {
        private readonly IRepository<SalesmanTruck> _repository;
        private readonly IRepository<UserActivityLog> _activityLogRepository;

        public SalesmanTruckController(IRepository<SalesmanTruck> repository, IRepository<UserActivityLog> activityLogRepository)
        {
            _repository = repository;
            _activityLogRepository = activityLogRepository;
        }

        public async Task<IActionResult> Index(int page = 1)
        {
            int pageSize = 50;
            var list = (await _repository.GetAllAsync()).OrderByDescending(x => x.Id).ToList();
            
            int totalCount = list.Count;
            var pagedList = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            
            ViewBag.TotalCount = totalCount;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            return View(pagedList);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(SalesmanTruck model)
        {
            if (ModelState.IsValid)
            {
                await _repository.AddAsync(model);
                await _repository.SaveAsync();

                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (userId != null)
                {
                    var log = new UserActivityLog
                    {
                        AppUserId = userId,
                        ActionType = "Add Salesman Truck",
                        EntityName = "SalesmanTruck",
                        EntityId = model.Id.ToString(),
                        Description = $"New Salesman Truck Created: (ID: {model.Id}) {model.FirstName} {model.LastName}"
                    };
                    await _activityLogRepository.AddAsync(log);
                    await _activityLogRepository.SaveAsync();
                }

                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var model = await _repository.GetFirstOrDefaultAsync(x => x.Id == id);
            if (model == null) return NotFound();
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(SalesmanTruck model)
        {
            if (ModelState.IsValid)
            {
                var existingTruck = await _repository.GetFirstOrDefaultAsync(x => x.Id == model.Id);
                if (existingTruck == null) return NotFound();

                var changes = new System.Collections.Generic.List<string>();

                if (existingTruck.FirstName != model.FirstName)
                {
                    changes.Add($"First Name: '{existingTruck.FirstName}' -> '{model.FirstName}'");
                    existingTruck.FirstName = model.FirstName;
                }
                
                if (existingTruck.LastName != model.LastName)
                {
                    changes.Add($"Last Name: '{existingTruck.LastName}' -> '{model.LastName}'");
                    existingTruck.LastName = model.LastName;
                }

                if (changes.Any())
                {
                    _repository.Update(existingTruck);
                    await _repository.SaveAsync();

                    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (userId != null)
                    {
                        var log = new UserActivityLog
                        {
                            AppUserId = userId,
                            ActionType = "Edit Salesman Truck",
                            EntityName = "SalesmanTruck",
                            EntityId = existingTruck.Id.ToString(),
                            Description = $"Salesman Truck Edited (ID: {existingTruck.Id})\nChanges:\n" + string.Join("\n", changes)
                        };
                        await _activityLogRepository.AddAsync(log);
                        await _activityLogRepository.SaveAsync();
                    }
                }
                
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var model = await _repository.GetFirstOrDefaultAsync(x => x.Id == id);
            if (model != null)
            {
                try
                {
                    _repository.Remove(model);
                    await _repository.SaveAsync();

                    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (userId != null)
                    {
                        var log = new UserActivityLog
                        {
                            AppUserId = userId,
                            ActionType = "Delete Salesman Truck",
                            EntityName = "SalesmanTruck",
                            EntityId = model.Id.ToString(),
                            Description = $"Salesman Truck Deleted (ID: {model.Id})\nName: {model.FirstName} {model.LastName}"
                        };
                        await _activityLogRepository.AddAsync(log);
                        await _activityLogRepository.SaveAsync();
                    }
                }
                catch (Microsoft.EntityFrameworkCore.DbUpdateException)
                {
                    TempData["ErrorMessage"] = "This Salesman/Truck cannot be deleted because it is currently assigned to one or more Termins.";
                }
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
