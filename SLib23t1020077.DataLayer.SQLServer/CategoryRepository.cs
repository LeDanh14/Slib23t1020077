using Dapper;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.DataLayer.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu trên bảng Categories (danh mục sách) bằng Dapper.
    /// </summary>
    public class CategoryRepository : SLib23t1020077.DataLayer.Interfaces.ICategoryRepository
    {
        private readonly DbHelper _dbHelper;

        /// <summary>
        /// Khởi tạo repository.
        /// </summary>
        /// <param name="dbHelper">Đối tượng hỗ trợ tạo kết nối đến cơ sở dữ liệu.</param>
        public CategoryRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<Category>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"SELECT * FROM dbo.Categories ORDER BY CategoryName";
            return await connection.QueryAsync<Category>(sql);
        }

        /// <inheritdoc/>
        public async Task<Category?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"SELECT * FROM dbo.Categories WHERE CategoryId = @id";
            return await connection.QueryFirstOrDefaultAsync<Category>(sql, new { id });
        }

        /// <inheritdoc/>
        public async Task<int> AddAsync(Category data)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                INSERT INTO dbo.Categories (CategoryName, ParentCategoryId, Description, IsActive)
                VALUES (@CategoryName, @ParentCategoryId, @Description, @IsActive);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <inheritdoc/>
        public async Task<bool> UpdateAsync(Category data)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                UPDATE dbo.Categories
                SET CategoryName = @CategoryName,
                    ParentCategoryId = @ParentCategoryId,
                    Description = @Description,
                    IsActive = @IsActive
                WHERE CategoryId = @CategoryId";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <inheritdoc/>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"DELETE FROM dbo.Categories WHERE CategoryId = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        /// <inheritdoc/>
        /// <remarks>Kiểm tra danh mục sách có đang được tham chiếu bởi sách (BookCategories) hoặc danh mục con (Categories) hay không.</remarks>
        public async Task<bool> InUsedAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            const string sql = @"
                SELECT CASE WHEN
                    EXISTS (SELECT 1 FROM dbo.BookCategories WHERE CategoryId = @id) OR
                    EXISTS (SELECT 1 FROM dbo.Categories WHERE ParentCategoryId = @id)
                THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }
    }
}
