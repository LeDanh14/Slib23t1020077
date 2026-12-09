using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.BusinessLayer
{
    /// <summary>
    /// Cung cấp các chức năng nghiệp vụ liên quan đến tác giả (Author):
    /// kiểm tra dữ liệu, điều phối các thao tác với tầng dữ liệu.
    /// Khi dữ liệu không hợp lệ, các phương thức ném <see cref="Exception"/> kèm thông báo lỗi.
    /// </summary>
    public class AuthorService
    {
        private const int AuthorNameMaxLength = 200;

        private readonly IAuthorRepository _authorRepository;

        /// <summary>
        /// Khởi tạo dịch vụ.
        /// </summary>
        /// <param name="authorRepository">Đối tượng xử lý dữ liệu tác giả.</param>
        /// <exception cref="Exception">Ném ra khi <paramref name="authorRepository"/> là <c>null</c>.</exception>
        public AuthorService(IAuthorRepository authorRepository)
        {
            _authorRepository = authorRepository
                ?? throw new Exception("Đối tượng xử lý dữ liệu tác giả không được để trống.");
        }

        /// <summary>
        /// Lấy danh sách toàn bộ tác giả.
        /// </summary>
        /// <returns>Danh sách tác giả; rỗng nếu chưa có dữ liệu.</returns>
        public async Task<IEnumerable<Author>> ListAsync()
        {
            return await _authorRepository.ListAsync();
        }

        /// <summary>
        /// Lấy thông tin một tác giả.
        /// </summary>
        /// <param name="id">Mã tác giả.</param>
        /// <returns>Tác giả tìm được; <c>null</c> nếu không tồn tại.</returns>
        /// <exception cref="Exception">Ném ra khi mã tác giả không hợp lệ.</exception>
        public async Task<Author?> GetAsync(int id)
        {
            ValidateId(id);
            return await _authorRepository.GetAsync(id);
        }

        /// <summary>
        /// Bổ sung một tác giả mới.
        /// </summary>
        /// <param name="data">Thông tin tác giả cần bổ sung.</param>
        /// <returns>Mã của tác giả vừa được bổ sung.</returns>
        /// <exception cref="Exception">Ném ra khi dữ liệu không hợp lệ.</exception>
        public async Task<int> AddAsync(Author data)
        {
            ValidateAndNormalize(data);
            return await _authorRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin một tác giả.
        /// </summary>
        /// <param name="data">Thông tin tác giả cần cập nhật (bao gồm mã tác giả).</param>
        /// <returns><c>true</c> nếu cập nhật thành công.</returns>
        /// <exception cref="Exception">Ném ra khi dữ liệu không hợp lệ hoặc tác giả không tồn tại.</exception>
        public async Task<bool> UpdateAsync(Author data)
        {
            if (data == null)
                throw new Exception("Dữ liệu tác giả không được để trống.");

            ValidateId(data.AuthorId);
            await EnsureExistsAsync(data.AuthorId);
            ValidateAndNormalize(data);

            return await _authorRepository.UpdateAsync(data);
        }

        /// <summary>
        /// Xóa một tác giả. Không cho phép xóa nếu tác giả đang được tham chiếu bởi dữ liệu khác.
        /// </summary>
        /// <param name="id">Mã tác giả cần xóa.</param>
        /// <returns><c>true</c> nếu xóa thành công.</returns>
        /// <exception cref="Exception">Ném ra khi mã không hợp lệ, tác giả không tồn tại hoặc đang được sử dụng.</exception>
        public async Task<bool> DeleteAsync(int id)
        {
            ValidateId(id);
            await EnsureExistsAsync(id);

            if (await _authorRepository.InUsedAsync(id))
                throw new Exception("Không thể xóa tác giả vì đang có sách tham chiếu đến tác giả này.");

            return await _authorRepository.DeleteAsync(id);
        }

        /// <summary>
        /// Kiểm tra một tác giả có đang được tham chiếu bởi dữ liệu khác hay không.
        /// </summary>
        /// <param name="id">Mã tác giả cần kiểm tra.</param>
        /// <returns><c>true</c> nếu đang được sử dụng; ngược lại là <c>false</c>.</returns>
        /// <exception cref="Exception">Ném ra khi mã tác giả không hợp lệ.</exception>
        public async Task<bool> InUsedAsync(int id)
        {
            ValidateId(id);
            return await _authorRepository.InUsedAsync(id);
        }

        #region Private helpers

        /// <summary>
        /// Kiểm tra mã tác giả hợp lệ (lớn hơn 0).
        /// </summary>
        private static void ValidateId(int id)
        {
            if (id <= 0)
                throw new Exception("Mã tác giả không hợp lệ.");
        }

        /// <summary>
        /// Kiểm tra tác giả có tồn tại hay không.
        /// </summary>
        private async Task EnsureExistsAsync(int id)
        {
            if (await _authorRepository.GetAsync(id) == null)
                throw new Exception("Không tìm thấy tác giả.");
        }

        /// <summary>
        /// Kiểm tra tính hợp lệ của dữ liệu tác giả đồng thời chuẩn hóa dữ liệu (cắt khoảng trắng thừa).
        /// </summary>
        private static void ValidateAndNormalize(Author? data)
        {
            if (data == null)
                throw new Exception("Dữ liệu tác giả không được để trống.");

            data.AuthorName = (data.AuthorName ?? string.Empty).Trim();
            if (data.AuthorName.Length == 0)
                throw new Exception("Tên tác giả không được để trống.");
            if (data.AuthorName.Length > AuthorNameMaxLength)
                throw new Exception($"Tên tác giả không được vượt quá {AuthorNameMaxLength} ký tự.");

            data.Biography = string.IsNullOrWhiteSpace(data.Biography) ? null : data.Biography.Trim();

            DateTime today = DateTime.Today;

            if (data.BirthDate.HasValue)
            {
                data.BirthDate = data.BirthDate.Value.Date;
                if (data.BirthDate.Value > today)
                    throw new Exception("Ngày sinh không được lớn hơn ngày hiện tại.");
            }

            if (data.DeathDate.HasValue)
            {
                data.DeathDate = data.DeathDate.Value.Date;
                if (data.DeathDate.Value > today)
                    throw new Exception("Ngày mất không được lớn hơn ngày hiện tại.");
                if (data.BirthDate.HasValue && data.DeathDate.Value < data.BirthDate.Value)
                    throw new Exception("Ngày mất không được nhỏ hơn ngày sinh.");
            }
        }

        #endregion
    }
}