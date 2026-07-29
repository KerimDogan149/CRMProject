using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CRMProject.Repositories;
using CRMProject.Models;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Threading.Tasks;
using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;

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

        public IActionResult Calendar()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetCalendarEvents(string start, string end)
        {
            try
            {
                var query = _terminRepository.GetQueryable()
                    .Include(t => t.Customer)
                    .Include(t => t.AppUser)
                    .Include(t => t.SalesmanTruck)
                    .AsQueryable();

                if (DateTime.TryParse(start, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime startDate) &&
                    DateTime.TryParse(end, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime endDate))
                {
                    // EF Core SQLite Tarih Çeviri Hata Çözümü:
                    // SQLite tarihleri metin olarak (boşluklu veya T harfli) sakladığı için
                    // direkt (t => t.TerminDate >= startDate) yapmak string eşleşmesinde hataya neden oluyordu (Space vs T ascıı kavgası).
                    // Ancak .Date özelliğini kullanırsak EF Core bunu SQLite'ın yerleşik date() fonksiyonuna çevirir.
                    // date('2026-07-21 00:00:00') -> '2026-07-21'
                    // Böylece T veya boşluk sorunu kalmaz, kusursuz SQL filtrelemesi çalışır!
                    
                    DateTime filterStart = startDate.Date.AddDays(-2);
                    DateTime filterEnd = endDate.Date.AddDays(2);
                    
                    query = query.Where(t => t.TerminDate.Date >= filterStart.Date && t.TerminDate.Date <= filterEnd.Date);
                }

                var termins = await query
                    .ToListAsync();

            var events = termins.Select(t => new
            {
                id = t.Id,
                title = $"{t.Customer?.FirstName} {t.Customer?.LastName}",
                start = t.TerminDate.Add(t.TerminTime).ToString("yyyy-MM-ddTHH:mm:ss"),
                // Varsayılan 1 saatlik süre gece yarısını geçip yan sütuna taşmasın diye,
                // bitiş saatini zorla aynı günün 23:59:59'u olarak ayarlıyoruz.
                end = t.TerminDate.Date.AddHours(23).AddMinutes(59).AddSeconds(59).ToString("yyyy-MM-ddTHH:mm:ss"),
                allDay = false,
                display = "block",
                url = Url.Action("Details", "Customer", new { id = t.CustomerId }),
                backgroundColor = "rgba(13, 202, 240, 0.15)", // Theme info box
                borderColor = "#0dcaf0", // Theme info border
                textColor = "#22d3ee", // Theme info text
                extendedProps = new
                {
                    worker = t.AppUser?.FirstName + " " + t.AppUser?.LastName,
                    salesman = t.SalesmanTruck != null ? $"{t.SalesmanTruck.FirstName} {t.SalesmanTruck.LastName}" : "Unassigned",
                    cityStateZip = t.UseAccountLocation 
                        ? $"{t.Customer?.City}, {t.Customer?.State} {t.Customer?.ZipCode}".Trim(',', ' ')
                        : $"{t.OtherCity}, {t.OtherState} {t.OtherZipCode}".Trim(',', ' '),
                    note = t.Note,
                    result = string.IsNullOrEmpty(t.TerminResult) ? "Waiting" : t.TerminResult
                }
            });

                return Json(events);
            }
            catch (Exception ex)
            {
                return BadRequest("Date parsing error: " + ex.Message);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Create(int customerId, string returnUrl = null)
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
            
            ViewBag.ReturnUrl = returnUrl;
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Create(Termin model, [FromForm] string? customerAddress, [FromForm] string? customerCity, [FromForm] string? customerState, [FromForm] string? customerZip, string returnUrl = null)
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
                if (!string.IsNullOrEmpty(returnUrl)) return Redirect(returnUrl);
                return RedirectToAction("Details", "Customer", new { id = model.CustomerId });
            }

            var customer = await _customerRepository.GetFirstOrDefaultAsync(c => c.Id == model.CustomerId);
            string addressText = customer != null ? $"{customer.Address} {customer.City} {customer.State} {customer.ZipCode}" : "";
            ViewBag.CustomerName = customer != null ? $"{customer.FirstName} {customer.LastName} - {customer.Company}" : "";
            ViewBag.CustomerAddress = addressText;
            
            var trucks = await _truckRepository.GetAllAsync();
            ViewBag.Trucks = trucks.OrderBy(t => t.FirstName).ToList();
            
            ViewBag.ReturnUrl = returnUrl;
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, string returnUrl = null)
        {
            var termin = await _terminRepository.GetFirstOrDefaultAsync(t => t.Id == id, "Customer");
            if (termin == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (termin.AppUserId != userId) 
            {
                if (!string.IsNullOrEmpty(returnUrl)) return Redirect(returnUrl);
                return RedirectToAction("Details", "Customer", new { id = termin.CustomerId });
            }

            var trucks = await _truckRepository.GetAllAsync();
            ViewBag.Trucks = trucks.OrderBy(t => t.FirstName).ToList();
            
            var customer = termin.Customer;
            ViewBag.CustomerName = $"{customer.FirstName} {customer.LastName} - {customer.Company}";
            
            ViewBag.CustAddr = customer.Address;
            ViewBag.CustCity = customer.City;
            ViewBag.CustState = customer.State;
            ViewBag.CustZip = customer.ZipCode;

            ViewBag.ReturnUrl = returnUrl;

            return View(termin);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(Termin model, [FromForm] string? customerAddress, [FromForm] string? customerCity, [FromForm] string? customerState, [FromForm] string? customerZip, string returnUrl = null)
        {
            var termin = await _terminRepository.GetFirstOrDefaultAsync(t => t.Id == model.Id);
            if (termin == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (termin.AppUserId != userId) 
            {
                if (!string.IsNullOrEmpty(returnUrl)) return Redirect(returnUrl);
                return RedirectToAction("Details", "Customer", new { id = termin.CustomerId });
            }

            if (model.UseAccountLocation)
            {
                var cust = await _customerRepository.GetFirstOrDefaultAsync(c => c.Id == termin.CustomerId);
                if (cust != null)
                {
                    cust.Address = customerAddress;
                    cust.City = customerCity;
                    cust.State = customerState;
                    cust.ZipCode = customerZip;
                    _customerRepository.Update(cust);
                }
            }

            termin.TerminDate = model.TerminDate;
            termin.TerminTime = model.TerminTime;
            termin.Note = model.Note;
            termin.UseAccountLocation = model.UseAccountLocation;
            termin.OtherAddress = model.OtherAddress;
            termin.OtherCity = model.OtherCity;
            termin.OtherState = model.OtherState;
            termin.OtherZipCode = model.OtherZipCode;
            termin.SalesmanTruckId = model.SalesmanTruckId;
            termin.TerminResult = model.TerminResult;
            termin.UpdatedAt = DateTime.Now;

            await _terminRepository.SaveAsync();

            if (!string.IsNullOrEmpty(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction("Details", "Customer", new { id = termin.CustomerId });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, string returnUrl = null)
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

            if (!string.IsNullOrEmpty(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction("Details", "Customer", new { id = customerId });
        }
    }
}

