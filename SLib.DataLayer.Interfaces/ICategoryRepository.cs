using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.DataLayer.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu trên bảng Categories (phân loại sách).
    /// Kế thừa các phép xử lý chung từ <see cref="ICommonRepository{T}"/>;
    /// các phép xử lý riêng (nếu có) sẽ được khai báo bổ sung tại đây.
    /// </summary>
    public interface ICategoryRepository : ICommonRepository<Category>
    {
    }
}
