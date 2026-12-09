using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.Models.DTOS;

/// <summary>
/// Đối tượng truyền tải dữ liệu (DTO) biểu diễn thông tin đầy đủ của độc giả
/// kèm theo tên phân loại độc giả từ bảng <c>dbo.MemberTypes</c>.
/// </summary>
public class MemberDTO : Member
{
    /// <summary>Tên loại thành viên (lấy từ cột <c>MemberTypes.TypeName</c>).</summary>
    public string TypeName { get; set; } = string.Empty;
}
