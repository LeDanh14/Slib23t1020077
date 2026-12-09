using Dapper;
using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.DataLayer.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu trên bảng MemberTypes (loại thành viên) bằng Dapper.
    /// </summary>
    public class MemberTypeRepository : IMemberTypeRepository
    {
        private readonly DbHelper _dbHelper;

        /// <summary>
        /// Khởi tạo repository.
        /// </summary>
        /// <param name="dbHelper">Đối tượng hỗ trợ tạo kết nối đến cơ sở dữ liệu.</param>
        public MemberTypeRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<MemberType>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"SELECT * FROM dbo.MemberTypes ORDER BY TypeName";
            return await connection.QueryAsync<MemberType>(sql);
        }

        /// <inheritdoc/>
        public async Task<MemberType?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"SELECT * FROM dbo.MemberTypes WHERE MemberTypeId = @id";
            return await connection.QueryFirstOrDefaultAsync<MemberType>(sql, new { id });
        }

        /// <inheritdoc/>
        public async Task<int> AddAsync(MemberType data)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                INSERT INTO dbo.MemberTypes (TypeName, MaxActiveLoans, LoanPeriodDays, MaxRenewals, IsActive)
                VALUES (@TypeName, @MaxActiveLoans, @LoanPeriodDays, @MaxRenewals, @IsActive);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <inheritdoc/>
        public async Task<bool> UpdateAsync(MemberType data)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                UPDATE dbo.MemberTypes
                SET TypeName = @TypeName,
                    MaxActiveLoans = @MaxActiveLoans,
                    LoanPeriodDays = @LoanPeriodDays,
                    MaxRenewals = @MaxRenewals,
                    IsActive = @IsActive
                WHERE MemberTypeId = @MemberTypeId";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <inheritdoc/>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"DELETE FROM dbo.MemberTypes WHERE MemberTypeId = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        /// <inheritdoc/>
        /// <remarks>Kiểm tra loại thành viên có đang được tham chiếu bởi thành viên (Members) hay không.</remarks>
        public async Task<bool> InUsedAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                SELECT CASE WHEN
                    EXISTS (SELECT 1 FROM dbo.Members WHERE MemberTypeId = @id)
                THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }
    }
}
