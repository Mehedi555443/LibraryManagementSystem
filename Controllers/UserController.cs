using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services;
using LibraryManagementSystem.Services.Interfaces;
using LibraryManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace LibraryManagementSystem.Controllers
{
    [Authorize]
    public class UserController : Controller
    {
        private readonly UserService _userService;
        private readonly RoleService _roleService;
        private readonly DepartmentService _departmentService;
        private readonly RecommendationService _recommendationService;
        private readonly IReservationService _reservationService;
        private readonly ILoanService _loanService;
        private readonly BulkUserImportService _bulkUserImportService;

        public UserController(
            UserService userService,
            RoleService roleService,
            DepartmentService departmentService,
            RecommendationService recommendationService,
            IReservationService reservationService,
            ILoanService loanService,
            BulkUserImportService bulkUserImportService)
        {
            _userService = userService;
            _roleService = roleService;
            _departmentService = departmentService;
            _recommendationService = recommendationService;
            _reservationService = reservationService;
            _loanService = loanService;
            _bulkUserImportService = bulkUserImportService;
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index()
            => View(await _userService.GetAllUsersAsync());

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            var model = new UserViewModel();
            await LoadDropdownsAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(UserViewModel model)
        {
            model.UniversityId = model.UniversityId.Trim();
            model.Name = model.Name.Trim();
            model.Email = model.Email.Trim();
            model.Phone = model.Phone.Trim();

            if (await _userService.EmailExistsAsync(model.Email))
                ModelState.AddModelError("Email", "Email already exists.");

            if (await _userService.UniversityIdExistsAsync(model.UniversityId))
                ModelState.AddModelError("UniversityId", "University ID already exists.");

            await ValidateUserAssignmentsAsync(model.RoleId, model.DepartmentId);

            if (!ModelState.IsValid)
            {
                await LoadDropdownsAsync(model);
                return View(model);
            }

            var hasher = new PasswordHasher<User>();
            var user = new User
            {
                UniversityId = model.UniversityId,
                Name = model.Name,
                Email = model.Email,
                Phone = model.Phone,
                RoleId = model.RoleId,
                DepartmentId = model.DepartmentId,
                IsActive = true,
                MustChangePassword = true,
                CreatedAt = DateTime.UtcNow
            };
            user.PasswordHash = hasher.HashPassword(user, model.Password);

            await _userService.CreateUserAsync(user);
            TempData["Success"] = "User created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _userService.GetUserByIdAsync(id); if (user is null) return NotFound();
            var model = new UserEditViewModel { UserId = user.UserId, UniversityId = user.UniversityId, Name = user.Name, Email = user.Email, Phone = user.Phone, RoleId = user.RoleId, DepartmentId = user.DepartmentId, IsActive = user.IsActive };
            await LoadDropdownsAsync(model); return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(UserEditViewModel model)
        {
            model.UniversityId = model.UniversityId.Trim();
            model.Name = model.Name.Trim();
            model.Email = model.Email.Trim();
            model.Phone = model.Phone.Trim();

            if (await _userService.EmailExistsAsync(model.Email, model.UserId)) ModelState.AddModelError("Email", "Email already exists.");
            if (await _userService.UniversityIdExistsAsync(model.UniversityId, model.UserId)) ModelState.AddModelError("UniversityId", "University ID already exists.");
            await ValidateUserAssignmentsAsync(model.RoleId, model.DepartmentId);
            if (!ModelState.IsValid) { await LoadDropdownsAsync(model); return View(model); }
            var user = await _userService.GetUserByIdAsync(model.UserId); if (user is null) return NotFound();
            user.UniversityId = model.UniversityId; user.Name = model.Name; user.Email = model.Email; user.Phone = model.Phone; user.RoleId = model.RoleId; user.DepartmentId = model.DepartmentId; user.IsActive = model.IsActive; user.UpdatedAt = DateTime.UtcNow;
            await _userService.UpdateUserAsync(user); TempData["Success"] = "User updated successfully."; return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (id == currentUserId) { TempData["Error"] = "You cannot delete your own account."; return RedirectToAction(nameof(Index)); }
            var (success, message) = await _userService.DeleteUserAsync(id);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public IActionResult ImportUsers() => View(new BulkUserImportViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ImportUsers(BulkUserImportViewModel model, CancellationToken cancellationToken)
        {
            if (model.File is null || model.File.Length == 0) ModelState.AddModelError("File", "Choose a non-empty CSV file.");
            else if (!Path.GetExtension(model.File.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase)) ModelState.AddModelError("File", "Only .csv files are supported.");
            else if (model.File.Length > 10 * 1024 * 1024) ModelState.AddModelError("File", "The CSV file must not exceed 10 MB.");
            if (!ModelState.IsValid) return View(model);
            await using var stream = model.File!.OpenReadStream();
            ViewBag.ImportType = model.ImportType;
            return View("ImportSummary", await _bulkUserImportService.ImportAsync(stream, model.ImportType, cancellationToken));
        }

        [Authorize(Roles = "Admin")]
        public IActionResult DownloadUserTemplate(BulkUserImportType importType)
        {
            var template = importType == BulkUserImportType.Student
                ? "StudentId,Name,Email,Department\r\n221001,Omar Faruk,omar@diu.edu.bd,CSE\r\n"
                : "EmployeeId,Name,Email\r\nL001,Rahman,rahman@diu.edu.bd\r\n";
            return File(System.Text.Encoding.UTF8.GetBytes(template), "text/csv", $"{importType.ToString().ToLowerInvariant()}-users-template.csv");
        }

        [Authorize(Roles = "User")]
        public async Task<IActionResult> Dashboard()
        {
            var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            
            // Get data using services
            var loans = await _loanService.GetMyLoansAsync(id);
            var reservations = await _reservationService.GetMyReservationsAsync(id);
            var fines = await _userService.GetMyFinesAsync(id);
            var recommendations = await _recommendationService.GetRecommendationsAsync(id);

            return View(new UserDashboardViewModel
            {
                Loans = loans.ToList(),
                Reservations = reservations.ToList(),
                Fines = fines.ToList(),
                RecommendedBooks = recommendations
            });
        }

        private async Task LoadDropdownsAsync(UserViewModel model)
        {
            model.Roles = (await _roleService.GetAllRolesAsync())
                .Select(r => new SelectListItem { Value = r.RoleId.ToString(), Text = r.RoleName })
                .ToList();

            model.Departments = (await _departmentService.GetAllDepartmentsAsync())
                .Select(d => new SelectListItem { Value = d.DepartmentId.ToString(), Text = d.DepartmentName })
                .ToList();
        }

        private async Task LoadDropdownsAsync(UserEditViewModel model)
        {
            model.Roles = (await _roleService.GetAllRolesAsync()).Select(r => new SelectListItem { Value = r.RoleId.ToString(), Text = r.RoleName }).ToList();
            model.Departments = (await _departmentService.GetAllDepartmentsAsync()).Select(d => new SelectListItem { Value = d.DepartmentId.ToString(), Text = d.DepartmentName }).ToList();
        }

        private async Task ValidateUserAssignmentsAsync(int roleId, int? departmentId)
        {
            var role = await _roleService.GetRoleByIdAsync(roleId);
            if (role is null)
                ModelState.AddModelError("RoleId", "Select a valid role.");

            if (departmentId.HasValue && await _departmentService.GetDepartmentByIdAsync(departmentId.Value) is null)
                ModelState.AddModelError("DepartmentId", "Select a valid department.");

            if (role is not null && role.RoleName != "Admin" && !departmentId.HasValue)
                ModelState.AddModelError("DepartmentId", "Department is required for non-admin users.");
        }
    }
}
