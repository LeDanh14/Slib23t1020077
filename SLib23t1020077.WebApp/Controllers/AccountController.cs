using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23t1020077.BusinessLayer;

namespace SLib23t1020077.WebApp.Controllers
{
    [Authorize]
    public class AccountController(EmployeeService _employeeService) : Controller
    {
        /// <summary>
        /// Giao diện đăng nhập
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        /// <summary>
        /// Xử lý đăng nhập
        /// </summary>
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            ViewBag.UserName = username;

            // Kiểm tra thông tin đăng nhập qua EmployeeService
            var employee = await _employeeService.AuthenticateAsync(username, password);
            if (employee == null)
            {
                ModelState.AddModelError("Error", "Tên đăng nhập hoặc mật khẩu không đúng");
                return View();
            }

            // Tạo thông tin của người dùng để ghi trong "giấy chứng nhận"
            WebUserData userData = new WebUserData
            {
                UserId = employee.EmployeeId.ToString(),
                UserName = employee.Email,
                DisplayName = employee.FullName,
                Email = employee.Email,
                Roles = employee.SelectedRoles
            };

            // Tạo ra giấy chứng nhận
            var principal = userData.CreatePrincipal();

            // Đăng nhập (cấp giấy chứng nhận)
            await HttpContext.SignInAsync(principal);

            // Quay về trang người dùng định vào (chỉ cho phép local URL); nếu không có thì về trang chủ
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        /// <summary>
        /// Đăng xuất
        /// </summary>
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            return RedirectToAction("Login");
        }

        /// <summary>
        /// Trang thông báo từ chối truy cập khi không đủ quyền
        /// </summary>
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
