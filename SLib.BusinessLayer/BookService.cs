using System.ComponentModel.DataAnnotations;
using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.Constants;
using SLib23t1020077.Models.DTOS;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.BusinessLayer;

/// <summary>
/// Cung cấp các chức năng nghiệp vụ cho quản lý đầu sách và bản sao sách vật lý.
/// </summary>
public class BookService
{
    private const int IsbnMaxLength = 20;
    private const int TitleMaxLength = 300;
    private const int SubtitleMaxLength = 300;
    private const int EditionMaxLength = 50;
    private const int ContributionMaxLength = 100;
    private const int CopyNotesMaxLength = 500;

    private readonly IBookRepository _bookRepository;

    public BookService(IBookRepository bookRepository)
    {
        ArgumentNullException.ThrowIfNull(bookRepository);
        _bookRepository = bookRepository;
    }

    // =====================================================================
    // NGHIỆP VỤ ĐẦU SÁCH (Books)
    // =====================================================================

    public async Task<(IEnumerable<BookDTO> Items, int RowCount)> ListAsync(
        int page = 1,
        int pageSize = 10,
        string searchValue = "",
        int categoryId = 0,
        int publisherId = 0,
        int languageId = 0,
        bool? isActive = null)
    {
        if (page <= 0) page = 1;
        if (pageSize <= 0) pageSize = 10;

        int rowCount = await _bookRepository.CountAsync(searchValue, categoryId, publisherId, languageId, isActive);
        var items = await _bookRepository.ListAsync(page, pageSize, searchValue, categoryId, publisherId, languageId, isActive);

        return (items, rowCount);
    }

    public async Task<BookDTO?> GetAsync(int id)
    {
        ValidateBookId(id);
        return await _bookRepository.GetAsync(id);
    }

    public async Task<int> AddAsync(BookDTO data)
    {
        ArgumentNullException.ThrowIfNull(data);

        NormalizeBook(data);
        var validAuthors = PrepareAndValidateAuthors(data.Authors);
        var validCategories = PrepareAndValidateCategories(data.SelectedCategoryIds);

        await ValidateBookDataAsync(data);

        data.IsActive = true;
        data.CreatedAt = DateTime.Now;
        data.UpdatedAt = null;

        return await _bookRepository.AddAsync(data, validAuthors, validCategories);
    }

    public async Task<bool> UpdateAsync(BookDTO data)
    {
        ArgumentNullException.ThrowIfNull(data);

        ValidateBookId(data.BookId);
        NormalizeBook(data);
        var validAuthors = PrepareAndValidateAuthors(data.Authors);
        var validCategories = PrepareAndValidateCategories(data.SelectedCategoryIds);

        await ValidateBookDataAsync(data);

        data.UpdatedAt = DateTime.Now;
        return await _bookRepository.UpdateAsync(data, validAuthors, validCategories);
    }

    public async Task<bool> SetActiveStatusAsync(int bookId, bool isActive)
    {
        ValidateBookId(bookId);
        return await _bookRepository.UpdateActiveStatusAsync(bookId, isActive);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        ValidateBookId(id);

        if (await _bookRepository.InUsedAsync(id))
            throw new ValidationException("Không thể xóa đầu sách này vì đang có bản sao vật lý trong kho.");

        return await _bookRepository.DeleteAsync(id);
    }

    public async Task<bool> InUsedAsync(int id)
    {
        ValidateBookId(id);
        return await _bookRepository.InUsedAsync(id);
    }

    // =====================================================================
    // NGHIỆP VỤ BẢN SAO SÁCH (BookCopies)
    // =====================================================================

    public async Task<IEnumerable<BookCopyDTO>> ListCopiesByBookAsync(int bookId)
    {
        ValidateBookId(bookId);
        return await _bookRepository.ListCopiesByBookAsync(bookId);
    }

