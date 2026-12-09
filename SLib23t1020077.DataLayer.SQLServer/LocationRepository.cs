using Dapper;
using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.DataLayer.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu trên bảng Locations (vị trí lưu trữ) bằng Dapper.
    /// </summary>
    public class LocationRepository : ILocationRepository
    {
        private readonly DbHelper _dbHelper;

        /// <summary>
        /// Khởi tạo repository.
        /// </summary>
        /// <param name="dbHelper">Đối tượng hỗ trợ tạo kết nối đến cơ sở dữ liệu.</param>
        public LocationRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<Location>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"SELECT * FROM dbo.Locations ORDER BY LocationName";
            return await connection.QueryAsync<Location>(sql);
        }

        /// <inheritdoc/>
        public async Task<Location?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"SELECT * FROM dbo.Locations WHERE LocationId = @id";
            return await connection.QueryFirstOrDefaultAsync<Location>(sql, new { id });
        }

        /// <inheritdoc/>
        public async Task<int> AddAsync(Location data)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                INSERT INTO dbo.Locations (LocationCode, LocationName, Floor, Room, Shelf, Description, IsActive)
                VALUES (@LocationCode, @LocationName, @Floor, @Room, @Shelf, @Description, @IsActive);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <inheritdoc/>
        public async Task<bool> UpdateAsync(Location data)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                UPDATE dbo.Locations
                SET LocationCode = @LocationCode,
                    LocationName = @LocationName,
                    Floor = @Floor,
                    Room = @Room,
                    Shelf = @Shelf,
                    Description = @Description,
                    IsActive = @IsActive
                WHERE LocationId = @LocationId";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <inheritdoc/>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"DELETE FROM dbo.Locations WHERE LocationId = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        /// <inheritdoc/>
        /// <remarks>Kiểm tra vị trí lưu trữ có đang được tham chiếu bởi bản sao sách (BookCopies) hay không.</remarks>
        public async Task<bool> InUsedAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                SELECT CASE WHEN
                    EXISTS (SELECT 1 FROM dbo.BookCopies WHERE LocationId = @id)
                THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }
    }
}
