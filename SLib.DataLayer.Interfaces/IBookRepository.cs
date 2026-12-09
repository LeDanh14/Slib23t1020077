using SLib23t1020077.Models.DTOS;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.DataLayer.Interfaces;

/// <summary>
/// Định nghĩa các phép xử lý dữ liệu cho đầu sách (<c>Books</c>),
/// liên kết tác giả/thể loại (<c>BookAuthors</c>, <c>BookCategories</c>)
/// và bản sao vật lý (<c>BookCopies</c>).
/// </summary>
public interface IBookRepository
{
    // =====================================================================
    // ĐẦU SÁCH (Books)
    // =====================================================================

    Task<IEnumerable<BookDTO>> ListAsync(
        int page = 1,
        int pageSize = 10,
        string searchValue = "",
        int categoryId = 0,
        int publisherId = 0,
        int languageId = 0,
        bool? isActive = null);

    Task<int> CountAsync(
        string searchValue = "",
        int categoryId = 0,
        int publisherId = 0,
        int languageId = 0,
        bool? isActive = null);

    Task<BookDTO?> GetAsync(int id);

    Task<bool> ExistsIsbnAsync(string isbn, int excludeBookId = 0);

    Task<int> AddAsync(Book data, IEnumerable<BookAuthor> authors, IEnumerable<int> categoryIds);

    Task<bool> UpdateAsync(Book data, IEnumerable<BookAuthor> authors, IEnumerable<int> categoryIds);

    Task<bool> UpdateActiveStatusAsync(int bookId, bool isActive);

    Task<bool> DeleteAsync(int id);

    Task<bool> InUsedAsync(int id);

    // =====================================================================
    // BẢN SAO SÁCH (BookCopies)
    // =====================================================================

    Task<IEnumerable<BookCopyDTO>> ListCopiesByBookAsync(int bookId);

    Task<BookCopyDTO?> GetCopyAsync(int bookCopyId);

    Task<string?> GetMaxBarcodeByPrefixAsync(string prefix);

    Task<bool> ExistsBarcodeAsync(string barcode);

    Task<int> AddCopyAsync(BookCopy data);

    Task<bool> UpdateCopyAsync(BookCopy data);

    Task<bool> DeleteCopyAsync(int bookCopyId);

    Task<bool> CopyInUsedAsync(int bookCopyId);
}