    public async Task<BookCopyDTO?> GetCopyAsync(int bookCopyId)
    {
        if (bookCopyId <= 0)
            throw new ValidationException("Mã bản sao không hợp lệ.");

        return await _bookRepository.GetCopyAsync(bookCopyId);
    }

    /// <summary>
    /// Nhập thêm một hoặc nhiều bản sao vật lý cho đầu sách, tự động sinh mã vạch <c>Barcode</c>.
    /// </summary>
    public async Task<int> AddCopiesAsync(BookCopy template, int quantity = 1)
    {
        ArgumentNullException.ThrowIfNull(template);
        ValidateBookId(template.BookId);

        if (quantity <= 0 || quantity > 1000)
            throw new ValidationException("Số lượng bản sao nhập mỗi lần phải từ 1 đến 1000 cuốn.");

        var book = await _bookRepository.GetAsync(template.BookId);
        if (book == null)
            throw new ValidationException("Đầu sách không tồn tại.");

        NormalizeCopy(template);
        ValidateCopyData(template, isCreate: true);

        int createdCount = 0;
        for (int i = 0; i < quantity; i++)
        {
            string barcode = await GenerateNextBarcodeAsync(template.BookId);
            var copy = new BookCopy
            {
                BookId = template.BookId,
                Barcode = barcode,
                LocationId = template.LocationId,
                AcquisitionDate = template.AcquisitionDate ?? DateTime.Today,
                AcquisitionPrice = template.AcquisitionPrice,
                CopyCondition = template.CopyCondition,
                CopyStatus = DatabaseConstansts.BOOKCOPIES_COPYSTATUS_AVAILABLE,
                Notes = template.Notes
            };

            await _bookRepository.AddCopyAsync(copy);
            createdCount++;
        }

        return createdCount;
    }

    /// <summary>
    /// Cập nhật thông tin kho của một bản sao (vị trí, tình trạng vật lý, trạng thái kho).
    /// </summary>
    public async Task<bool> UpdateCopyAsync(BookCopy data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.BookCopyId <= 0)
            throw new ValidationException("Mã bản sao không hợp lệ.");

        var existing = await _bookRepository.GetCopyAsync(data.BookCopyId);
        if (existing == null)
            return false;

        if (existing.CopyStatus == DatabaseConstansts.BOOKCOPIES_COPYSTATUS_ONLOAN)
            throw new ValidationException("Bản sao đang được độc giả mượn, không thể chỉnh sửa trạng thái tại đây.");

        NormalizeCopy(data);
        ValidateCopyData(data, isCreate: false);

