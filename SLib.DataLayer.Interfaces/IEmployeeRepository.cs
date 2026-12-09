using SLib23t1020077.Models.DTOS;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.DataLayer.Interfaces;

/// <summary>
/// Định nghĩa các phép xử lý dữ liệu trên bảng <c>Employees</c> (nhân viên).
/// </summary>
public interface IEmployeeRepository
{
    /// <summary>
    /// Tìm kiếm, lọc danh sách nhân viên có phân trang (trả về <see cref="EmployeeDTO"/> không chứa mật khẩu).
    /// </summary>
    Task<IEnumerable<EmployeeDTO>> ListAsync(
        int page = 1,
        int pageSize = 10,
        string searchValue = "",
        bool? isWorking = null);

    /// <summary>
    /// Đếm tổng số nhân viên thỏa mãn điều kiện tìm kiếm và lọc.
    /// </summary>
    Task<int> CountAsync(string searchValue = "", bool? isWorking = null);

    /// <summary>
    /// Lấy thông tin công khai của một nhân viên theo mã (không bao gồm mật khẩu).
    /// </summary>
    Task<EmployeeDTO?> GetAsync(int id);

    /// <summary>
    /// Lấy đầy đủ bản ghi nhân viên theo địa chỉ email (bao gồm chuỗi mật khẩu đã mã hóa)
    /// để phục vụ kiểm tra xác thực đăng nhập.
    /// </summary>
    Task<Employee?> GetByEmailAsync(string email);

    /// <summary>
    /// Kiểm tra địa chỉ email đã được sử dụng bởi nhân viên khác hay chưa.
    /// </summary>
    Task<bool> ExistsEmailAsync(string email, int excludeEmployeeId = 0);

    /// <summary>
    /// Bổ sung một nhân viên mới (mật khẩu ban đầu là <c>null</c>, tình trạng làm việc mặc định <c>true</c>).
    /// </summary>
    Task<int> AddAsync(Employee data);

    /// <summary>
    /// Cập nhật thông tin hồ sơ nhân viên (không thay đổi <c>Password</c> và <c>IsWorking</c>).
    /// </summary>
    Task<bool> UpdateAsync(Employee data);

    /// <summary>
    /// Cập nhật tình trạng làm việc của nhân viên (<c>IsWorking</c>).
    /// </summary>
    Task<bool> UpdateWorkingStatusAsync(int employeeId, bool isWorking);

    /// <summary>
    /// Cập nhật mật khẩu đã mã hóa (hash) cho nhân viên.
    /// </summary>
    Task<bool> UpdatePasswordAsync(int employeeId, string passwordHash);

    /// <summary>
    /// Xóa một nhân viên khỏi cơ sở dữ liệu theo mã.
    /// </summary>
    Task<bool> DeleteAsync(int id);

    /// <summary>
    /// Kiểm tra nhân viên có đang phát sinh phiếu mượn ở bảng <c>Loans</c> hay không.
    /// </summary>
    Task<bool> InUsedAsync(int id);
}
