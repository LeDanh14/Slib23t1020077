using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace SLib23t1020077.DataLayer.SQLServer
{
    /// <summary>
    /// Lớp hỗ trợ tạo kết nối đến cơ sở dữ liệu SQL Server.
    /// Được truyền vào constructor của các lớp cài đặt Repository.
    /// </summary>
    public class DbHelper
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo đối tượng, đọc chuỗi kết nối "DefaultConnection" từ cấu hình ứng dụng.
        /// </summary>
        /// <param name="configuration">Đối tượng cấu hình ứng dụng (appsettings.json).</param>
        public DbHelper(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        }

        /// <summary>
        /// Tạo một kết nối mới đến cơ sở dữ liệu.
        /// Kết nối chưa được mở; người gọi chịu trách nhiệm giải phóng (Dispose) sau khi sử dụng.
        /// </summary>
        /// <returns>Đối tượng <see cref="SqlConnection"/> mới.</returns>
        public SqlConnection GetConnection() => new SqlConnection(_connectionString);
    }
}
