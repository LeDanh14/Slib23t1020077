using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.Models.DTOS;

/// <summary>
/// DTO biểu diễn thông tin bản sao sách vật lý kèm thông tin vị trí kệ lưu trữ.
/// </summary>
public class BookCopyDTO : BookCopy
{
    /// <summary>Mã định danh vị trí (lấy từ <c>Locations.LocationCode</c>).</summary>
    public string? LocationCode { get; set; }

    /// <summary>Tên vị trí lưu trữ (lấy từ <c>Locations.LocationName</c>).</summary>
    public string? LocationName { get; set; }
}
