using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.DTOS;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.BusinessLayer;

/// <summary>
/// Cung cấp các chức năng nghiệp vụ cho quản lý nhân viên (<see cref="Employee"/> / <see cref="EmployeeDTO"/>)
/// và xác thực đăng nhập hệ thống.
/// </summary>
public class EmployeeService
{
    private const int FirstNameMaxLength = 50;
    private const int LastNameMaxLength = 100;
    private const int EmailMaxLength = 50;
    private const int PhoneMaxLength = 50;
    private const int AddressMaxLength = 255;
    private const int RolesMaxLength = 255;
    private const int PasswordMinLength = 6;
    private const int PasswordMaxLength = 50;

    private readonly IEmployeeRepository _repository;

    public EmployeeService(IEmployeeRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    /// <summary>
    /// Kiểm tra thông tin đăng nhập (Email + mật khẩu văn bản thô) của nhân viên.
    /// Trả về <see cref="EmployeeDTO"/> (kèm danh sách quyền) nếu hợp lệ; ngược lại trả về <c>null</c>.
    /// </summary>
    public async Task<EmployeeDTO?> AuthenticateAsync(string email, string plainPassword)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(plainPassword))
            return null;

        string normalizedEmail = email.Trim();
        var employee = await _repository.GetByEmailAsync(normalizedEmail);

        if (employee == null)
            return null;

        // Nhân viên đã nghỉ việc không được phép đăng nhập
        if (!employee.IsWorking)
            return null;

        // Nhân viên chưa được thiết lập mật khẩu
        if (string.IsNullOrWhiteSpace(employee.Password))
            return null;

        // Đối chiếu mật khẩu đã mã hóa SHA-256 Base64
        string inputHash = HashPassword(plainPassword);
        if (!string.Equals(employee.Password, inputHash, StringComparison.Ordinal))
            return null;

        var roles = ParseRoles(employee.Roles);

