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

namespace CRMProject.Controllers
{
    [Authorize]
    public class CustomerController : Controller
    {
        private readonly IRepository<Customer> _customerRepository;
        private readonly IRepository<CustomerNote> _noteRepository;

        public CustomerController(IRepository<Customer> customerRepository, IRepository<CustomerNote> noteRepository)
        {
            _customerRepository = customerRepository;
            _noteRepository = noteRepository;
        }

        public async Task<IActionResult> Index(int page = 1)
        {
            int pageSize = 50;
            var allCustomers = (await _customerRepository.GetAllAsync()).OrderByDescending(c => c.Id).ToList();
            
            int totalCount = allCustomers.Count;
            var pagedCustomers = allCustomers.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            
            ViewBag.TotalCount = totalCount;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            
            return View(pagedCustomers);
        }

        public async Task<IActionResult> Details(int id)
        {
            var customer = await _customerRepository.GetFirstOrDefaultAsync(c => c.Id == id, "Notes.AppUser,Reminders.AppUser,Termins.AppUser,Termins.SalesmanTruck");
            if (customer == null) return NotFound();

            var query = _customerRepository.GetQueryable();
            var prevId = await query.Where(c => c.Id < id).OrderByDescending(c => c.Id).Select(c => (int?)c.Id).FirstOrDefaultAsync();
            var nextId = await query.Where(c => c.Id > id).OrderBy(c => c.Id).Select(c => (int?)c.Id).FirstOrDefaultAsync();
            
            ViewBag.PrevId = prevId;
            ViewBag.NextId = nextId;

            return View(customer);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Customer customer)
        {
            if (ModelState.IsValid)
            {
                await _customerRepository.AddAsync(customer);
                await _customerRepository.SaveAsync();
                TempData["SuccessMessage"] = "Müşteri başarıyla eklendi.";
                return RedirectToAction(nameof(Index));
            }
            return View(customer);
        }

        [HttpPost]
        public async Task<IActionResult> AddNote(int customerId, string noteText)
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
                await _noteRepository.SaveAsync();
            }
            return RedirectToAction(nameof(Details), new { id = customerId });
        }

        [HttpPost]
        public async Task<IActionResult> EditNote(int noteId, int customerId, string updatedText)
        {
            var note = await _noteRepository.GetFirstOrDefaultAsync(n => n.Id == noteId);
            if (note != null && !string.IsNullOrWhiteSpace(updatedText))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                // Sadece notu yazan kişi kendi notunu düzenleyebilir
                if (note.AppUserId == userId)
                {
                    note.NoteText = updatedText;
                    await _noteRepository.SaveAsync();
                }
            }
            return RedirectToAction(nameof(Details), new { id = customerId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteNote(int noteId, int customerId)
        {
            var note = await _noteRepository.GetFirstOrDefaultAsync(n => n.Id == noteId);
            if (note != null)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                // Admin silebilir veya notu yazan kişi silebilir
                if (User.IsInRole("Admin") || note.AppUserId == userId)
                {
                    _noteRepository.Remove(note);
                    await _noteRepository.SaveAsync();
                }
            }
            return RedirectToAction(nameof(Details), new { id = customerId });
        }

        [HttpGet]
        public IActionResult ImportExcel()
        {
            return View();
        }

        [HttpPost]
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
                    var rows = worksheet.RangeUsed().RowsUsed().Skip(1); // Skip header

                    foreach (var row in rows)
                    {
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
                            HomePhone = row.Cell(9)?.Value.ToString(),
                            CellPhone = row.Cell(10)?.Value.ToString(),
                            Directory = row.Cell(11)?.Value.ToString(),
                            PassedBy = row.Cell(12)?.Value.ToString()
                        };
                        await _customerRepository.AddAsync(customer);
                    }
                    await _customerRepository.SaveAsync();
                    
                    TempData["SuccessMessage"] = "Müşteriler başarıyla içe aktarıldı.";
                    return RedirectToAction(nameof(Index));
                }
                catch (System.Exception ex)
                {
                    ModelState.AddModelError("", "Excel yüklenirken bir hata oluştu: " + ex.Message);
                }
            }
            else
            {
                ModelState.AddModelError("", "Lütfen geçerli bir Excel dosyası seçin.");
            }
            
            return View();
        }
    }
}
