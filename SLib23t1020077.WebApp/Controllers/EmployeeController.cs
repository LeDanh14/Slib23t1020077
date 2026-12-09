using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23t1020077.BusinessLayer;
using SLib23t1020077.Models.DTOS;
using System.ComponentModel.DataAnnotations;

namespace SLib23t1020077.WebApp.Controllers;

[Authorize(Roles = WebUserRoles.Administrator)]
public class EmployeeController(EmployeeService _employeeService) : Controller
{
    private const int DefaultPageSize = 10;

    // Hiển thị danh sách, tìm kiếm/lọc và phân trang nhân viên
    public async Task<IActionResult> Index(
        int page = 1,
        string searchValue = "",
        string status = "")
    {
        try
        {
            if (page <= 0) page = 1;

            bool? isWorking = status switch
            {
                "working" => true,
                "resigned" => false,
                _ => null
            };

            var (items, rowCount) = await _employeeService.ListAsync(
                page,
                DefaultPageSize,
                searchValue,
                isWorking);

            int pageCount = (int)Math.Ceiling((double)rowCount / DefaultPageSize);

            ViewBag.Page = page;
            ViewBag.PageSize = DefaultPageSize;
            ViewBag.RowCount = rowCount;
            ViewBag.PageCount = pageCount;
            ViewBag.SearchValue = searchValue ?? string.Empty;
            ViewBag.Status = status ?? string.Empty;

            return View(items);
        }
        catch (Exception)
        {
            return Content("Hệ thống hiện đang quá tải. Vui lòng thử lại sau vài phút.");
        }
    }

    // Giao diện bổ sung nhân viên mới
    public IActionResult Create()
    {
        ViewBag.Title = "Bổ sung nhân viên mới";
        var model = new EmployeeDTO
        {
            EmployeeId = 0,
            IsWorking = true,
            SelectedRoles = new List<string> { WebUserRoles.Employee }
        };
        return View("Edit", model);
    }

    // Giao diện cập nhật thông tin hồ sơ nhân viên (không sửa mật khẩu và tình trạng làm việc)
    public async Task<IActionResult> Edit(int id)
    {
        ViewBag.Title = "Cập nhật thông tin nhân viên";
        var model = await FindAsync(id);
        if (model == null)
            return RedirectToAction(nameof(Index));

        return View(model);
    }

    // Lưu dữ liệu bổ sung hoặc cập nhật hồ sơ nhân viên
    [HttpPost]
    public async Task<IActionResult> SaveData(EmployeeDTO data)
    {
        try
        {
            data.SelectedRoles = (data.SelectedRoles ?? new List<string>())
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (string.IsNullOrWhiteSpace(data.LastName))
                ModelState.AddModelError(nameof(data.LastName), "Họ của nhân viên không được để trống.");

            if (string.IsNullOrWhiteSpace(data.FirstName))
                ModelState.AddModelError(nameof(data.FirstName), "Tên của nhân viên không được để trống.");

            if (string.IsNullOrWhiteSpace(data.Email))
                ModelState.AddModelError(nameof(data.Email), "Địa chỉ email không được để trống.");

            if (data.DateOfBirth.HasValue && data.DateOfBirth.Value.Date > DateTime.Today)
                ModelState.AddModelError(nameof(data.DateOfBirth), "Ngày sinh không được lớn hơn ngày hiện tại.");

            if (data.SelectedRoles.Count == 0)
                ModelState.AddModelError(nameof(data.SelectedRoles), "Vui lòng chọn ít nhất một quyền truy cập cho nhân viên.");

            if (!ModelState.IsValid)
            {
                await PrepareEditFailureViewAsync(data);
                return View("Edit", data);
            }

            if (data.EmployeeId == 0)
            {
                await _employeeService.AddAsync(data);
                TempData["SuccessMessage"] = $"Bổ sung nhân viên '{data.FullName}' thành công. Vui lòng cấp mật khẩu để nhân viên có thể đăng nhập.";
            }
            else
            {
                bool updated = await _employeeService.UpdateAsync(data);
                if (!updated)
                    return RedirectToAction(nameof(Index));

                TempData["SuccessMessage"] = "Cập nhật thông tin nhân viên thành công.";
            }

            return RedirectToAction(nameof(Index));
        }
        catch (ValidationException ex)
        {
            ModelState.AddModelError("Error", ex.Message);
            await PrepareEditFailureViewAsync(data);
            return View("Edit", data);
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("Error", ex.Message);
            await PrepareEditFailureViewAsync(data);
            return View("Edit", data);
        }
    }

    // Cập nhật tình trạng làm việc (Cho nghỉ việc / Khôi phục làm việc)
    [HttpPost]
    public async Task<IActionResult> ToggleWorkingStatus(int id, bool isWorking)
    {
        try
        {
            bool result = await _employeeService.SetWorkingStatusAsync(id, isWorking);
            if (result)
            {
                TempData["SuccessMessage"] = isWorking
                    ? "Đã khôi phục trạng thái đang làm việc cho nhân viên."
                    : "Đã chuyển trạng thái nhân viên sang nghỉ việc.";
            }
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi cập nhật tình trạng làm việc của nhân viên.";
        }

        return RedirectToAction(nameof(Index));
    }

    // Cấp mới hoặc đặt lại mật khẩu đăng nhập cho nhân viên
    [HttpPost]
    public async Task<IActionResult> ResetPassword(int id, string newPassword, string confirmPassword)
    {
        try
        {
            bool result = await _employeeService.ResetPasswordAsync(id, newPassword, confirmPassword);
            if (result)
                TempData["SuccessMessage"] = "Cấp / đặt lại mật khẩu đăng nhập thành công.";
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi cấp / đặt lại mật khẩu.";
        }

        return RedirectToAction(nameof(Index));
    }

    // Giao diện xác nhận xóa và xử lý xóa nhân viên
    public async Task<IActionResult> Delete(int id)
    {
        if (Request.Method == "POST")
        {
            try
            {
                await _employeeService.DeleteAsync(id);
                TempData["SuccessMessage"] = "Đã xóa nhân viên thành công.";
                return RedirectToAction(nameof(Index));
            }
            catch (ValidationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        var model = await FindAsync(id);
        if (model == null)
            return RedirectToAction(nameof(Index));

        ViewBag.InUsed = await _employeeService.InUsedAsync(id);
        return View(model);
    }

    private async Task<EmployeeDTO?> FindAsync(int id)
    {
        try
        {
            return await _employeeService.GetAsync(id);
        }
        catch (ValidationException)
        {
            return null;
        }
    }

    private async Task PrepareEditFailureViewAsync(EmployeeDTO data)
    {
        ViewBag.Title = data.EmployeeId == 0 ? "Bổ sung nhân viên mới" : "Cập nhật thông tin nhân viên";
        if (data.EmployeeId > 0)
        {
            var existing = await FindAsync(data.EmployeeId);
            if (existing != null)
            {
                data.IsWorking = existing.IsWorking;
                data.HasPassword = existing.HasPassword;
            }
        }
    }
}
