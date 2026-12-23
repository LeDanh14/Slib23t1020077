namespace SLib23t1020077.Models.DTOS;

/// <summary>
/// Thông tin bản sao sách sẵn sàng cho mượn dùng để tìm kiếm/quét mã vạch khi lập phiếu.
/// </summary>
public class AvailableBookCopyDTO
{
    public int BookCopyId { get; set; }
    public int BookId { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? ISBN { get; set; }
    public string CopyCondition { get; set; } = string.Empty;
    public string CopyStatus { get; set; } = string.Empty;
    public bool BookIsActive { get; set; }
    public string? LocationCode { get; set; }

}