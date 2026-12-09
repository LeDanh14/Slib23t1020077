using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.BusinessLayer
{
    /// <summary>
    /// Cung cấp các chức năng nghiệp vụ liên quan đến loại độc giả (MemberType):
    /// kiểm tra dữ liệu, kiểm tra ràng buộc nghiệp vụ và điều phối các thao tác xuống tầng dữ liệu.
    /// <para>
    /// Quy ước chung: khi dữ liệu đầu vào không hợp lệ hoặc vi phạm quy tắc nghiệp vụ thì ném ngoại lệ
    /// (<see cref="ArgumentException"/> cho dữ liệu sai hoặc trùng, <see cref="InvalidOperationException"/> cho thao tác không được phép).
    /// </para>
    /// </summary>
    public class MemberTypeService
    {
        /// <summary>Độ dài tối đa của tên loại độc giả (cột TypeName NVARCHAR(100)).</summary>
        private const int MaxNameLength = 100;

        private readonly IMemberTypeRepository _membertypeRepository;

        /// <summary>
        /// Khởi tạo <see cref="MemberTypeService"/>.
        /// </summary>
        /// <param name="repository">Đối tượng xử lý dữ liệu loại độc giả ở tầng dữ liệu.</param>
        /// <exception cref="ArgumentNullException">Khi <paramref name="repository"/> là null.</exception>
        public MemberTypeService(IMemberTypeRepository repository)
        {
            _membertypeRepository = repository ?? throw new Exception("Đối tượng xử lý dữ liệu không được để trống.");
        }

        /// <summary>
        /// Lấy danh sách toàn bộ loại độc giả.
        /// </summary>
        /// <returns>Danh sách loại độc giả (rỗng nếu chưa có dữ liệu).</returns>
        public async Task<IEnumerable<MemberType>> ListAsync()
        {
            return await _membertypeRepository.ListAsync();
        }

        /// <summary>
        /// Lấy thông tin một loại độc giả theo mã.
        /// </summary>
        /// <param name="id">Mã loại độc giả (phải lớn hơn 0).</param>
        /// <returns>Bản ghi tìm được; <c>null</c> nếu không tồn tại.</returns>
        /// <exception cref="ArgumentException">Khi <paramref name="id"/> không hợp lệ.</exception>
        public async Task<MemberType?> GetAsync(int id)
        {
            ValidateId(id);
            return await _membertypeRepository.GetAsync(id);
        }

        /// <summary>
        /// Bổ sung một loại độc giả mới.
        /// </summary>
        /// <param name="data">Thông tin cần bổ sung (mã do CSDL tự sinh nên được bỏ qua).</param>
        /// <returns>Mã của bản ghi vừa được bổ sung.</returns>
        /// <exception cref="ArgumentNullException">Khi <paramref name="data"/> là null.</exception>
        /// <exception cref="ArgumentException">Khi dữ liệu không hợp lệ hoặc bị trùng.</exception>
        public async Task<int> AddAsync(MemberType data)
        {
            MemberType item = Normalize(data);
            Validate(item);
            await EnsureNotDuplicatedAsync(item);

            item.MemberTypeId = 0;
            return await _membertypeRepository.AddAsync(item);
        }

        /// <summary>
        /// Cập nhật thông tin một loại độc giả.
        /// </summary>
        /// <param name="data">Thông tin mới (bao gồm mã cần cập nhật).</param>
        /// <returns><c>true</c> nếu cập nhật thành công; ngược lại <c>false</c>.</returns>
        /// <exception cref="ArgumentNullException">Khi <paramref name="data"/> là null.</exception>
        /// <exception cref="ArgumentException">Khi mã hoặc dữ liệu không hợp lệ hoặc bị trùng.</exception>
        /// <exception cref="InvalidOperationException">Khi bản ghi cần cập nhật không tồn tại.</exception>
        public async Task<bool> UpdateAsync(MemberType data)
        {
            MemberType item = Normalize(data);
            ValidateId(item.MemberTypeId);
            Validate(item);

            if (await _membertypeRepository.GetAsync(item.MemberTypeId) == null)
                throw new Exception("Loại độc giả cần cập nhật không tồn tại.");

            await EnsureNotDuplicatedAsync(item);

            return await _membertypeRepository.UpdateAsync(item);
        }

        /// <summary>
        /// Xóa một loại độc giả. Chỉ được xóa khi bản ghi tồn tại và chưa có độc giả nào tham chiếu đến.
        /// </summary>
        /// <param name="id">Mã loại độc giả cần xóa (phải lớn hơn 0).</param>
        /// <returns><c>true</c> nếu xóa thành công; ngược lại <c>false</c>.</returns>
        /// <exception cref="ArgumentException">Khi <paramref name="id"/> không hợp lệ.</exception>
        /// <exception cref="InvalidOperationException">Khi bản ghi không tồn tại hoặc đang được sử dụng.</exception>
        public async Task<bool> DeleteAsync(int id)
        {
            ValidateId(id);

            if (await _membertypeRepository.GetAsync(id) == null)
                throw new Exception("Loại độc giả cần xóa không tồn tại.");

            if (await _membertypeRepository.InUsedAsync(id))
                throw new Exception("Không thể xóa loại độc giả này vì đang có độc giả tham chiếu đến.");

            return await _membertypeRepository.DeleteAsync(id);
        }

        /// <summary>
        /// Kiểm tra loại độc giả có đang được sử dụng (có độc giả tham chiếu) hay không.
        /// </summary>
        /// <param name="id">Mã loại độc giả (phải lớn hơn 0).</param>
        /// <returns><c>true</c> nếu đang được sử dụng; ngược lại <c>false</c>.</returns>
        /// <exception cref="ArgumentException">Khi <paramref name="id"/> không hợp lệ.</exception>
        public async Task<bool> InUsedAsync(int id)
        {
            ValidateId(id);
            return await _membertypeRepository.InUsedAsync(id);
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
                throw new Exception("Mã loại độc giả không hợp lệ.");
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
        private static MemberType Normalize(MemberType data)
        {
            if (data == null)
                throw new Exception("Dữ liệu loại độc giả không được để trống.");

            return new MemberType
            {
                MemberTypeId = data.MemberTypeId,
                TypeName = (data.TypeName ?? string.Empty).Trim(),
                MaxActiveLoans = data.MaxActiveLoans,
                LoanPeriodDays = data.LoanPeriodDays,
                MaxRenewals = data.MaxRenewals,
                IsActive = data.IsActive
            };
        }

        /// <summary>
        /// Kiểm tra tính hợp lệ của dữ liệu (đã được chuẩn hóa).
        /// </summary>
        /// <exception cref="ArgumentException">Khi dữ liệu không hợp lệ.</exception>
        private static void Validate(MemberType item)
        {
            if (item.TypeName.Length == 0)
                throw new Exception("Tên loại độc giả không được để trống.");

            if (item.TypeName.Length > MaxNameLength)
                throw new Exception($"Tên loại độc giả không được vượt quá {MaxNameLength} ký tự.");

            if (item.MaxActiveLoans < 0)
                throw new Exception("Số sách được mượn tối đa không được là số âm.");

            if (item.LoanPeriodDays <= 0)
                throw new Exception("Số ngày của mỗi lượt mượn phải lớn hơn 0.");

            if (item.MaxRenewals < 0)
                throw new Exception("Số lần gia hạn tối đa không được là số âm.");
        }

        /// <summary>
        /// Kiểm tra tên loại độc giả chưa bị trùng với loại khác (không phân biệt hoa thường).
        /// </summary>
        /// <exception cref="ArgumentException">Khi tên loại độc giả đã tồn tại.</exception>
        private async Task EnsureNotDuplicatedAsync(MemberType item)
        {
            var list = await _membertypeRepository.ListAsync();
            bool duplicated = list.Any(x => x.MemberTypeId != item.MemberTypeId
                && string.Equals(x.TypeName, item.TypeName, StringComparison.OrdinalIgnoreCase));

            if (duplicated)
                throw new Exception("Tên loại độc giả đã tồn tại.");
        }

    }
}