        return await _bookRepository.UpdateCopyAsync(data);
    }

    /// <summary>
    /// Xóa một bản sao khỏi kho (chỉ xóa khi bản sao chưa từng phát sinh lượt mượn).
    /// </summary>
    public async Task<bool> DeleteCopyAsync(int bookCopyId)
    {
        if (bookCopyId <= 0)
            throw new ValidationException("Mã bản sao không hợp lệ.");

        var existing = await _bookRepository.GetCopyAsync(bookCopyId);
        if (existing == null)
            return false;

        if (existing.CopyStatus == DatabaseConstansts.BOOKCOPIES_COPYSTATUS_ONLOAN)
            throw new ValidationException("Không thể xóa bản sao đang được mượn.");

        if (await _bookRepository.CopyInUsedAsync(bookCopyId))
            throw new ValidationException("Không thể xóa bản sao này vì đã có lịch sử mượn trả; hãy chuyển trạng thái sang 'Rút khỏi kho'.");

        return await _bookRepository.DeleteCopyAsync(bookCopyId);
    }

    // =====================================================================
    // CÁC HÀM HỖ TRỢ NỘI BỘ
    // =====================================================================

    private static void ValidateBookId(int id)
    {
        if (id <= 0)
            throw new ValidationException("Mã đầu sách không hợp lệ.");
    }

    private static void NormalizeBook(Book data)
    {
        data.ISBN = string.IsNullOrWhiteSpace(data.ISBN) ? null : data.ISBN.Trim();
        data.Title = (data.Title ?? string.Empty).Trim();
        data.Subtitle = string.IsNullOrWhiteSpace(data.Subtitle) ? null : data.Subtitle.Trim();
        data.PublisherId = data.PublisherId.HasValue && data.PublisherId.Value > 0 ? data.PublisherId : null;
        data.LanguageId = data.LanguageId.HasValue && data.LanguageId.Value > 0 ? data.LanguageId : null;
        data.Edition = string.IsNullOrWhiteSpace(data.Edition) ? null : data.Edition.Trim();
        data.Description = string.IsNullOrWhiteSpace(data.Description) ? null : data.Description.Trim();
    }

    private async Task ValidateBookDataAsync(Book data)
    {
        if (data.Title.Length == 0)
            throw new ValidationException("Nhan đề sách không được để trống.");

        if (data.Title.Length > TitleMaxLength)
            throw new ValidationException($"Nhan đề sách không được vượt quá {TitleMaxLength} ký tự.");

        if (data.Subtitle != null && data.Subtitle.Length > SubtitleMaxLength)
            throw new ValidationException($"Phụ đề sách không được vượt quá {SubtitleMaxLength} ký tự.");

        if (data.ISBN != null)
        {
            if (data.ISBN.Length > IsbnMaxLength)
                throw new ValidationException($"Mã ISBN không được vượt quá {IsbnMaxLength} ký tự.");

            if (await _bookRepository.ExistsIsbnAsync(data.ISBN, data.BookId))
                throw new ValidationException($"Mã ISBN '{data.ISBN}' đã tồn tại ở một đầu sách khác.");
        }

        if (data.PublicationYear.HasValue && (data.PublicationYear.Value < 1000 || data.PublicationYear.Value > 9999))
            throw new ValidationException("Năm xuất bản phải nằm trong khoảng từ 1000 đến 9999.");

        if (data.Edition != null && data.Edition.Length > EditionMaxLength)
            throw new ValidationException($"Lần xuất bản không được vượt quá {EditionMaxLength} ký tự.");

        if (data.PageCount.HasValue && data.PageCount.Value <= 0)
            throw new ValidationException("Số trang phải lớn hơn 0.");
    }

    private static List<BookAuthor> PrepareAndValidateAuthors(IEnumerable<BookAuthorDTO>? authors)
    {
        var list = (authors ?? Enumerable.Empty<BookAuthorDTO>())
            .Where(a => a.AuthorId > 0)
            .ToList();

        if (list.Count == 0)
            throw new ValidationException("Vui lòng chọn ít nhất một tác giả cho đầu sách.");

        if (list.Select(a => a.AuthorId).Distinct().Count() != list.Count)
            throw new ValidationException("Danh sách tác giả của sách không được chọn trùng lặp.");

        var result = new List<BookAuthor>();
        short defaultOrder = 1;
        foreach (var item in list)
        {
            short order = item.AuthorOrder > 0 ? item.AuthorOrder : defaultOrder;
            string? contribution = string.IsNullOrWhiteSpace(item.Contribution) ? null : item.Contribution.Trim();

            if (contribution != null && contribution.Length > ContributionMaxLength)
                throw new ValidationException($"Vai trò đóng góp của tác giả không được vượt quá {ContributionMaxLength} ký tự.");

            result.Add(new BookAuthor
            {
                AuthorId = item.AuthorId,
                AuthorOrder = order,
                Contribution = contribution
            });
            defaultOrder++;
        }

        return result;
    }

    private static List<int> PrepareAndValidateCategories(IEnumerable<int>? categoryIds)
    {
        var list = (categoryIds ?? Enumerable.Empty<int>())
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        if (list.Count == 0)
            throw new ValidationException("Vui lòng chọn ít nhất một thể loại cho đầu sách.");

        return list;
    }

    private static void NormalizeCopy(BookCopy data)
    {
        data.LocationId = data.LocationId.HasValue && data.LocationId.Value > 0 ? data.LocationId : null;
        data.AcquisitionDate = data.AcquisitionDate?.Date;
        data.CopyCondition = string.IsNullOrWhiteSpace(data.CopyCondition)
            ? DatabaseConstansts.BOOKCOPIES_COPYCONDITION_GOOD
            : data.CopyCondition.Trim();
        data.CopyStatus = string.IsNullOrWhiteSpace(data.CopyStatus)
            ? DatabaseConstansts.BOOKCOPIES_COPYSTATUS_AVAILABLE
            : data.CopyStatus.Trim();
        data.Notes = string.IsNullOrWhiteSpace(data.Notes) ? null : data.Notes.Trim();
    }

    private static void ValidateCopyData(BookCopy data, bool isCreate)
    {
        if (data.AcquisitionDate.HasValue && data.AcquisitionDate.Value > DateTime.Today)
            throw new ValidationException("Ngày nhập sách không được lớn hơn ngày hiện tại.");

        if (data.AcquisitionPrice.HasValue && data.AcquisitionPrice.Value < 0)
            throw new ValidationException("Giá nhập sách không được nhỏ hơn 0.");

        if (data.CopyCondition != DatabaseConstansts.BOOKCOPIES_COPYCONDITION_NEW
            && data.CopyCondition != DatabaseConstansts.BOOKCOPIES_COPYCONDITION_GOOD
            && data.CopyCondition != DatabaseConstansts.BOOKCOPIES_COPYCONDITION_FAIR
            && data.CopyCondition != DatabaseConstansts.BOOKCOPIES_COPYCONDITION_DAMAGED)
        {
            throw new ValidationException("Tình trạng vật lý của bản sao không hợp lệ.");
        }

        if (!isCreate)
        {
            if (data.CopyStatus == DatabaseConstansts.BOOKCOPIES_COPYSTATUS_ONLOAN)
                throw new ValidationException("Không thể đặt thủ công trạng thái 'Đang được mượn'; trạng thái này do nghiệp vụ mượn trả quản lý.");

            if (data.CopyStatus != DatabaseConstansts.BOOKCOPIES_COPYSTATUS_AVAILABLE
                && data.CopyStatus != DatabaseConstansts.BOOKCOPIES_COPYSTATUS_RESERVED
                && data.CopyStatus != DatabaseConstansts.BOOKCOPIES_COPYSTATUS_LOST
                && data.CopyStatus != DatabaseConstansts.BOOKCOPIES_COPYSTATUS_WITHDRAWN)
            {
                throw new ValidationException("Trạng thái bản sao không hợp lệ.");
            }
        }

        if (data.Notes != null && data.Notes.Length > CopyNotesMaxLength)
            throw new ValidationException($"Ghi chú bản sao không được vượt quá {CopyNotesMaxLength} ký tự.");
    }

    /// <summary>
    /// Sinh mã vạch tự động theo định dạng <c>BC-{BookId:D5}-{Số thứ tự:D2}</c> (ví dụ: <c>BC-00001-01</c>).
    /// </summary>
    private async Task<string> GenerateNextBarcodeAsync(int bookId)
    {
        string prefix = $"BC-{bookId:D5}-";
        string? maxBarcode = await _bookRepository.GetMaxBarcodeByPrefixAsync(prefix);

        int nextNumber = 1;
        if (!string.IsNullOrEmpty(maxBarcode) && maxBarcode.Length > prefix.Length)
        {
            string numericPart = maxBarcode[prefix.Length..];
            if (int.TryParse(numericPart, out int currentNumber))
            {
                nextNumber = currentNumber + 1;
            }
        }

        string candidate = $"{prefix}{nextNumber:D2}";
        while (await _bookRepository.ExistsBarcodeAsync(candidate))
        {
            nextNumber++;
            candidate = $"{prefix}{nextNumber:D2}";
        }

        return candidate;
    }
}