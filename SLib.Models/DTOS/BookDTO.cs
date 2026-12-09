using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.Models.DTOS;

/// <summary>
/// DTO biểu diễn thông tin đầy đủ của đầu sách kèm tên nhà xuất bản, ngôn ngữ,
/// danh sách tác giả, thể loại và thống kê số lượng bản sao vật lý.
/// </summary>
public class BookDTO : Book
{
    /// <summary>Tên nhà xuất bản (lấy từ <c>Publishers.PublisherName</c>).</summary>
    public string? PublisherName { get; set; }

    /// <summary>Tên ngôn ngữ (lấy từ <c>Languages.LanguageName</c>).</summary>
    public string? LanguageName { get; set; }

    /// <summary>Chuỗi tên các tác giả của sách (phân cách bằng dấu phẩy).</summary>
    public string AuthorNames { get; set; } = string.Empty;

    /// <summary>Chuỗi tên các thể loại của sách (phân cách bằng dấu phẩy).</summary>
    public string CategoryNames { get; set; } = string.Empty;

    /// <summary>Tổng số bản sao vật lý của đầu sách trong kho.</summary>
    public int TotalCopies { get; set; }

    /// <summary>Số bản sao đang sẵn sàng cho mượn (<c>CopyStatus = 'Available'</c>).</summary>
    public int AvailableCopies { get; set; }

    /// <summary>Danh sách mã thể loại được chọn khi thêm/cập nhật đầu sách.</summary>
    public List<int> SelectedCategoryIds { get; set; } = new();

    /// <summary>Danh sách tác giả (kèm thứ tự và vai trò đóng góp) khi thêm/cập nhật đầu sách.</summary>
    public List<BookAuthorDTO> Authors { get; set; } = new();
}
