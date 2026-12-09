namespace SLib23t1020077.Models.DTOS;

/// <summary>
/// Đối tượng truyền tải dữ liệu (DTO) biểu diễn thông tin công khai của nhân viên
/// </summary>
public class EmployeeDTO
{
    /// <summary>Mã nhân viên (khóa chính).</summary>
    public int EmployeeId { get; set; }

    /// <summary>Tên đệm và tên của nhân viên (ví dụ: "Văn A").</summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>Họ của nhân viên (ví dụ: "Nguyễn").</summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>Họ và tên đầy đủ của nhân viên (ghép từ họ và tên).</summary>
    public string FullName => $"{LastName} {FirstName}".Trim();

    /// <summary>Ngày sinh của nhân viên.</summary>
    public DateTime? DateOfBirth { get; set; }

    /// <summary>Địa chỉ email của nhân viên (dùng để liên hệ và đăng nhập).</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Số điện thoại của nhân viên.</summary>
    public string? Phone { get; set; }

    /// <summary>Địa chỉ liên hệ của nhân viên.</summary>
    public string? Address { get; set; }

    /// <summary>
    /// Cho biết nhân viên đã được thiết lập mật khẩu đăng nhập hay chưa
    /// (<c>true</c> nếu cột <c>Password</c> khác <c>null</c> và không rỗng).
    /// </summary>
    public bool HasPassword { get; set; }

    /// <summary>
    /// Tình trạng làm việc: <c>true</c> là đang làm việc,
    /// <c>false</c> là đã nghỉ việc (không được phép đăng nhập).
    /// </summary>
    public bool IsWorking { get; set; }

    /// <summary>Chuỗi danh sách quyền lưu trong CSDL (phân cách bằng dấu phẩy).</summary>
    public string Roles { get; set; } = string.Empty;

    /// <summary>Danh sách mã quyền của nhân viên (ví dụ: <c>["admin", "employee"]</c>).</summary>
    public List<string> SelectedRoles { get; set; } = new();
}
