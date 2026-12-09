namespace SLib23t1020077.Models.Entities
{
    /// <summary>
    /// Nhân viên thư viện (bảng Employees). Người thực hiện các nghiệp vụ như lập phiếu mượn.
    /// </summary>
    public class Employee
    {
        /// <summary>
        /// Mã nhân viên (khóa chính, tự tăng).
        /// </summary>
        public int EmployeeId { get; set; }

        /// <summary>
        /// Tên đệm và tên của nhân viên.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Họ của nhân viên.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Ngày sinh.
        /// </summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>
        /// Địa chỉ email, dùng để liên hệ và đăng nhập.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Số điện thoại.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Địa chỉ liên lạc.
        /// </summary>
        public string? Address { get; set; }

        /// <summary>
        /// Mật khẩu đăng nhập. Chỉ nên lưu giá trị đã được băm (hash), không lưu mật khẩu thô.
        /// </summary>
        public string? Password { get; set; }

        /// <summary>
        /// Trạng thái làm việc; <c>true</c> nếu nhân viên đang làm việc.
        /// </summary>
        public bool IsWorking { get; set; }

        /// <summary>
        /// Danh sách quyền của nhân viên phân cách bằng dấu phẩy (ví dụ: <c>"admin,employee"</c>).
        /// </summary>
        public string Roles { get; set; } = string.Empty;
    }
}
