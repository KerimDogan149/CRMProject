using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CRMProject.Repositories;
using CRMProject.Models;
using System.Security.Claims;
using System.Threading.Tasks;
using System;
using System.Linq;

namespace CRMProject.Controllers
{
    [Authorize]
    public class TerminController : Controller
    {
        private readonly IRepository<Termin> _terminRepository;
        private readonly IRepository<Customer> _customerRepository;
        private readonly IRepository<SalesmanTruck> _truckRepository;

        public TerminController(
            IRepository<Termin> terminRepository, 
            IRepository<Customer> customerRepository,
            IRepository<SalesmanTruck> truckRepository)
        {
            _terminRepository = terminRepository;
            _customerRepository = customerRepository;
            _truckRepository = truckRepository;
        }

        [HttpGet]
        public async Task<IActionResult> Create(int customerId)
        {
            var customer = await _customerRepository.GetFirstOrDefaultAsync(c => c.Id == customerId);
            if (customer == null) return NotFound();

            var trucks = await _truckRepository.GetAllAsync();
            ViewBag.Trucks = trucks.OrderBy(t => t.FirstName).ToList();
            
            // Format customer full address for maps
            string addressText = $"{customer.Address} {customer.City} {customer.State} {customer.ZipCode}";
            ViewBag.CustomerName = $"{customer.FirstName} {customer.LastName} - {customer.Company}";
            
            ViewBag.CustAddr = customer.Address;
            ViewBag.CustCity = customer.City;
            ViewBag.CustState = customer.State;
            ViewBag.CustZip = customer.ZipCode;
            
            var model = new Termin
            {
                CustomerId = customerId,
                TerminDate = DateTime.Today,
                TerminTime = DateTime.Now.TimeOfDay,
                UseAccountLocation = true
            };
            
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Create(Termin model, [FromForm] string? customerAddress, [FromForm] string? customerCity, [FromForm] string? customerState, [FromForm] string? customerZip)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            model.AppUserId = userId!;
            model.CreatedAt = DateTime.Now;

            ModelState.Remove("AppUser");
            ModelState.Remove("Customer");
            ModelState.Remove("AppUserId");
            ModelState.Remove("SalesmanTruck");

            if (ModelState.IsValid)
            {
                if (model.UseAccountLocation)
                {
                    var cust = await _customerRepository.GetFirstOrDefaultAsync(c => c.Id == model.CustomerId);
                    if (cust != null)
                    {
                        cust.Address = customerAddress;
                        cust.City = customerCity;
                        cust.State = customerState;
                        cust.ZipCode = customerZip;
                        await _customerRepository.SaveAsync();
                    }
                }

                await _terminRepository.AddAsync(model);
                await _terminRepository.SaveAsync();
                return RedirectToAction("Details", "Customer", new { id = model.CustomerId });
            }

            var customer = await _customerRepository.GetFirstOrDefaultAsync(c => c.Id == model.CustomerId);
            string addressText = customer != null ? $"{customer.Address} {customer.City} {customer.State} {customer.ZipCode}" : "";
            ViewBag.CustomerName = customer != null ? $"{customer.FirstName} {customer.LastName} - {customer.Company}" : "";
            ViewBag.CustomerAddress = addressText;
            
            var trucks = await _truckRepository.GetAllAsync();
            ViewBag.Trucks = trucks.OrderBy(t => t.FirstName).ToList();
            
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var termin = await _terminRepository.GetFirstOrDefaultAsync(t => t.Id == id, "Customer");
            if (termin == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (termin.AppUserId != userId) 
                return RedirectToAction("Details", "Customer", new { id = termin.CustomerId });

            var trucks = await _truckRepository.GetAllAsync();
            ViewBag.Trucks = trucks.OrderBy(t => t.FirstName).ToList();
            
            var customer = termin.Customer;
            ViewBag.CustomerName = $"{customer.FirstName} {customer.LastName} - {customer.Company}";
            
            ViewBag.CustAddr = customer.Address;
            ViewBag.CustCity = customer.City;
            ViewBag.CustState = customer.State;
            ViewBag.CustZip = customer.ZipCode;
            
            return View(termin);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(Termin model, [FromForm] string? customerAddress, [FromForm] string? customerCity, [FromForm] string? customerState, [FromForm] string? customerZip)
        {
            var termin = await _terminRepository.GetFirstOrDefaultAsync(t => t.Id == model.Id);
            if (termin == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (termin.AppUserId != userId) 
                return RedirectToAction("Details", "Customer", new { id = termin.CustomerId });

            if (model.UseAccountLocation)
            {
                var cust = await _customerRepository.GetFirstOrDefaultAsync(c => c.Id == termin.CustomerId);
                if (cust != null)
                {
                    cust.Address = customerAddress;
                    cust.City = customerCity;
                    cust.State = customerState;
                    cust.ZipCode = customerZip;
                    await _customerRepository.SaveAsync();
                }
            }

            termin.UseAccountLocation = model.UseAccountLocation;
            termin.OtherAddress = model.OtherAddress;
            termin.OtherCity = model.OtherCity;
            termin.OtherState = model.OtherState;
            termin.OtherZipCode = model.OtherZipCode;
            termin.TerminDate = model.TerminDate;
            termin.TerminTime = model.TerminTime;
            termin.Note = model.Note;
            termin.SalesmanTruckId = model.SalesmanTruckId;
            termin.UpdatedAt = DateTime.Now;

            await _terminRepository.SaveAsync();

            return RedirectToAction("Details", "Customer", new { id = termin.CustomerId });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var termin = await _terminRepository.GetFirstOrDefaultAsync(t => t.Id == id);
            if (termin == null) return NotFound();

            var customerId = termin.CustomerId;
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            if (termin.AppUserId == userId)
            {
                _terminRepository.Remove(termin);
                await _terminRepository.SaveAsync();
            }

            return RedirectToAction("Details", "Customer", new { id = customerId });
        }
    }
}
