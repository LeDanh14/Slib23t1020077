using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23t1020077.BusinessLayer;
using SLib23t1020077.Models.Constants;
using System.ComponentModel.DataAnnotations;

namespace SLib23t1020077.WebApp.Controllers;

[Authorize]
public class ReturnController(ReturnService _returnService) : Controller
{
    private const int DefaultPageSize = 10;

    // Tab 1 (pending): Sách đang chờ trả | Tab 2 (history): Lịch sử trả & báo mất
    public async Task<IActionResult> Index(
        int page = 1,
        string tab = "pending",
        string searchValue = "",
        string itemStatus = "",
        bool onlyOverdue = false,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int fromLoanId = 0)
    {
        try
        {
            if (page <= 0) page = 1;

            bool isHistory = string.Equals(tab, "history", StringComparison.OrdinalIgnoreCase);
            string normalizedTab = isHistory ? "history" : "pending";

            string filterStatus;
            bool? filterOverdue = null;

            if (!isHistory)
            {
                filterStatus = DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED;
                filterOverdue = onlyOverdue ? true : null;
            }
            else
            {
                filterStatus = itemStatus is DatabaseConstansts.LOANITEMS_ITEMSTATUS_RETURNED
                                          or DatabaseConstansts.LOANITEMS_ITEMSTATUS_LOST
                    ? itemStatus
                    : "History";
            }

            bool isDefault30Days = string.IsNullOrWhiteSpace(searchValue)
                                   && !fromDate.HasValue
                                   && !toDate.HasValue
                                   && !onlyOverdue
                                   && fromLoanId <= 0;

            DateTime? effectiveFromDate = isDefault30Days
                ? DateTime.Today.AddDays(-30)
                : fromDate;

            var (items, rowCount) = await _returnService.ListLoanItemsAsync(
                page,
                DefaultPageSize,
                searchValue,
                filterStatus,
                filterOverdue,
                effectiveFromDate,
                toDate);

            int pageCount = (int)Math.Ceiling((double)rowCount / DefaultPageSize);

            ViewBag.Page = page;
            ViewBag.PageSize = DefaultPageSize;
            ViewBag.RowCount = rowCount;
            ViewBag.PageCount = pageCount;
            ViewBag.Tab = normalizedTab;
            ViewBag.SearchValue = searchValue ?? string.Empty;
            ViewBag.ItemStatus = isHistory ? (itemStatus ?? string.Empty) : DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED;
            ViewBag.OnlyOverdue = !isHistory && onlyOverdue;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd") ?? string.Empty;
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd") ?? string.Empty;
            ViewBag.FromLoanId = fromLoanId;
            ViewBag.IsDefault30Days = isDefault30Days;

            return View(items);
        }
        catch (Exception)
        {
            return Content("Hệ thống hiện đang quá tải. Vui lòng thử lại sau vài phút.");
        }
    }

    // Xác nhận trả 1 cuốn sách
    [HttpPost]
    public async Task<IActionResult> ReturnSingle(int loanItemId, string returnCondition, string? notes, string? returnUrl)
    {
        try
        {
            int count = await _returnService.ReturnSingleItemAsync(loanItemId, returnCondition, notes);
            if (count > 0)
                TempData["SuccessMessage"] = "Xác nhận trả sách thành công.";
            else
                TempData["ErrorMessage"] = "Không thể xử lý trả cuốn sách này.";
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = "Lỗi khi trả sách: " + ex.Message;
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction(nameof(Index));
    }

    // Xác nhận trả nhiều cuốn sách cùng lúc
    [HttpPost]
    public async Task<IActionResult> ReturnBatch(List<int> loanItemIds, string returnCondition, string? notes, string? returnUrl)
    {
        try
        {
            int count = await _returnService.ReturnBatchItemsAsync(loanItemIds, returnCondition, notes);
            TempData["SuccessMessage"] = $"Đã xác nhận trả thành công {count} cuốn sách.";
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = "Lỗi khi trả sách hàng loạt: " + ex.Message;
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction(nameof(Index));
    }

    // Báo mất sách
    [HttpPost]
    public async Task<IActionResult> MarkLost(int loanItemId, string? notes, string? returnUrl)
    {
        try
        {
            bool ok = await _returnService.MarkItemLostAsync(loanItemId, notes);
            if (ok)
                TempData["SuccessMessage"] = "Đã ghi nhận báo mất sách và cập nhật trạng thái bản sao.";
            else
                TempData["ErrorMessage"] = "Không thể báo mất cuốn sách này.";
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = "Lỗi khi báo mất sách: " + ex.Message;
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction(nameof(Index));
    }
}