using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.BusinessLayer
{
    /// <summary>
    /// Cung cấp các chức năng nghiệp vụ liên quan đến phân loại sách (Category):
    /// kiểm tra dữ liệu, kiểm tra ràng buộc nghiệp vụ và điều phối các thao tác xuống tầng dữ liệu.
    /// Khi dữ liệu không hợp lệ, các phương thức ném <see cref="Exception"/> kèm thông báo lỗi.
    /// </summary>
    public class CategoryService
    {
        /// <summary>Độ dài tối đa của tên phân loại (cột CategoryName NVARCHAR(150)).</summary>
        private const int MaxNameLength = 150;

        /// <summary>Độ dài tối đa của mô tả (cột Description NVARCHAR(500)).</summary>
        private const int MaxDescriptionLength = 500;

        private readonly ICategoryRepository _repository;

        /// <summary>
        /// Khởi tạo dịch vụ.
        /// </summary>
        /// <param name="repository">Đối tượng xử lý dữ liệu phân loại sách ở tầng dữ liệu.</param>
        public CategoryService(ICategoryRepository repository)
        {
            _repository = repository ?? throw new Exception("Đối tượng xử lý dữ liệu không được để trống.");
        }

        /// <summary>
        /// Lấy danh sách toàn bộ phân loại sách.
        /// </summary>
        public async Task<IEnumerable<Category>> ListAsync()
        {
            return await _repository.ListAsync();
        }

        /// <summary>
        /// Lấy thông tin một phân loại sách theo mã.
        /// </summary>
        /// <param name="id">Mã phân loại (phải lớn hơn 0).</param>
        /// <returns>Bản ghi tìm được; <c>null</c> nếu không tồn tại.</returns>
        public async Task<Category?> GetAsync(int id)
        {
            ValidateId(id);
            return await _repository.GetAsync(id);
        }

        /// <summary>
        /// Bổ sung một phân loại sách mới.
        /// </summary>
        /// <param name="data">Thông tin cần bổ sung.</param>
        /// <returns>Mã của bản ghi vừa được bổ sung.</returns>
        public async Task<int> AddAsync(Category data)
        {
            Category item = Normalize(data);
            Validate(item);
            await EnsureParentValidAsync(item);

            item.CategoryId = 0;
            return await _repository.AddAsync(item);
        }

        /// <summary>
        /// Cập nhật thông tin một phân loại sách.
        /// </summary>
        /// <param name="data">Thông tin mới (bao gồm mã cần cập nhật).</param>
        /// <returns><c>true</c> nếu cập nhật thành công.</returns>
        public async Task<bool> UpdateAsync(Category data)
        {
            Category item = Normalize(data);
            ValidateId(item.CategoryId);
            Validate(item);

            if (await _repository.GetAsync(item.CategoryId) == null)
                throw new Exception("Phân loại sách cần cập nhật không tồn tại.");

            await EnsureParentValidAsync(item);

            return await _repository.UpdateAsync(item);
        }

        /// <summary>
        /// Xóa một phân loại sách. Chỉ được xóa khi bản ghi tồn tại và chưa có sách hoặc phân loại con nào tham chiếu đến.
        /// </summary>
        /// <param name="id">Mã phân loại cần xóa.</param>
        /// <returns><c>true</c> nếu xóa thành công.</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            ValidateId(id);

            if (await _repository.GetAsync(id) == null)
                throw new Exception("Phân loại sách cần xóa không tồn tại.");

            if (await _repository.InUsedAsync(id))
                throw new Exception("Không thể xóa phân loại sách này vì đang có sách hoặc phân loại con tham chiếu đến.");

            return await _repository.DeleteAsync(id);
        }

        /// <summary>
        /// Kiểm tra phân loại sách có đang được sử dụng (có sách hoặc phân loại con tham chiếu) hay không.
        /// </summary>
        /// <param name="id">Mã phân loại cần kiểm tra.</param>
        public async Task<bool> InUsedAsync(int id)
        {
            ValidateId(id);
            return await _repository.InUsedAsync(id);
        }

        // =====================================================
        // Các hàm hỗ trợ kiểm tra và chuẩn hóa dữ liệu
        // =====================================================

        private static void ValidateId(int id)
        {
            if (id <= 0)
                throw new Exception("Mã phân loại sách không hợp lệ.");
        }

        private static string? NullIfEmpty(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Tạo bản sao đã chuẩn hóa của dữ liệu đầu vào (cắt khoảng trắng thừa, chuỗi tùy chọn rỗng đổi thành null).
        /// </summary>
        private static Category Normalize(Category data)
        {
            if (data == null)
                throw new Exception("Dữ liệu phân loại sách không được để trống.");

            return new Category
            {
                CategoryId = data.CategoryId,
                CategoryName = (data.CategoryName ?? string.Empty).Trim(),
                ParentCategoryId = data.ParentCategoryId,
                Description = NullIfEmpty(data.Description),
                IsActive = data.IsActive
            };
        }

        private static void Validate(Category item)
        {
            if (item.CategoryName.Length == 0)
                throw new Exception("Tên phân loại sách không được để trống.");

            if (item.CategoryName.Length > MaxNameLength)
                throw new Exception($"Tên phân loại sách không được vượt quá {MaxNameLength} ký tự.");

            if (item.Description != null && item.Description.Length > MaxDescriptionLength)
                throw new Exception($"Mô tả không được vượt quá {MaxDescriptionLength} ký tự.");
        }

        /// <summary>
        /// Kiểm tra phân loại cha: phải tồn tại, không được là chính nó và không được tạo vòng lặp cha - con.
        /// </summary>
        private async Task EnsureParentValidAsync(Category item)
        {
            if (!item.ParentCategoryId.HasValue)
                return;

            int parentId = item.ParentCategoryId.Value;

            if (parentId <= 0)
                throw new Exception("Phân loại cha không hợp lệ.");

            if (parentId == item.CategoryId)
                throw new Exception("Phân loại sách không thể là phân loại cha của chính nó.");

            var all = (await _repository.ListAsync()).ToDictionary(c => c.CategoryId);

            if (!all.ContainsKey(parentId))
                throw new Exception("Phân loại cha không tồn tại.");

            // Đi ngược lên chuỗi cha của phân loại cha, nếu gặp lại chính phân loại này thì bị vòng lặp
            int? current = parentId;
            var visited = new HashSet<int>();
            while (current.HasValue && visited.Add(current.Value))
            {
                if (item.CategoryId != 0 && current.Value == item.CategoryId)
                    throw new Exception("Phân loại cha không hợp lệ vì tạo thành vòng lặp phân cấp.");

                current = all.TryGetValue(current.Value, out var node) ? node.ParentCategoryId : null;
            }
        }
    }
}
