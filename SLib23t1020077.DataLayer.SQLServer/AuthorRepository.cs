using Dapper;
using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.Entities;
using System.Net;

namespace SLib23t1020077.DataLayer.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu trên bảng Authors (tác giả) bằng Dapper.
    /// </summary>
    public class AuthorRepository : IAuthorRepository
    {
        private readonly DbHelper _dbHelper;

        /// <summary>
        /// Khởi tạo repository.
        /// </summary>
        /// <param name="dbHelper">Đối tượng hỗ trợ tạo kết nối đến cơ sở dữ liệu.</param>
        public AuthorRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<Author>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"SELECT * FROM dbo.Authors ORDER BY AuthorName";
            return await connection.QueryAsync<Author>(sql);
        }

        /// <inheritdoc/>
        public async Task<Author?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"SELECT * FROM dbo.Authors WHERE AuthorId = @id";
            return await connection.QueryFirstOrDefaultAsync<Author>(sql, new { id });
        }

        /// <inheritdoc/>
        public async Task<int> AddAsync(Author data)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                INSERT INTO dbo.Authors (AuthorName, Biography, BirthDate, DeathDate, IsActive)
                VALUES (@AuthorName, @Biography, @BirthDate, @DeathDate, @IsActive);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <inheritdoc/>
        public async Task<bool> UpdateAsync(Author data)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                UPDATE dbo.Authors
                SET AuthorName = @AuthorName,
                    Biography = @Biography,
                    BirthDate = @BirthDate,
                    DeathDate = @DeathDate,
                    IsActive = @IsActive
                WHERE AuthorId = @AuthorId";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <inheritdoc/>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"DELETE FROM dbo.Authors WHERE AuthorId = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        /// <inheritdoc/>
        /// <remarks>Kiểm tra tác giả có đang được tham chiếu bởi đầu sách (BookAuthors) hay không.</remarks>
        public async Task<bool> InUsedAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                SELECT CASE WHEN
                    EXISTS (SELECT 1 FROM dbo.BookAuthors WHERE AuthorId = @id)
                THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }
    }
}
