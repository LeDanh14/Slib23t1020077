using Dapper;
using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.DataLayer.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu trên bảng Publishers (nhà xuất bản) bằng Dapper.
    /// </summary>
    public class PublisherRepository : IPublisherRepository
    {
        private readonly DbHelper _dbHelper;

        /// <summary>
        /// Khởi tạo repository.
        /// </summary>
        /// <param name="dbHelper">Đối tượng hỗ trợ tạo kết nối đến cơ sở dữ liệu.</param>
        public PublisherRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<Publisher>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"SELECT * FROM dbo.Publishers ORDER BY PublisherName";
            return await connection.QueryAsync<Publisher>(sql);
        }

        /// <inheritdoc/>
        public async Task<Publisher?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"SELECT * FROM dbo.Publishers WHERE PublisherId = @id";
            return await connection.QueryFirstOrDefaultAsync<Publisher>(sql, new { id });
        }

        /// <inheritdoc/>
        public async Task<int> AddAsync(Publisher data)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                INSERT INTO dbo.Publishers (PublisherName, Address, Phone, Email, Website, IsActive)
                VALUES (@PublisherName, @Address, @Phone, @Email, @Website, @IsActive);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <inheritdoc/>
        public async Task<bool> UpdateAsync(Publisher data)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                UPDATE dbo.Publishers
                SET PublisherName = @PublisherName,
                    Address = @Address,
                    Phone = @Phone,
                    Email = @Email,
                    Website = @Website,
                    IsActive = @IsActive
                WHERE PublisherId = @PublisherId";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <inheritdoc/>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"DELETE FROM dbo.Publishers WHERE PublisherId = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        /// <inheritdoc/>
        /// <remarks>Kiểm tra nhà xuất bản có đang được tham chiếu bởi đầu sách (Books) hay không.</remarks>
        public async Task<bool> InUsedAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                SELECT CASE WHEN
                    EXISTS (SELECT 1 FROM dbo.Books WHERE PublisherId = @id)
                THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }
    }
}
