using System.Collections.Generic;
using System.Threading.Tasks;

namespace SLib23t1020077.DataLayer.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu chung trên các bảng danh mục có khóa chính kiểu số nguyên
    /// (ví dụ: Authors, Publishers, Languages, Categories, Locations, MemberTypes).
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu (Entity) tương ứng với bảng cần xử lý.</typeparam>
    public interface ICommonRepository<T> where T : class
    {
        /// <summary>
        /// Lấy danh sách toàn bộ dữ liệu của bảng.
        /// </summary>
        /// <returns>Danh sách các bản ghi; trả về danh sách rỗng nếu không có dữ liệu.</returns>
        Task<IEnumerable<T>> ListAsync();

        /// <summary>
        /// Lấy thông tin của một bản ghi dựa vào mã (id).
        /// </summary>
        /// <param name="id">Mã của bản ghi cần lấy.</param>
        /// <returns>Bản ghi tìm được; <c>null</c> nếu không tồn tại.</returns>
        Task<T?> GetAsync(int id);

        /// <summary>
        /// Bổ sung một bản ghi mới vào bảng.
        /// </summary>
        /// <param name="data">Dữ liệu của bản ghi cần bổ sung.</param>
        /// <returns>Mã (id) của bản ghi vừa được bổ sung.</returns>
        Task<int> AddAsync(T data);

        /// <summary>
        /// Cập nhật thông tin của một bản ghi.
        /// </summary>
        /// <param name="data">Dữ liệu cần cập nhật (bao gồm mã của bản ghi).</param>
        /// <returns><c>true</c> nếu cập nhật thành công; <c>false</c> nếu không có bản ghi nào được cập nhật.</returns>
        Task<bool> UpdateAsync(T data);

        /// <summary>
        /// Xóa một bản ghi dựa vào mã (id).
        /// </summary>
        /// <param name="id">Mã của bản ghi cần xóa.</param>
        /// <returns><c>true</c> nếu xóa thành công; <c>false</c> nếu không có bản ghi nào bị xóa.</returns>
        Task<bool> DeleteAsync(int id);

        /// <summary>
        /// Kiểm tra một bản ghi có đang được tham chiếu bởi dữ liệu ở các bảng khác hay không.
        /// </summary>
        /// <param name="id">Mã của bản ghi cần kiểm tra.</param>
        /// <returns><c>true</c> nếu bản ghi đang có dữ liệu tham chiếu (không nên xóa); ngược lại là <c>false</c>.</returns>
        Task<bool> InUsedAsync(int id);
    }
}