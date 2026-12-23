using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23t1020077.BusinessLayer;
using SLib23t1020077.Models.Constants;
using SLib23t1020077.Models.DTOS;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.WebApp.Controllers;

/// <summary>
/// Các chức năng quản lý đầu sách và bản sao sách
/// </summary>
[Authorize]
public class BookController(
    BookService _bookService,
    CategoryService _categoryService,
    AuthorService _authorService,
    PublisherService _publisherService,
    LanguageService _languageService,
    LocationService _locationService) : Controller
{
    private const int DefaultPageSize = 10;

    /// <summary>Giá trị saveMode: lưu xong giữ màn hình bổ sung trống để nhập sách tiếp theo.</summary>
    private const string SaveModeNew = "new";

    /// <summary>Giá trị saveMode: lưu xong chuyển sang màn hình cập nhật để nhập tiếp các thông tin còn thiếu.</summary>
    private const string SaveModeContinue = "continue";

    // =====================================================================
    // ĐẦU SÁCH
    // =====================================================================

    /// <summary>
    /// Giao diện hiển thị danh sách, tìm kiếm/lọc và phân trang đầu sách
    /// </summary>
    public async Task<IActionResult> Index(
        int page = 1,
        string searchValue = "",
        int categoryId = 0,
        int publisherId = 0,
        int languageId = 0,
        string status = "")
    {
        if (page <= 0) page = 1;

        // Giá trị mặc định để view luôn hiển thị được, kể cả khi truy vấn bị lỗi
        ViewBag.Page = page;
        ViewBag.PageSize = DefaultPageSize;
        ViewBag.RowCount = 0;
        ViewBag.PageCount = 0;
        ViewBag.SearchValue = searchValue ?? string.Empty;
        ViewBag.CategoryId = categoryId;
        ViewBag.PublisherId = publisherId;
        ViewBag.LanguageId = languageId;
        ViewBag.Status = status ?? string.Empty;
        ViewBag.Categories = new List<Category>();
        ViewBag.Publishers = new List<Publisher>();
        ViewBag.Languages = new List<Language>();

        try
        {
            bool? isActive = status switch
            {
                "active" => true,
                "inactive" => false,
                _ => null
            };

            var (items, rowCount) = await _bookService.ListAsync(
                page,
                DefaultPageSize,
                searchValue,
                categoryId,
                publisherId,
                languageId,
                isActive);

            ViewBag.RowCount = rowCount;
            ViewBag.PageCount = (int)Math.Ceiling((double)rowCount / DefaultPageSize);

            ViewBag.Categories = await _categoryService.ListAsync();
            ViewBag.Publishers = await _publisherService.ListAsync();
            ViewBag.Languages = await _languageService.ListAsync();

            return View(items);
        }
        catch (Exception ex)
        {
            // Không lấy được dữ liệu: hiển thị thông báo lỗi cùng danh sách rỗng
            TempData["Error"] = ex.Message;
            return View(new List<BookDTO>());
        }
    }

    /// <summary>
    /// Giao diện bổ sung đầu sách mới (chỉ nhập các thông tin cơ bản)
    /// </summary>
    public async Task<IActionResult> Create()
    {
        try
        {
            ViewBag.Title = "Bổ sung đầu sách mới";
            await PopulateDropdownsAsync(isCreate: true);
            var model = new BookDTO
            {
                BookId = 0,
                Authors = new List<BookAuthorDTO>
            {
                new BookAuthorDTO { AuthorOrder = 1 }
            }
            };
            return View("Edit", model);
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Giao diện cập nhật đầy đủ thông tin đầu sách (kèm tác giả và phân loại)
    /// </summary>
    /// <param name="id">Mã đầu sách cần cập nhật</param>
    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            ViewBag.Title = "Cập nhật thông tin đầu sách";
            var model = await _bookService.GetAsync(id);
            if (model == null)
                return RedirectToAction(nameof(Index));

            await PopulateDropdownsAsync(isCreate: false);
            return View(model);
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Lưu dữ liệu: bổ sung (BookId = 0) hoặc cập nhật đầu sách
    /// </summary>
    /// <param name="data">Dữ liệu đầu sách</param>
    /// <param name="saveMode">
    /// Chỉ dùng khi bổ sung: "new" = lưu rồi nhập sách mới, "continue" = lưu rồi chuyển sang cập nhật
    /// </param>
    [HttpPost]
    public async Task<IActionResult> SaveData(BookDTO data, string saveMode = "")
    {
        try
        {
            // Bỏ các lỗi tự sinh của model binding (ví dụ các thuộc tính chuỗi không nullable
            // không có trên form); dữ liệu được kiểm tra bên dưới và trong BookService
            ModelState.Clear();

            data.Authors = (data.Authors ?? new List<BookAuthorDTO>())
                .Where(a => a.AuthorId > 0)
                .ToList();

            data.SelectedCategoryIds = (data.SelectedCategoryIds ?? new List<int>())
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            if (string.IsNullOrWhiteSpace(data.Title))
                ModelState.AddModelError(nameof(data.Title), "Nhan đề sách không được để trống.");

            if (!ModelState.IsValid)
                return await ShowFormAsync(data);

            if (data.BookId == 0)
            {
                int newBookId = await _bookService.AddAsync(data);
                TempData["Success"] = "Đã bổ sung đầu sách mới.";

                return saveMode switch
                {
                    SaveModeNew => RedirectToAction(nameof(Create)),
                    SaveModeContinue => RedirectToAction(nameof(Edit), new { id = newBookId }),
                    _ => RedirectToAction(nameof(Index))
                };
            }

            bool updated = await _bookService.UpdateAsync(data);
            if (!updated)
                throw new Exception("Không tìm thấy đầu sách cần cập nhật.");

            TempData["Success"] = "Cập nhật thông tin đầu sách thành công.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            // Hiển thị lại form kèm thông báo lỗi nghiệp vụ
            ModelState.Clear();
            ModelState.AddModelError("Error", ex.Message);
            return await ShowFormAsync(data);
        }
    }

    /// <summary>
    /// Ngừng sử dụng / khôi phục đầu sách (cập nhật IsActive)
    /// </summary>
    /// <param name="id">Mã đầu sách</param>
    /// <param name="isActive"><c>true</c> để khôi phục, <c>false</c> để ngừng sử dụng</param>
    [HttpPost]
    public async Task<IActionResult> ToggleStatus(int id, bool isActive)
    {
        try
        {
            bool result = await _bookService.SetActiveStatusAsync(id, isActive);
            if (!result)
                throw new Exception("Không tìm thấy đầu sách cần cập nhật.");

            TempData["Success"] = isActive
                ? "Đã khôi phục đầu sách."
                : "Đã ngừng sử dụng đầu sách.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Giao diện hỏi xác nhận xóa (GET) và thực hiện xóa mềm (POST): đánh dấu IsActive = false
    /// </summary>
    /// <param name="id">Mã đầu sách cần xóa</param>
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            if (Request.Method == "POST")
            {
                try
                {
                    bool result = await _bookService.SetActiveStatusAsync(id, false);
                    if (!result)
                        throw new Exception("Không tìm thấy đầu sách cần xóa.");

                    TempData["Success"] = "Đã xóa đầu sách (ngừng sử dụng).";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    // Không xóa được: ở lại trang xác nhận và báo lỗi
                    ViewBag.Error = ex.Message;
                }
            }

            var model = await _bookService.GetAsync(id);
            if (model == null)
                return RedirectToAction(nameof(Index));

            return View(model);
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    // =====================================================================
    // BẢN SAO SÁCH (BookCopies) CỦA ĐẦU SÁCH
    // =====================================================================

    /// <summary>
    /// Giao diện quản lý các bản sao sách của một đầu sách (có phân trang)
    /// </summary>
    /// <param name="id">Mã đầu sách</param>
    /// <param name="page">Trang hiện tại</param>
    public async Task<IActionResult> Copies(int id, int page = 1)
    {
        try
        {
            if (page <= 0) page = 1;

            var book = await _bookService.GetAsync(id);
            if (book == null)
                return RedirectToAction(nameof(Index));

            var allCopies = (await _bookService.ListCopiesByBookAsync(id)).ToList();
            int rowCount = allCopies.Count;
            int pageCount = (int)Math.Ceiling((double)rowCount / DefaultPageSize);
            if (pageCount > 0 && page > pageCount)
                page = pageCount;

            var pagedCopies = allCopies
                .Skip((page - 1) * DefaultPageSize)
                .Take(DefaultPageSize)
                .ToList();

            ViewBag.Book = book;
            ViewBag.Locations = (await _locationService.ListAsync()).Where(l => l.IsActive).ToList();
            ViewBag.Page = page;
            ViewBag.RowCount = rowCount;
            ViewBag.PageCount = pageCount;

            return View(pagedCopies);
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Nhập thêm bản sao sách vào kho (mã vạch được cấp tự động)
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> AddCopies(
        int bookId,
        int quantity,
        int? locationId,
        DateTime? acquisitionDate,
        decimal? acquisitionPrice,
        string copyCondition,
        string? notes)
    {
        try
        {
            var template = new BookCopy
            {
                BookId = bookId,
                LocationId = locationId,
                AcquisitionDate = acquisitionDate,
                AcquisitionPrice = acquisitionPrice,
                CopyCondition = copyCondition,
                CopyStatus = DatabaseConstansts.BOOKCOPIES_COPYSTATUS_AVAILABLE,
                Notes = notes
            };

            int added = await _bookService.AddCopiesAsync(template, quantity);
            TempData["Success"] = $"Đã nhập kho thành công {added} bản sao sách (mã vạch được tự động cấp phát).";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Copies), new { id = bookId });
    }

    /// <summary>
    /// Cập nhật thông tin một bản sao sách
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> UpdateCopy(
        int bookCopyId,
        int bookId,
        int? locationId,
        DateTime? acquisitionDate,
        decimal? acquisitionPrice,
        string copyCondition,
        string copyStatus,
        string? notes)
    {
        try
        {
            var copy = new BookCopy
            {
                BookCopyId = bookCopyId,
                BookId = bookId,
                LocationId = locationId,
                AcquisitionDate = acquisitionDate,
                AcquisitionPrice = acquisitionPrice,
                CopyCondition = copyCondition,
                CopyStatus = copyStatus,
                Notes = notes
            };

            bool updated = await _bookService.UpdateCopyAsync(copy);
            if (!updated)
                throw new Exception("Không tìm thấy bản sao sách cần cập nhật.");

            TempData["Success"] = "Cập nhật thông tin bản sao thành công.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Copies), new { id = bookId });
    }

    /// <summary>
    /// Chuyển vị trí lưu trữ hàng loạt cho nhiều bản sao
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> BulkMoveCopies(int bookId, List<int>? copyIds, int? locationId, bool selectAll = false)
    {
        try
        {
            var ids = selectAll
                ? (await _bookService.ListCopiesByBookAsync(bookId))
                    .Where(c => c.CopyStatus != DatabaseConstansts.BOOKCOPIES_COPYSTATUS_ONLOAN)
                    .Select(c => c.BookCopyId)
                    .ToList()
                : (copyIds ?? new List<int>()).Where(id => id > 0).Distinct().ToList();

            if (ids.Count == 0)
                throw new Exception("Vui lòng chọn ít nhất một bản sao cần chuyển vị trí.");

            int updatedCount = 0;
            foreach (int copyId in ids)
            {
                var existing = await _bookService.GetCopyAsync(copyId);
                if (existing == null || existing.BookId != bookId)
                    continue;

                if (existing.CopyStatus == DatabaseConstansts.BOOKCOPIES_COPYSTATUS_ONLOAN)
                    continue;

                var copy = new BookCopy
                {
                    BookCopyId = existing.BookCopyId,
                    BookId = existing.BookId,
                    LocationId = locationId,
                    AcquisitionDate = existing.AcquisitionDate,
                    AcquisitionPrice = existing.AcquisitionPrice,
                    CopyCondition = existing.CopyCondition,
                    CopyStatus = existing.CopyStatus,
                    Notes = existing.Notes
                };

                if (await _bookService.UpdateCopyAsync(copy))
                    updatedCount++;
            }

            TempData["Success"] = $"Đã chuyển vị trí cho {updatedCount} bản sao.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Copies), new { id = bookId });
    }

    /// <summary>
    /// Xóa hàng loạt nhiều bản sao khỏi kho
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> BulkDeleteCopies(int bookId, List<int>? copyIds, bool selectAll = false)
    {
        try
        {
            var ids = selectAll
                ? (await _bookService.ListCopiesByBookAsync(bookId))
                    .Where(c => c.CopyStatus != DatabaseConstansts.BOOKCOPIES_COPYSTATUS_ONLOAN)
                    .Select(c => c.BookCopyId)
                    .ToList()
                : (copyIds ?? new List<int>()).Where(id => id > 0).Distinct().ToList();

            if (ids.Count == 0)
                throw new Exception("Vui lòng chọn ít nhất một bản sao cần xóa.");

            int deletedCount = 0;
            int skippedCount = 0;

            foreach (int copyId in ids)
            {
                var existing = await _bookService.GetCopyAsync(copyId);
                if (existing == null || existing.BookId != bookId)
                    continue;

                try
                {
                    if (await _bookService.DeleteCopyAsync(copyId))
                        deletedCount++;
                }
                catch (Exception)
                {
                    skippedCount++;
                }
            }

            if (deletedCount > 0)
            {
                TempData["Success"] = skippedCount > 0
                    ? $"Đã xóa {deletedCount} bản sao. Bỏ qua {skippedCount} bản sao đang mượn hoặc đã có lịch sử mượn trả."
                    : $"Đã xóa {deletedCount} bản sao khỏi kho.";
            }
            else if (skippedCount > 0)
            {
                TempData["Error"] = "Không thể xóa các bản sao đã chọn vì đang được mượn hoặc đã có lịch sử mượn trả.";
            }
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Copies), new { id = bookId });
    }

    /// <summary>
    /// Xóa một bản sao sách khỏi kho
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> DeleteCopy(int id, int bookId)
    {
        try
        {
            bool deleted = await _bookService.DeleteCopyAsync(id);
            if (!deleted)
                throw new Exception("Không tìm thấy bản sao sách cần xóa.");

            TempData["Success"] = "Đã xóa bản sao sách khỏi kho.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Copies), new { id = bookId });
    }

    // =====================================================================
    // CÁC HÀM HỖ TRỢ NỘI BỘ
    // =====================================================================

    /// <summary>
    /// Nạp dữ liệu cho các ô chọn. Màn hình bổ sung chỉ cần nhà xuất bản (đang sử dụng);
    /// màn hình cập nhật cần thêm phân loại, tác giả và ngôn ngữ (đầy đủ, kể cả mục đã ngừng sử dụng
    /// vì sách có thể đang được gán).
    /// </summary>
    private async Task PopulateDropdownsAsync(bool isCreate)
    {
        var publishers = await _publisherService.ListAsync();
        var categories = await _categoryService.ListAsync();
        var authors = await _authorService.ListAsync();
        var languages = await _languageService.ListAsync();

        ViewBag.Publishers = isCreate ? publishers.Where(p => p.IsActive).ToList() : publishers.ToList();
        ViewBag.Categories = isCreate ? categories.Where(c => c.IsActive).ToList() : categories.ToList();
        ViewBag.Authors = isCreate ? authors.Where(a => a.IsActive).ToList() : authors.ToList();
        ViewBag.Languages = isCreate ? languages.Where(l => l.IsActive).ToList() : languages.ToList();
    }

    /// <summary>
    /// Hiển thị lại form (bổ sung hoặc cập nhật) khi dữ liệu chưa hợp lệ, giữ nguyên dữ liệu đã nhập
    /// </summary>
    private async Task<IActionResult> ShowFormAsync(BookDTO data)
    {
        bool isCreate = data.BookId == 0;
        try
        {
            ViewBag.Title = isCreate ? "Bổ sung đầu sách mới" : "Cập nhật thông tin đầu sách";
            await PopulateDropdownsAsync(isCreate);
            return View("Edit", data);
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }
}