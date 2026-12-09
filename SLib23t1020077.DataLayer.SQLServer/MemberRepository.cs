using Dapper;
using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.DTOS;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.DataLayer.SQLServer;

/// <summary>
/// Cài đặt các phép xử lý dữ liệu trên bảng <c>Members</c> (độc giả) bằng Dapper và SQL Server.
/// </summary>
public class MemberRepository : IMemberRepository
{
    private readonly DbHelper _db;

    /// <summary>
    /// Khởi tạo repository.
    /// </summary>
    /// <param name="db">Đối tượng cung cấp kết nối đến cơ sở dữ liệu SQL Server.</param>
    public MemberRepository(DbHelper db)
    {
        _db = db;
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<MemberDTO>> ListAsync(
        int page = 1,
        int pageSize = 10,
        string searchValue = "",
        int memberTypeId = 0,
        string memberStatus = "")
    {
        if (page <= 0) page = 1;
        if (pageSize <= 0) pageSize = 10;

        string keyword = string.IsNullOrWhiteSpace(searchValue) ? string.Empty : $"%{searchValue.Trim()}%";
        string status = (memberStatus ?? string.Empty).Trim();
        int offset = (page - 1) * pageSize;

        const string sql = @"
            SELECT m.*,
                   mt.TypeName
            FROM dbo.Members AS m
            INNER JOIN dbo.MemberTypes AS mt ON m.MemberTypeId = mt.MemberTypeId
            WHERE (@keyword = N'' OR m.FullName LIKE @keyword)
              AND (@memberTypeId <= 0 OR m.MemberTypeId = @memberTypeId)
              AND (@status = '' OR m.MemberStatus = @status)
            ORDER BY m.MemberId DESC
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;";

        using var connection = _db.GetConnection();
        return await connection.QueryAsync<MemberDTO>(sql, new
        {
            keyword,
            memberTypeId,
            status,
            offset,
            pageSize
        });
    }

    /// <inheritdoc/>
    public async Task<int> CountAsync(string searchValue = "", int memberTypeId = 0, string memberStatus = "")
    {
        string keyword = string.IsNullOrWhiteSpace(searchValue) ? string.Empty : $"%{searchValue.Trim()}%";
        string status = (memberStatus ?? string.Empty).Trim();

        const string sql = @"
            SELECT COUNT(*)
            FROM dbo.Members AS m
            WHERE (@keyword = N'' OR m.FullName LIKE @keyword)
              AND (@memberTypeId <= 0 OR m.MemberTypeId = @memberTypeId)
              AND (@status = '' OR m.MemberStatus = @status);";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<int>(sql, new
        {
            keyword,
            memberTypeId,
            status
        });
    }

    /// <inheritdoc/>
    public async Task<MemberDTO?> GetAsync(int id)
    {
        const string sql = @"
            SELECT m.*,
                   mt.TypeName
            FROM dbo.Members AS m
            INNER JOIN dbo.MemberTypes AS mt ON m.MemberTypeId = mt.MemberTypeId
            WHERE m.MemberId = @id;";

        using var connection = _db.GetConnection();
        return await connection.QueryFirstOrDefaultAsync<MemberDTO>(sql, new { id });
    }

    /// <inheritdoc/>
    public async Task<string?> GetMaxMemberCodeByPrefixAsync(string prefix)
    {
        const string sql = @"
            SELECT TOP (1) MemberCode
            FROM dbo.Members
            WHERE MemberCode LIKE @pattern
            ORDER BY LEN(MemberCode) DESC, MemberCode DESC;";

        using var connection = _db.GetConnection();
        return await connection.QueryFirstOrDefaultAsync<string>(sql, new { pattern = $"{prefix}%" });
    }

    /// <inheritdoc/>
    public async Task<bool> ExistsMemberCodeAsync(string memberCode)
    {
        const string sql = @"
            SELECT CASE
                       WHEN EXISTS (SELECT 1 FROM dbo.Members WHERE MemberCode = @memberCode)
                       THEN 1 ELSE 0
                   END;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<bool>(sql, new { memberCode });
    }

    /// <inheritdoc/>
    public async Task<int> AddAsync(Member data)
    {
        const string sql = @"
            INSERT INTO dbo.Members
            (
                MemberCode,
                MemberTypeId,
                FullName,
                DateOfBirth,
                Gender,
                Email,
                Phone,
                Address,
                Organization,
                RegisteredAt,
                ExpiredAt,
                MemberStatus,
                Notes
            )
            VALUES
            (
                @MemberCode,
                @MemberTypeId,
                @FullName,
                @DateOfBirth,
                @Gender,
                @Email,
                @Phone,
                @Address,
                @Organization,
                @RegisteredAt,
                @ExpiredAt,
                @MemberStatus,
                @Notes
            );

            SELECT CAST(SCOPE_IDENTITY() AS int);";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<int>(sql, data);
    }

    /// <inheritdoc/>
    public async Task<bool> UpdateAsync(Member data)
    {
        // Lưu ý: Không cập nhật MemberCode, RegisteredAt, ExpiredAt và MemberStatus theo quy tắc nghiệp vụ
        const string sql = @"
            UPDATE dbo.Members
            SET MemberTypeId = @MemberTypeId,
                FullName = @FullName,
                DateOfBirth = @DateOfBirth,
                Gender = @Gender,
                Email = @Email,
                Phone = @Phone,
                Address = @Address,
                Organization = @Organization,
                Notes = @Notes
            WHERE MemberId = @MemberId;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteAsync(sql, data) > 0;
    }

    /// <inheritdoc/>
    public async Task<bool> UpdateStatusAsync(int memberId, string memberStatus, string? notes)
    {
        const string sql = @"
            UPDATE dbo.Members
            SET MemberStatus = @memberStatus,
                Notes = @notes
            WHERE MemberId = @memberId;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteAsync(sql, new { memberId, memberStatus, notes }) > 0;
    }

    /// <inheritdoc/>
    public async Task<bool> RenewCardAsync(int memberId, DateTime expiredAt, string memberStatus)
    {
        const string sql = @"
            UPDATE dbo.Members
            SET ExpiredAt = @expiredAt,
                MemberStatus = @memberStatus
            WHERE MemberId = @memberId;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteAsync(sql, new { memberId, expiredAt, memberStatus }) > 0;
    }

    /// <inheritdoc/>
    public async Task<bool> DeleteAsync(int id)
    {
        const string sql = @"DELETE FROM dbo.Members WHERE MemberId = @id;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteAsync(sql, new { id }) > 0;
    }

    /// <inheritdoc/>
    public async Task<bool> InUsedAsync(int id)
    {
        const string sql = @"
            SELECT CASE
                       WHEN EXISTS (SELECT 1 FROM dbo.Loans WHERE MemberId = @id)
                       THEN 1 ELSE 0
                   END;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<bool>(sql, new { id });
    }
}
