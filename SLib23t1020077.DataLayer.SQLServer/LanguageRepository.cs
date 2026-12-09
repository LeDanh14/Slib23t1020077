using Dapper;
using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.DataLayer.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu trên bảng Languages (ngôn ngữ) bằng Dapper.
    /// </summary>
    public class LanguageRepository : ILanguageRepository
    {
        private readonly DbHelper _dbHelper;

        /// <summary>
        /// Khởi tạo repository.
        /// </summary>
        /// <param name="dbHelper">Đối tượng hỗ trợ tạo kết nối đến cơ sở dữ liệu.</param>
        public LanguageRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<Language>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"SELECT * FROM dbo.Languages ORDER BY LanguageName";
            return await connection.QueryAsync<Language>(sql);
        }

        /// <inheritdoc/>
        public async Task<Language?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"SELECT * FROM dbo.Languages WHERE LanguageId = @id";
            return await connection.QueryFirstOrDefaultAsync<Language>(sql, new { id });
        }

        /// <inheritdoc/>
        public async Task<int> AddAsync(Language data)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                INSERT INTO dbo.Languages (LanguageCode, LanguageName, IsActive)
                VALUES (@LanguageCode, @LanguageName, @IsActive);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <inheritdoc/>
        public async Task<bool> UpdateAsync(Language data)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                UPDATE dbo.Languages
                SET LanguageCode = @LanguageCode,
                    LanguageName = @LanguageName,
                    IsActive = @IsActive
                WHERE LanguageId = @LanguageId";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <inheritdoc/>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"DELETE FROM dbo.Languages WHERE LanguageId = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        /// <inheritdoc/>
        /// <remarks>Kiểm tra ngôn ngữ có đang được tham chiếu bởi đầu sách (Books) hay không.</remarks>
        public async Task<bool> InUsedAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                SELECT CASE WHEN
                    EXISTS (SELECT 1 FROM dbo.Books WHERE LanguageId = @id)
                THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }
    }
}
