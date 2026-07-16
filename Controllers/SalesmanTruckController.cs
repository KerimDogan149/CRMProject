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

        public async Task<IActionResult> Index()
        {
            var list = await _repository.GetAllAsync();
            return View(list);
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
