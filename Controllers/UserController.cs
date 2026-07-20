using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CRMProject.Repositories;
using CRMProject.Models;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;

namespace CRMProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UserController : Controller
    {
        private readonly IRepository<AppUser> _userRepository;

        public UserController(IRepository<AppUser> userRepository)
        {
            _userRepository = userRepository;
        }

        public async Task<IActionResult> Index(int page = 1)
        {
            int pageSize = 50;
            var users = (await _userRepository.GetAllAsync()).OrderByDescending(u => u.Id).ToList();
            
            int totalCount = users.Count;
            var pagedUsers = users.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            
            ViewBag.TotalCount = totalCount;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            return View(pagedUsers);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(AppUser user)
        {
            if (ModelState.IsValid)
            {
                var hasher = new PasswordHasher<AppUser>();
                if (!string.IsNullOrEmpty(user.Password))
                {
                    user.Password = hasher.HashPassword(user, user.Password);
                }
                
                await _userRepository.AddAsync(user);
                await _userRepository.SaveAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(user);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var user = await _userRepository.GetFirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();
            
            // Kullanıcı düzenleme ekranında şifre hash'ini görmesin diye boşaltıyoruz.
            user.Password = ""; 
            return View(user);
        }

        [HttpPost]
        public async Task<IActionResult> EditProfile(AppUser user)
        {
            ModelState.Remove("Password");
            
            if (ModelState.IsValid)
            {
                var existingUser = await _userRepository.GetFirstOrDefaultAsync(u => u.Id == user.Id);
                if (existingUser != null)
                {
                    existingUser.FirstName = user.FirstName;
                    existingUser.LastName = user.LastName;
                    existingUser.Email = user.Email;
                    existingUser.Role = user.Role;
                    
                    _userRepository.Update(existingUser);
                    await _userRepository.SaveAsync();
                    return RedirectToAction(nameof(Index));
                }
            }
            return View("Edit", user);
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(string id, string newPassword)
        {
            if (string.IsNullOrEmpty(newPassword))
            {
                return RedirectToAction("Edit", new { id = id });
            }

            var existingUser = await _userRepository.GetFirstOrDefaultAsync(u => u.Id == id);
            if (existingUser != null)
            {
                var hasher = new PasswordHasher<AppUser>();
                existingUser.Password = hasher.HashPassword(existingUser, newPassword);
                
                _userRepository.Update(existingUser);
                await _userRepository.SaveAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
