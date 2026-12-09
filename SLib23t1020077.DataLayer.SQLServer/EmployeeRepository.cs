using Dapper;
using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.DTOS;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.DataLayer.SQLServer;

/// <summary>
/// Cài đặt các phép xử lý dữ liệu trên bảng <c>Employees</c> (nhân viên) bằng Dapper và SQL Server.
/// </summary>
public class EmployeeRepository : IEmployeeRepository
{
    private readonly DbHelper _db;

    public EmployeeRepository(DbHelper db)
    {
        _db = db;
    }

    public async Task<IEnumerable<EmployeeDTO>> ListAsync(
        int page = 1,
        int pageSize = 10,
        string searchValue = "",
        bool? isWorking = null)
    {
        if (page <= 0) page = 1;
        if (pageSize <= 0) pageSize = 10;

        string keyword = string.IsNullOrWhiteSpace(searchValue) ? string.Empty : $"%{searchValue.Trim()}%";
        int offset = (page - 1) * pageSize;

        const string sql = @"
            SELECT EmployeeId,
                   FirstName,
                   LastName,
                   DateOfBirth,
                   Email,
                   Phone,
                   Address,
                   Roles,
                   IsWorking,
                   CASE
                       WHEN Password IS NOT NULL AND LTRIM(RTRIM(Password)) <> N'' THEN 1
                       ELSE 0
                   END AS HasPassword
            FROM dbo.Employees
            WHERE (@keyword = N''
                   OR (LastName + N' ' + FirstName) LIKE @keyword
                   OR FirstName LIKE @keyword
                   OR LastName LIKE @keyword
                   OR Email LIKE @keyword
                   OR Phone LIKE @keyword)
              AND (@isWorking IS NULL OR IsWorking = @isWorking)
            ORDER BY EmployeeId DESC
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;";

        using var connection = _db.GetConnection();
        var items = (await connection.QueryAsync<EmployeeDTO>(sql, new
        {
            keyword,
            isWorking,
            offset,
            pageSize
        })).ToList();

        foreach (var item in items)
        {
            item.SelectedRoles = ParseRoles(item.Roles);
        }

        return items;
    }

    public async Task<int> CountAsync(string searchValue = "", bool? isWorking = null)
    {
        string keyword = string.IsNullOrWhiteSpace(searchValue) ? string.Empty : $"%{searchValue.Trim()}%";

        const string sql = @"
            SELECT COUNT(*)
            FROM dbo.Employees
            WHERE (@keyword = N''
                   OR (LastName + N' ' + FirstName) LIKE @keyword
                   OR FirstName LIKE @keyword
                   OR LastName LIKE @keyword
                   OR Email LIKE @keyword
                   OR Phone LIKE @keyword)
              AND (@isWorking IS NULL OR IsWorking = @isWorking);";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<int>(sql, new
        {
            keyword,
            isWorking
        });
    }

    public async Task<EmployeeDTO?> GetAsync(int id)
    {
        const string sql = @"
            SELECT EmployeeId,
                   FirstName,
                   LastName,
                   DateOfBirth,
                   Email,
                   Phone,
                   Address,
                   Roles,
                   IsWorking,
                   CASE
                       WHEN Password IS NOT NULL AND LTRIM(RTRIM(Password)) <> N'' THEN 1
                       ELSE 0
                   END AS HasPassword
            FROM dbo.Employees
            WHERE EmployeeId = @id;";

        using var connection = _db.GetConnection();
        var item = await connection.QueryFirstOrDefaultAsync<EmployeeDTO>(sql, new { id });
        if (item != null)
        {
            item.SelectedRoles = ParseRoles(item.Roles);
        }

        return item;
    }

    public async Task<Employee?> GetByEmailAsync(string email)
    {
        const string sql = @"
            SELECT EmployeeId,
                   FirstName,
                   LastName,
                   DateOfBirth,
                   Email,
                   Phone,
                   Address,
                   Password,
                   Roles,
                   IsWorking
            FROM dbo.Employees
            WHERE Email = @email;";

        using var connection = _db.GetConnection();
        return await connection.QueryFirstOrDefaultAsync<Employee>(sql, new { email });
    }

    public async Task<bool> ExistsEmailAsync(string email, int excludeEmployeeId = 0)
    {
        const string sql = @"
            SELECT CASE
                       WHEN EXISTS (
                           SELECT 1 FROM dbo.Employees
                           WHERE Email = @email AND EmployeeId <> @excludeEmployeeId
                       )
                       THEN 1 ELSE 0
                   END;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<bool>(sql, new { email, excludeEmployeeId });
    }

    public async Task<int> AddAsync(Employee data)
    {
        const string sql = @"
            INSERT INTO dbo.Employees
            (
                FirstName,
                LastName,
                DateOfBirth,
                Email,
                Phone,
                Address,
                Password,
                Roles,
                IsWorking
            )
            VALUES
            (
                @FirstName,
                @LastName,
                @DateOfBirth,
                @Email,
                @Phone,
                @Address,
                NULL,
                @Roles,
                @IsWorking
            );

            SELECT CAST(SCOPE_IDENTITY() AS int);";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<int>(sql, data);
    }

    public async Task<bool> UpdateAsync(Employee data)
    {
        // Lưu ý: Không cập nhật Password và IsWorking theo quy tắc nghiệp vụ
        const string sql = @"
            UPDATE dbo.Employees
            SET FirstName = @FirstName,
                LastName = @LastName,
                DateOfBirth = @DateOfBirth,
                Email = @Email,
                Phone = @Phone,
                Address = @Address,
                Roles = @Roles
            WHERE EmployeeId = @EmployeeId;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteAsync(sql, data) > 0;
    }

    public async Task<bool> UpdateWorkingStatusAsync(int employeeId, bool isWorking)
    {
        const string sql = @"
            UPDATE dbo.Employees
            SET IsWorking = @isWorking
            WHERE EmployeeId = @employeeId;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteAsync(sql, new { employeeId, isWorking }) > 0;
    }

    public async Task<bool> UpdatePasswordAsync(int employeeId, string passwordHash)
    {
        const string sql = @"
            UPDATE dbo.Employees
            SET Password = @passwordHash
            WHERE EmployeeId = @employeeId;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteAsync(sql, new { employeeId, passwordHash }) > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        const string sql = @"DELETE FROM dbo.Employees WHERE EmployeeId = @id;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteAsync(sql, new { id }) > 0;
    }

    public async Task<bool> InUsedAsync(int id)
    {
        const string sql = @"
            SELECT CASE
                       WHEN EXISTS (SELECT 1 FROM dbo.Loans WHERE EmployeeId = @id)
                       THEN 1 ELSE 0
                   END;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<bool>(sql, new { id });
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
}