        return new EmployeeDTO
        {
            EmployeeId = employee.EmployeeId,
            FirstName = employee.FirstName,
            LastName = employee.LastName,
            DateOfBirth = employee.DateOfBirth,
            Email = employee.Email,
            Phone = employee.Phone,
            Address = employee.Address,
            Roles = employee.Roles,
            SelectedRoles = roles,
            HasPassword = true,
            IsWorking = employee.IsWorking
        };
    }

    public async Task<(IEnumerable<EmployeeDTO> Items, int RowCount)> ListAsync(
        int page = 1,
        int pageSize = 10,
        string searchValue = "",
        bool? isWorking = null)
    {
        if (page <= 0) page = 1;
        if (pageSize <= 0) pageSize = 10;

        int rowCount = await _repository.CountAsync(searchValue, isWorking);
        var items = await _repository.ListAsync(page, pageSize, searchValue, isWorking);

        return (items, rowCount);
    }

    public async Task<EmployeeDTO?> GetAsync(int id)
    {
        ValidateId(id);
        return await _repository.GetAsync(id);
    }

    /// <summary>
    /// Bổ sung một nhân viên mới. Mật khẩu ban đầu được để <c>null</c> (chưa thiết lập)
    /// và tình trạng làm việc mặc định là đang làm việc (<c>IsWorking = true</c>).
    /// </summary>
    public async Task<int> AddAsync(EmployeeDTO data)
    {
        ArgumentNullException.ThrowIfNull(data);

        Normalize(data);
        await ValidateProfileDataAsync(data);

        var entity = new Employee
        {
            FirstName = data.FirstName,
            LastName = data.LastName,
            DateOfBirth = data.DateOfBirth,
            Email = data.Email,
            Phone = data.Phone,
            Address = data.Address,
            Password = null,
            Roles = data.Roles,
            IsWorking = true
        };

        return await _repository.AddAsync(entity);
    }

    /// <summary>
    /// Cập nhật thông tin hồ sơ và phân quyền của nhân viên (không thay đổi mật khẩu và tình trạng làm việc).
    /// </summary>
    public async Task<bool> UpdateAsync(EmployeeDTO data)
    {
        ArgumentNullException.ThrowIfNull(data);

        ValidateId(data.EmployeeId);
        Normalize(data);
        await ValidateProfileDataAsync(data);

        var entity = new Employee
        {
            EmployeeId = data.EmployeeId,
            FirstName = data.FirstName,
            LastName = data.LastName,
            DateOfBirth = data.DateOfBirth,
            Email = data.Email,
            Phone = data.Phone,
            Address = data.Address,
            Roles = data.Roles
        };

        return await _repository.UpdateAsync(entity);
    }

    /// <summary>
    /// Cập nhật tình trạng làm việc của nhân viên (Đang làm việc / Đã nghỉ việc).
    /// </summary>
    public async Task<bool> SetWorkingStatusAsync(int employeeId, bool isWorking)
    {
        ValidateId(employeeId);

        var employee = await _repository.GetAsync(employeeId);
        if (employee == null)
            return false;

        if (employee.IsWorking == isWorking)
        {
            throw new ValidationException(isWorking
                ? "Nhân viên này hiện đang ở trạng thái làm việc."
                : "Nhân viên này hiện đã ở trạng thái nghỉ việc.");
        }

        return await _repository.UpdateWorkingStatusAsync(employeeId, isWorking);
    }

    /// <summary>
    /// Cấp mới hoặc đặt lại mật khẩu đăng nhập cho nhân viên (mã hóa SHA-256 Base64 trước khi lưu).
    /// </summary>
    public async Task<bool> ResetPasswordAsync(int employeeId, string newPassword, string confirmPassword)
    {
        ValidateId(employeeId);

        var employee = await _repository.GetAsync(employeeId);
        if (employee == null)
            return false;

        if (!employee.IsWorking)
            throw new ValidationException("Không thể cấp hoặc đặt lại mật khẩu cho nhân viên đã nghỉ việc.");

        if (string.IsNullOrWhiteSpace(newPassword))
            throw new ValidationException("Mật khẩu mới không được để trống.");

        if (newPassword.Length < PasswordMinLength)
            throw new ValidationException($"Mật khẩu mới phải có ít nhất {PasswordMinLength} ký tự.");

        if (newPassword.Length > PasswordMaxLength)
            throw new ValidationException($"Mật khẩu mới không được vượt quá {PasswordMaxLength} ký tự.");

        if (newPassword != confirmPassword)
            throw new ValidationException("Xác nhận mật khẩu không khớp với mật khẩu mới.");

        string passwordHash = HashPassword(newPassword);
        return await _repository.UpdatePasswordAsync(employeeId, passwordHash);
    }

    /// <summary>
    /// Xóa một nhân viên theo mã. Chỉ được xóa khi nhân viên chưa từng lập phiếu mượn nào.
    /// </summary>
    public async Task<bool> DeleteAsync(int id)
    {
        ValidateId(id);

        if (await _repository.InUsedAsync(id))
            throw new ValidationException("Không thể xóa nhân viên này vì đã có dữ liệu lập phiếu mượn trong hệ thống.");

        return await _repository.DeleteAsync(id);
    }

    /// <summary>
    /// Kiểm tra nhân viên có đang phát sinh phiếu mượn hay không.
    /// </summary>
    public async Task<bool> InUsedAsync(int id)
    {
        ValidateId(id);
        return await _repository.InUsedAsync(id);
    }

    private static void ValidateId(int id)
    {
        if (id <= 0)
            throw new ValidationException("Mã nhân viên không hợp lệ.");
    }

    private static void Normalize(EmployeeDTO data)
    {
        data.LastName = (data.LastName ?? string.Empty).Trim();
        data.FirstName = (data.FirstName ?? string.Empty).Trim();
        data.DateOfBirth = data.DateOfBirth?.Date;
        data.Email = (data.Email ?? string.Empty).Trim();
        data.Phone = string.IsNullOrWhiteSpace(data.Phone) ? null : data.Phone.Trim();
        data.Address = string.IsNullOrWhiteSpace(data.Address) ? null : data.Address.Trim();

        data.SelectedRoles = (data.SelectedRoles ?? new List<string>())
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();

        data.Roles = string.Join(",", data.SelectedRoles);
    }

    private async Task ValidateProfileDataAsync(EmployeeDTO data)
    {
        if (data.LastName.Length == 0)
            throw new ValidationException("Họ của nhân viên không được để trống.");

        if (data.LastName.Length > LastNameMaxLength)
            throw new ValidationException($"Họ của nhân viên không được vượt quá {LastNameMaxLength} ký tự.");

        if (data.FirstName.Length == 0)
            throw new ValidationException("Tên của nhân viên không được để trống.");

        if (data.FirstName.Length > FirstNameMaxLength)
            throw new ValidationException($"Tên của nhân viên không được vượt quá {FirstNameMaxLength} ký tự.");

        if (data.DateOfBirth.HasValue && data.DateOfBirth.Value > DateTime.Today)
            throw new ValidationException("Ngày sinh không được lớn hơn ngày hiện tại.");

        if (data.Email.Length == 0)
            throw new ValidationException("Địa chỉ email không được để trống.");

        if (data.Email.Length > EmailMaxLength)
            throw new ValidationException($"Địa chỉ email không được vượt quá {EmailMaxLength} ký tự.");

        if (!MailAddress.TryCreate(data.Email, out _))
            throw new ValidationException("Địa chỉ email không đúng định dạng.");

        if (await _repository.ExistsEmailAsync(data.Email, data.EmployeeId))
            throw new ValidationException($"Địa chỉ email '{data.Email}' đã được sử dụng bởi nhân viên khác.");

        if (data.Phone != null && data.Phone.Length > PhoneMaxLength)
            throw new ValidationException($"Số điện thoại không được vượt quá {PhoneMaxLength} ký tự.");

        if (data.Address != null && data.Address.Length > AddressMaxLength)
            throw new ValidationException($"Địa chỉ không được vượt quá {AddressMaxLength} ký tự.");

        if (data.SelectedRoles.Count == 0)
            throw new ValidationException("Vui lòng chọn ít nhất một quyền truy cập cho nhân viên.");

        if (data.Roles.Length > RolesMaxLength)
            throw new ValidationException($"Danh sách quyền không được vượt quá {RolesMaxLength} ký tự.");
    }

    private static List<string> ParseRoles(string? roles)
    {
        if (string.IsNullOrWhiteSpace(roles))
            return new List<string>();

        return roles
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Mã hóa mật khẩu bằng SHA-256 xuất chuỗi Base64 (độ dài cố định 44 ký tự).
    /// </summary>
    public static string HashPassword(string plainPassword)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(plainPassword));
        return Convert.ToBase64String(bytes);
    }
}
