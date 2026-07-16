using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CRMProject.Repositories;
using CRMProject.Models;
using System.Threading.Tasks;

namespace CRMProject.Controllers
{
    [Authorize]
    public class SalesmanTruckController : Controller
    {
        private readonly IRepository<SalesmanTruck> _repository;

        public SalesmanTruckController(IRepository<SalesmanTruck> repository)
        {
            _repository = repository;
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
                _repository.Update(model);
                await _repository.SaveAsync();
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
                _repository.Remove(model);
                await _repository.SaveAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
