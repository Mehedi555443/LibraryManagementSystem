using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services;
using LibraryManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace LibraryManagementSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserService _userService;
        private readonly DepartmentService _departmentService;

        public AccountController(UserService userService, DepartmentService departmentService)
        {
            _userService = userService;
            _departmentService = departmentService;
        }

        public IActionResult Login() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userService.GetUserByEmailAsync(model.Email);

            if (user == null)
            {
                ModelState.AddModelError("", "Invalid email or password.");
                return View(model);
            }

            if (!user.IsActive)
            {
                ModelState.AddModelError("", "Your account is inactive.");
                return View(model);
            }

            if (!_userService.VerifyPassword(user, model.Password))
            {
                ModelState.AddModelError("", "Invalid email or password.");
                return View(model);
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new(ClaimTypes.Name, user.Name),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Role, user.Role.RoleName)
            };

            var principal = new ClaimsPrincipal(
                new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties { IsPersistent = model.RememberMe });

            if (user.MustChangePassword)
                return RedirectToAction("ChangePassword");

            return user.Role.RoleName switch
            {
                "Admin" or "Librarian" => RedirectToAction("Index", "Dashboard"),
                _ => RedirectToAction("Index", "Home")
            };
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        [Authorize]
        public IActionResult ChangePassword() => View();

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = await _userService.GetUserByIdAsync(userId);
            if (user == null) return NotFound();

            if (!_userService.VerifyPassword(user, model.CurrentPassword))
            {
                ModelState.AddModelError("CurrentPassword", "Current password is incorrect.");
                return View(model);
            }

            var hasher = new PasswordHasher<User>();
            user.PasswordHash = hasher.HashPassword(user, model.NewPassword);
            user.MustChangePassword = false;
            user.UpdatedAt = DateTime.UtcNow;

            await _userService.UpdateUserAsync(user);
            TempData["Success"] = "Password changed successfully.";
            return user.Role.RoleName switch
            {
                "User" => RedirectToAction("Index", "Home"),
                _ => RedirectToAction("Index", "Dashboard")
            };
        }

        public IActionResult AccessDenied() => View();

        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = await _userService.GetUserByIdAsync(id);
            return View(user);
        }

        [Authorize]
        public async Task<IActionResult> EditProfile()
        {
            var user = await CurrentUserAsync(); if (user is null) return NotFound();
            var model = new ProfileEditViewModel { UniversityId = user.UniversityId, Name = user.Name, Email = user.Email, Phone = user.Phone, DepartmentId = user.DepartmentId };
            await LoadDepartmentsAsync(model); return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize]
        public async Task<IActionResult> EditProfile(ProfileEditViewModel model)
        {
            var user = await CurrentUserAsync(); if (user is null) return NotFound();
            if (await _userService.EmailExistsAsync(model.Email, user.UserId)) ModelState.AddModelError("Email", "Email already belongs to another account.");
            if (await _userService.UniversityIdExistsAsync(model.UniversityId, user.UserId)) ModelState.AddModelError("UniversityId", "This ID already belongs to another account.");
            if (!ModelState.IsValid) { await LoadDepartmentsAsync(model); return View(model); }
            var updatedUser = await _userService.UpdateProfileAsync(user.UserId, model.UniversityId, model.Name, model.Email, model.Phone, model.DepartmentId);
            if (updatedUser is null) return NotFound();
            await RefreshIdentityAsync(updatedUser); TempData["Success"] = "Your profile was updated successfully."; return RedirectToAction(nameof(Profile));
        }

        private async Task<User?> CurrentUserAsync() => await _userService.GetUserByIdAsync(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
        private async Task LoadDepartmentsAsync(ProfileEditViewModel model) => model.Departments = (await _departmentService.GetAllDepartmentsAsync()).Select(d => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem { Value = d.DepartmentId.ToString(), Text = d.DepartmentName }).ToList();
        private async Task RefreshIdentityAsync(User user)
        {
            var claims = new[] { new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()), new Claim(ClaimTypes.Name, user.Name), new Claim(ClaimTypes.Email, user.Email), new Claim(ClaimTypes.Role, user.Role.RoleName) };
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
        }
    }
}
