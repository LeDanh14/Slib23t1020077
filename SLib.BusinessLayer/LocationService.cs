using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.BusinessLayer
{
    /// <summary>
    /// Cung cấp các chức năng nghiệp vụ liên quan đến vị trí lưu trữ (Location):
    /// kiểm tra dữ liệu, kiểm tra ràng buộc nghiệp vụ và điều phối các thao tác xuống tầng dữ liệu.
    /// <para>
    /// Quy ước chung: khi dữ liệu đầu vào không hợp lệ hoặc vi phạm quy tắc nghiệp vụ thì ném ngoại lệ
    /// (<see cref="ArgumentException"/> cho dữ liệu sai hoặc trùng, <see cref="InvalidOperationException"/> cho thao tác không được phép).
    /// </para>
    /// </summary>
    public class LocationService
    {
        /// <summary>Độ dài tối đa của mã vị trí (cột LocationCode VARCHAR(30)).</summary>
        private const int MaxCodeLength = 30;

        /// <summary>Độ dài tối đa của tên vị trí (cột LocationName NVARCHAR(150)).</summary>
        private const int MaxNameLength = 150;

        /// <summary>Độ dài tối đa của tầng (cột Floor NVARCHAR(30)).</summary>
        private const int MaxFloorLength = 30;

        /// <summary>Độ dài tối đa của phòng (cột Room NVARCHAR(50)).</summary>
        private const int MaxRoomLength = 50;

        /// <summary>Độ dài tối đa của giá/kệ (cột Shelf NVARCHAR(50)).</summary>
        private const int MaxShelfLength = 50;

        /// <summary>Độ dài tối đa của mô tả (cột Description NVARCHAR(300)).</summary>
        private const int MaxDescriptionLength = 300;

        private readonly ILocationRepository _locationRepository;

        /// <summary>
        /// Khởi tạo <see cref="LocationService"/>.
        /// </summary>
        /// <param name="repository">Đối tượng xử lý dữ liệu vị trí lưu trữ ở tầng dữ liệu.</param>
        /// <exception cref="ArgumentNullException">Khi <paramref name="repository"/> là null.</exception>
        public LocationService(ILocationRepository repository)
        {
            _locationRepository = repository ?? throw new Exception("Đối tượng xử lý dữ liệu không được để trống.");
        }

        /// <summary>
        /// Lấy danh sách toàn bộ vị trí lưu trữ.
        /// </summary>
        /// <returns>Danh sách vị trí lưu trữ (rỗng nếu chưa có dữ liệu).</returns>
        public async Task<IEnumerable<Location>> ListAsync()
        {
            return await _locationRepository.ListAsync();
        }

        /// <summary>
        /// Lấy thông tin một vị trí lưu trữ theo mã.
        /// </summary>
        /// <param name="id">Mã vị trí lưu trữ (phải lớn hơn 0).</param>
        /// <returns>Bản ghi tìm được; <c>null</c> nếu không tồn tại.</returns>
        /// <exception cref="ArgumentException">Khi <paramref name="id"/> không hợp lệ.</exception>
        public async Task<Location?> GetAsync(int id)
        {
            ValidateId(id);
            return await _locationRepository.GetAsync(id);
        }

        /// <summary>
        /// Bổ sung một vị trí lưu trữ mới.
        /// </summary>
        /// <param name="data">Thông tin cần bổ sung (mã do CSDL tự sinh nên được bỏ qua).</param>
        /// <returns>Mã của bản ghi vừa được bổ sung.</returns>
        /// <exception cref="ArgumentNullException">Khi <paramref name="data"/> là null.</exception>
        /// <exception cref="ArgumentException">Khi dữ liệu không hợp lệ hoặc bị trùng.</exception>
        public async Task<int> AddAsync(Location data)
        {
            Location item = Normalize(data);
            Validate(item);
            await EnsureNotDuplicatedAsync(item);

            item.LocationId = 0;
            return await _locationRepository.AddAsync(item);
        }

        /// <summary>
        /// Cập nhật thông tin một vị trí lưu trữ.
        /// </summary>
        /// <param name="data">Thông tin mới (bao gồm mã cần cập nhật).</param>
        /// <returns><c>true</c> nếu cập nhật thành công; ngược lại <c>false</c>.</returns>
        /// <exception cref="ArgumentNullException">Khi <paramref name="data"/> là null.</exception>
        /// <exception cref="ArgumentException">Khi mã hoặc dữ liệu không hợp lệ hoặc bị trùng.</exception>
        /// <exception cref="InvalidOperationException">Khi bản ghi cần cập nhật không tồn tại.</exception>
        public async Task<bool> UpdateAsync(Location data)
        {
            Location item = Normalize(data);
            ValidateId(item.LocationId);
            Validate(item);

            if (await _locationRepository.GetAsync(item.LocationId) == null)
                throw new Exception("Vị trí lưu trữ cần cập nhật không tồn tại.");

            await EnsureNotDuplicatedAsync(item);

            return await _locationRepository.UpdateAsync(item);
        }

        /// <summary>
        /// Xóa một vị trí lưu trữ. Chỉ được xóa khi bản ghi tồn tại và chưa có bản sách nào tham chiếu đến.
        /// </summary>
        /// <param name="id">Mã vị trí lưu trữ cần xóa (phải lớn hơn 0).</param>
        /// <returns><c>true</c> nếu xóa thành công; ngược lại <c>false</c>.</returns>
        /// <exception cref="ArgumentException">Khi <paramref name="id"/> không hợp lệ.</exception>
        /// <exception cref="InvalidOperationException">Khi bản ghi không tồn tại hoặc đang được sử dụng.</exception>
        public async Task<bool> DeleteAsync(int id)
        {
            ValidateId(id);

            if (await _locationRepository.GetAsync(id) == null)
                throw new Exception("Vị trí lưu trữ cần xóa không tồn tại.");

            if (await _locationRepository.InUsedAsync(id))
                throw new Exception("Không thể xóa vị trí lưu trữ này vì đang có bản sách tham chiếu đến.");

            return await _locationRepository.DeleteAsync(id);
        }

        /// <summary>
        /// Kiểm tra vị trí lưu trữ có đang được sử dụng (có bản sách tham chiếu) hay không.
        /// </summary>
        /// <param name="id">Mã vị trí lưu trữ (phải lớn hơn 0).</param>
        /// <returns><c>true</c> nếu đang được sử dụng; ngược lại <c>false</c>.</returns>
        /// <exception cref="ArgumentException">Khi <paramref name="id"/> không hợp lệ.</exception>
        public async Task<bool> InUsedAsync(int id)
        {
            ValidateId(id);
            return await _locationRepository.InUsedAsync(id);
        }

        // =====================================================
        // Các hàm hỗ trợ kiểm tra và chuẩn hóa dữ liệu
        // =====================================================

        /// <summary>
        /// Kiểm tra mã hợp lệ (lớn hơn 0).
        /// </summary>
        private static void ValidateId(int id)
        {
            if (id <= 0)
                throw new Exception("Mã vị trí lưu trữ không hợp lệ.");
        }

        /// <summary>
        /// Đổi chuỗi rỗng hoặc toàn khoảng trắng thành null, ngược lại cắt khoảng trắng đầu/cuối.
        /// </summary>
        private static string? NullIfEmpty(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Tạo bản sao đã chuẩn hóa của dữ liệu đầu vào (cắt khoảng trắng thừa, chuỗi tùy chọn rỗng đổi thành null),
        /// không làm thay đổi đối tượng gốc do nơi gọi truyền vào.
        /// </summary>
        /// <exception cref="ArgumentNullException">Khi <paramref name="data"/> là null.</exception>
        private static Location Normalize(Location data)
        {
            if (data == null)
                throw new Exception("Dữ liệu vị trí lưu trữ không được để trống.");

            return new Location
            {
                LocationId = data.LocationId,
                LocationCode = (data.LocationCode ?? string.Empty).Trim(),
                LocationName = (data.LocationName ?? string.Empty).Trim(),
                Floor = NullIfEmpty(data.Floor),
                Room = NullIfEmpty(data.Room),
                Shelf = NullIfEmpty(data.Shelf),
                Description = NullIfEmpty(data.Description),
                IsActive = data.IsActive
            };
        }

        /// <summary>
        /// Kiểm tra tính hợp lệ của dữ liệu (đã được chuẩn hóa).
        /// </summary>
        /// <exception cref="ArgumentException">Khi dữ liệu không hợp lệ.</exception>
        private static void Validate(Location item)
        {
            if (item.LocationCode.Length == 0)
                throw new Exception("Mã vị trí không được để trống.");

            if (item.LocationCode.Length > MaxCodeLength)
                throw new Exception($"Mã vị trí không được vượt quá {MaxCodeLength} ký tự.");

            if (!item.LocationCode.All(c => char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_' || c == '.' || c == '/'))
                throw new Exception("Mã vị trí chỉ được chứa chữ cái không dấu, chữ số và các ký tự - _ . / (không có khoảng trắng).");

            if (item.LocationName.Length == 0)
                throw new Exception("Tên vị trí không được để trống.");

            if (item.LocationName.Length > MaxNameLength)
                throw new Exception($"Tên vị trí không được vượt quá {MaxNameLength} ký tự.");

            if (item.Floor != null && item.Floor.Length > MaxFloorLength)
                throw new Exception($"Tầng không được vượt quá {MaxFloorLength} ký tự.");

            if (item.Room != null && item.Room.Length > MaxRoomLength)
                throw new Exception($"Phòng không được vượt quá {MaxRoomLength} ký tự.");

            if (item.Shelf != null && item.Shelf.Length > MaxShelfLength)
                throw new Exception($"Giá/kệ không được vượt quá {MaxShelfLength} ký tự.");

            if (item.Description != null && item.Description.Length > MaxDescriptionLength)
                throw new Exception($"Mô tả không được vượt quá {MaxDescriptionLength} ký tự.");
        }

        /// <summary>
        /// Kiểm tra mã vị trí chưa bị trùng với vị trí khác (không phân biệt hoa thường).
        /// </summary>
        /// <exception cref="ArgumentException">Khi mã vị trí đã tồn tại.</exception>
        private async Task EnsureNotDuplicatedAsync(Location item)
        {
            var list = await _locationRepository.ListAsync();
            bool duplicated = list.Any(x => x.LocationId != item.LocationId
                && string.Equals(x.LocationCode, item.LocationCode, StringComparison.OrdinalIgnoreCase));

            if (duplicated)
                throw new Exception("Mã vị trí đã tồn tại.");
        }

    }
}
