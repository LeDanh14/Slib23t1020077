using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23t1020077.BusinessLayer;
using SLib23t1020077.Models.DTOS;
using System.ComponentModel.DataAnnotations;

namespace SLib23t1020077.WebApp.Controllers;
[Authorize(Roles = $"{WebUserRoles.Administrator}")]
public class MemberController(MemberService _memberService, MemberTypeService _memberTypeService) : Controller
{
    private const int DefaultPageSize = 10;

    // Hiển thị danh sách, tìm kiếm/lọc và phân trang
    public async Task<IActionResult> Index(
        int page = 1,
        string searchValue = "",
        int memberTypeId = 0,
        string memberStatus = "")
    {
        try
        {
            if (page <= 0) page = 1;

            var (items, rowCount) = await _memberService.ListAsync(
                page,
                DefaultPageSize,
                searchValue,
                memberTypeId,
                memberStatus);

            int pageCount = (int)Math.Ceiling((double)rowCount / DefaultPageSize);

            ViewBag.Page = page;
            ViewBag.PageSize = DefaultPageSize;
            ViewBag.RowCount = rowCount;
            ViewBag.PageCount = pageCount;
            ViewBag.SearchValue = searchValue ?? string.Empty;
            ViewBag.MemberTypeId = memberTypeId;
            ViewBag.MemberStatus = memberStatus ?? string.Empty;
            ViewBag.MemberTypes = await _memberTypeService.ListAsync();

            return View(items);
        }
        catch (Exception)
        {
            return Content("Hệ thống hiện đang quá tải. Vui lòng thử lại sau vài phút.");
        }
    }

    // Giao diện bổ sung độc giả mới
    public async Task<IActionResult> Create()
    {
        ViewBag.Title = "Bổ sung độc giả mới";
        ViewBag.MemberTypes = (await _memberTypeService.ListAsync()).Where(t => t.IsActive).ToList();

        var model = new MemberDTO
        {
            MemberId = 0
        };
        return View("Edit", model);
    }

    // Giao diện cập nhật thông tin độc giả (không cho sửa trạng thái & thời hạn thẻ)
    public async Task<IActionResult> Edit(int id)
    {
        ViewBag.Title = "Cập nhật thông tin độc giả";
        var model = await FindAsync(id);
        if (model == null)
            return RedirectToAction(nameof(Index));

        ViewBag.MemberTypes = await _memberTypeService.ListAsync();
        return View(model);
    }

    // Lưu dữ liệu bổ sung hoặc cập nhật thông tin
    [HttpPost]
    public async Task<IActionResult> SaveData(MemberDTO data)
    {
        try
        {
            if (data.MemberTypeId <= 0)
                ModelState.AddModelError(nameof(data.MemberTypeId), "Vui lòng chọn loại độc giả.");

            if (string.IsNullOrWhiteSpace(data.FullName))
                ModelState.AddModelError(nameof(data.FullName), "Họ và tên độc giả không được để trống.");

            if (data.DateOfBirth.HasValue && data.DateOfBirth.Value.Date > DateTime.Today)
                ModelState.AddModelError(nameof(data.DateOfBirth), "Ngày sinh không được lớn hơn ngày hiện tại.");

            if (!ModelState.IsValid)
            {
                await PopulateEditViewBagAsync(data);
                return View("Edit", data);
            }

            if (data.MemberId == 0)
            {
                await _memberService.AddAsync(data);
                TempData["SuccessMessage"] = $"Bổ sung độc giả thành công (Mã thẻ: {data.MemberCode}).";
            }
            else
            {
                bool updated = await _memberService.UpdateAsync(data);
                if (!updated)
                    return RedirectToAction(nameof(Index));

                TempData["SuccessMessage"] = "Cập nhật thông tin độc giả thành công.";
            }

            return RedirectToAction(nameof(Index));
        }
        catch (ValidationException ex)
        {
            ModelState.AddModelError("Error", ex.Message);
            await PopulateEditViewBagAsync(data);
            return View("Edit", data);
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("Error", ex.Message);
            await PopulateEditViewBagAsync(data);
            return View("Edit", data);
        }
    }

    // Khóa thẻ độc giả
    [HttpPost]
    public async Task<IActionResult> Lock(int id, string? reason)
    {
        try
        {
            bool result = await _memberService.LockAsync(id, reason);
            if (result)
                TempData["SuccessMessage"] = "Đã khóa thẻ độc giả thành công.";
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi khóa thẻ độc giả.";
        }

        return RedirectToAction(nameof(Index));
    }

    // Mở khóa thẻ độc giả
    [HttpPost]
    public async Task<IActionResult> Unlock(int id)
    {
        try
        {
            bool result = await _memberService.UnlockAsync(id);
            if (result)
                TempData["SuccessMessage"] = "Đã mở khóa thẻ độc giả thành công.";
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi mở khóa thẻ độc giả.";
        }

        return RedirectToAction(nameof(Index));
    }

    // Gia hạn thẻ độc giả (+1 năm)
    [HttpPost]
    public async Task<IActionResult> Renew(int id)
    {
        try
        {
            bool result = await _memberService.RenewCardAsync(id);
            if (result)
                TempData["SuccessMessage"] = "Gia hạn thẻ độc giả thêm 1 năm thành công.";
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi gia hạn thẻ độc giả.";
        }

        return RedirectToAction(nameof(Index));
    }

    // Giao diện xác nhận xóa và xử lý xóa độc giả
    public async Task<IActionResult> Delete(int id)
    {
        if (Request.Method == "POST")
        {
            try
            {
                await _memberService.DeleteAsync(id);
                TempData["SuccessMessage"] = "Đã xóa độc giả thành công.";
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

        ViewBag.InUsed = await _memberService.InUsedAsync(id);
        return View(model);
    }

    private async Task<MemberDTO?> FindAsync(int id)
    {
        try
        {
            return await _memberService.GetAsync(id);
        }
        catch (ValidationException)
        {
            return null;
        }
    }

    private async Task PopulateEditViewBagAsync(MemberDTO data)
    {
        ViewBag.Title = data.MemberId == 0 ? "Bổ sung độc giả mới" : "Cập nhật thông tin độc giả";
        var allTypes = await _memberTypeService.ListAsync();
        ViewBag.MemberTypes = data.MemberId == 0
            ? allTypes.Where(t => t.IsActive).ToList()
            : allTypes;

        if (data.MemberId > 0)
        {
            var existing = await FindAsync(data.MemberId);
            if (existing != null)
            {
                data.MemberCode = existing.MemberCode;
                data.RegisteredAt = existing.RegisteredAt;
                data.ExpiredAt = existing.ExpiredAt;
                data.MemberStatus = existing.MemberStatus;
            }
        }
    }
}
