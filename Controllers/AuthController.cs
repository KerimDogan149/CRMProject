using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using CRMProject.Repositories;
using CRMProject.Models;
using CRMProject.ViewModels;
using Microsoft.AspNetCore.Identity;

namespace CRMProject.Controllers
{
    public class AuthController : Controller
    {
        private readonly IRepository<AppUser> _userRepository;

        public AuthController(IRepository<AppUser> userRepository)
        {
            _userRepository = userRepository;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userRepository.GetFirstOrDefaultAsync(u => u.Email == model.Email);

                if (user != null)
                {
                    bool isValid = false;
                    var hasher = new PasswordHasher<AppUser>();
                    
                    // Eğer şifre düz metinse (hashlenmemişse) ve doğruysa, hashleyip kaydet
                    if (user.Password != null && !user.Password.StartsWith("AQAAAA"))
                    {
                        if (user.Password == model.Password)
                        {
                            isValid = true;
                            user.Password = hasher.HashPassword(user, model.Password);
                            _userRepository.Update(user);
                            await _userRepository.SaveAsync();
                        }
                    }
                    else if (user.Password != null)
                    {
                        // Şifre zaten hashlenmişse, doğrula
                        var result = hasher.VerifyHashedPassword(user, user.Password, model.Password);
                        isValid = result == PasswordVerificationResult.Success || result == PasswordVerificationResult.SuccessRehashNeeded;
                    }

                    if (isValid)
                    {
                        var claims = new List<Claim>
                        {
                            new Claim(ClaimTypes.NameIdentifier, user.Id),
                            new Claim(ClaimTypes.Name, user.FirstName ?? user.Email),
                            new Claim(ClaimTypes.Email, user.Email),
                            new Claim(ClaimTypes.Role, user.Role ?? "Worker")
                        };

                        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                        var principal = new ClaimsPrincipal(identity);

                        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, new AuthenticationProperties
                        {
                            IsPersistent = model.RememberMe
                        });

                        return RedirectToAction("Index", "Home");
                    }
                }

                ModelState.AddModelError("", "Invalid email or password");
            }

            return View(model);
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }
        
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
