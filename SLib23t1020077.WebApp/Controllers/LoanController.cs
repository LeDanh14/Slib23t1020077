using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23t1020077.BusinessLayer;
using System.ComponentModel.DataAnnotations;

namespace SLib23t1020077.WebApp.Controllers;

[Authorize]
public class LoanController(LoanService _loanService) : Controller
{
    private const int DefaultPageSize = 10;

    // Danh sách, tìm kiếm/lọc và phân trang phiếu mượn
    public async Task<IActionResult> Index(
        int page = 1,
        string searchValue = "",
        string loanStatus = "",
        bool onlyOverdue = false,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        try
        {
            if (page <= 0) page = 1;

            bool isDefault30Days = string.IsNullOrWhiteSpace(searchValue)
                                   && !fromDate.HasValue
                                   && !toDate.HasValue
                                   && !onlyOverdue;

            DateTime? effectiveFromDate = isDefault30Days
                ? DateTime.Today.AddDays(-30)
                : fromDate;

            var (items, rowCount) = await _loanService.ListLoansAsync(
                page,
                DefaultPageSize,
                searchValue,
                loanStatus,
                onlyOverdue ? true : null,
                effectiveFromDate,
                toDate);

            int pageCount = (int)Math.Ceiling((double)rowCount / DefaultPageSize);

            ViewBag.Page = page;
            ViewBag.PageSize = DefaultPageSize;
            ViewBag.RowCount = rowCount;
            ViewBag.PageCount = pageCount;
            ViewBag.SearchValue = searchValue ?? string.Empty;
            ViewBag.LoanStatus = loanStatus ?? string.Empty;
            ViewBag.OnlyOverdue = onlyOverdue;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd") ?? string.Empty;
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd") ?? string.Empty;
            ViewBag.IsDefault30Days = isDefault30Days;

            return View(items);
        }
        catch (Exception)
        {
            return Content("Hệ thống hiện đang quá tải. Vui lòng thử lại sau vài phút.");
        }
    }

    // Giao diện lập phiếu mượn mới
    public IActionResult Create()
    {
        ViewBag.Title = "Lập phiếu mượn sách";
        return View();
    }

    // API lấy thông tin hạn mức mượn của độc giả (gọi bằng fetch từ trang Create)
    [HttpGet]
    public async Task<IActionResult> GetMemberInfo(int memberId)
    {
        var info = await _loanService.GetMemberLoanInfoAsync(memberId);
        if (info == null) return NotFound();
        return Json(info);
    }

    // API tìm kiếm bản sao sách đang sẵn sàng (gọi bằng fetch từ trang Create)
    [HttpGet]
    public async Task<IActionResult> SearchAvailableCopies(string keyword = "")
    {
        var copies = await _loanService.SearchAvailableCopiesAsync(keyword, 20);
        return Json(copies);
    }

    // API tìm kiếm độc giả trực tiếp khi gõ ô tìm kiếm
    [HttpGet]
    public async Task<IActionResult> SearchMembers(string keyword = "")
    {
        var members = await _loanService.SearchActiveMembersAsync(keyword, 10);
        return Json(members.Select(m => new
        {
            m.MemberId,
            m.MemberCode,
            m.FullName,
            m.TypeName,
            m.Phone,
            m.MemberStatus
        }));
    }

    // API lấy danh sách đầu sách đang có bản sao sẵn sàng (có phân trang)
    [HttpGet]
    public async Task<IActionResult> SearchAvailableBooks(string keyword = "", int page = 1, int pageSize = 5)
    {
        var (items, rowCount) = await _loanService.ListAvailableBooksAsync(page, pageSize, keyword);
        int pageCount = (int)Math.Ceiling((double)rowCount / pageSize);
        return Json(new { items, rowCount, page, pageCount });
    }

    // API lấy danh sách bản sao sẵn sàng của 1 đầu sách (có phân trang)
    [HttpGet]
    public async Task<IActionResult> GetAvailableCopiesByBook(int bookId, string keyword = "", int page = 1, int pageSize = 5)
    {
        var (items, rowCount) = await _loanService.ListAvailableCopiesByBookAsync(bookId, page, pageSize, keyword);
        int pageCount = (int)Math.Ceiling((double)rowCount / pageSize);
        return Json(new { items, rowCount, page, pageCount });
    }

    // Xử lý lưu phiếu mượn mới
    [HttpPost]
    public async Task<IActionResult> Create(int memberId, List<int> bookCopyIds, string? notes)
    {
        try
        {
            int? employeeId = null;
            var userData = User.GetUserData();
            if (userData != null && int.TryParse(userData.UserId, out int empId))
                employeeId = empId;

            int newLoanId = await _loanService.CreateLoanAsync(memberId, employeeId, bookCopyIds, notes);
            TempData["SuccessMessage"] = "Lập phiếu mượn sách thành công.";
            return RedirectToAction(nameof(Details), new { id = newLoanId });
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            ViewBag.Title = "Lập phiếu mượn sách";
            ViewBag.SelectedMemberId = memberId;
            ViewBag.Notes = notes;
            ViewBag.SelectedCopies = await _loanService.GetCopiesByIdsAsync(bookCopyIds ?? new List<int>());
            return View();
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = "Không thể lập phiếu mượn: " + ex.Message;
            ViewBag.Title = "Lập phiếu mượn sách";
            ViewBag.SelectedMemberId = memberId;
            ViewBag.Notes = notes;
            ViewBag.SelectedCopies = await _loanService.GetCopiesByIdsAsync(bookCopyIds ?? new List<int>());
            return View();
        }
    }

    // Xem chi tiết phiếu mượn
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            var loan = await _loanService.GetLoanAsync(id);
            if (loan == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy phiếu mượn.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Title = $"Chi tiết phiếu mượn {loan.LoanCode}";
            return View(loan);
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    // Hủy phiếu mượn (khi lập nhầm, chưa phát sinh trả/mất)
    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string? cancelNotes)
    {
        try
        {
            bool cancelled = await _loanService.CancelLoanAsync(id, cancelNotes);
            if (cancelled)
                TempData["SuccessMessage"] = "Đã hủy phiếu mượn và hoàn lại trạng thái sẵn sàng cho các bản sao sách.";
            else
                TempData["ErrorMessage"] = "Không thể hủy phiếu mượn này.";
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = "Lỗi khi hủy phiếu mượn: " + ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    // Gia hạn hạn trả cho 1 cuốn sách đang mượn trong phiếu
    [HttpPost]
    public async Task<IActionResult> RenewItem(int loanId, int loanItemId, string? reason)
    {
        try
        {
            DateTime newDueAt = await _loanService.RenewLoanItemAsync(loanId, loanItemId, reason);
            TempData["SuccessMessage"] = $"Gia hạn sách thành công. Hạn trả mới: {newDueAt:dd/MM/yyyy}.";
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = "Lỗi khi gia hạn sách: " + ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id = loanId });
    }
}