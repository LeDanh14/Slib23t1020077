using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.BusinessLayer
{
    /// <summary>
    /// Cung cấp các chức năng nghiệp vụ liên quan đến ngôn ngữ (Language):
    /// kiểm tra dữ liệu, kiểm tra ràng buộc nghiệp vụ và điều phối các thao tác xuống tầng dữ liệu.
    /// <para>
    /// Quy ước chung: khi dữ liệu đầu vào không hợp lệ hoặc vi phạm quy tắc nghiệp vụ thì ném ngoại lệ
    /// (<see cref="ArgumentException"/> cho dữ liệu sai hoặc trùng, <see cref="InvalidOperationException"/> cho thao tác không được phép).
    /// </para>
    /// </summary>
    public class LanguageService
    {
        /// <summary>Độ dài tối đa của mã ngôn ngữ (cột LanguageCode VARCHAR(10)).</summary>
        private const int MaxCodeLength = 10;

        /// <summary>Độ dài tối đa của tên ngôn ngữ (cột LanguageName NVARCHAR(100)).</summary>
        private const int MaxNameLength = 100;

        private readonly ILanguageRepository _languageRepository;

        /// <summary>
        /// Khởi tạo <see cref="LanguageService"/>.
        /// </summary>
        /// <param name="repository">Đối tượng xử lý dữ liệu ngôn ngữ ở tầng dữ liệu.</param>
        /// <exception cref="ArgumentNullException">Khi <paramref name="repository"/> là null.</exception>
        public LanguageService(ILanguageRepository languageRepository)
        {
            _languageRepository = languageRepository ?? throw new Exception("Đối tượng xử lý dữ liệu không được để trống.");
        }

        /// <summary>
        /// Lấy danh sách toàn bộ ngôn ngữ.
        /// </summary>
        /// <returns>Danh sách ngôn ngữ (rỗng nếu chưa có dữ liệu).</returns>
        public async Task<IEnumerable<Language>> ListAsync()
        {
            return await _languageRepository.ListAsync();
        }

        /// <summary>
        /// Lấy thông tin một ngôn ngữ theo mã.
        /// </summary>
        /// <param name="id">Mã ngôn ngữ (phải lớn hơn 0).</param>
        /// <returns>Bản ghi tìm được; <c>null</c> nếu không tồn tại.</returns>
        /// <exception cref="ArgumentException">Khi <paramref name="id"/> không hợp lệ.</exception>
        public async Task<Language?> GetAsync(int id)
        {
            ValidateId(id);
            return await _languageRepository.GetAsync(id);
        }

        /// <summary>
        /// Bổ sung một ngôn ngữ mới.
        /// </summary>
        /// <param name="data">Thông tin cần bổ sung (mã do CSDL tự sinh nên được bỏ qua).</param>
        /// <returns>Mã của bản ghi vừa được bổ sung.</returns>
        /// <exception cref="ArgumentNullException">Khi <paramref name="data"/> là null.</exception>
        /// <exception cref="ArgumentException">Khi dữ liệu không hợp lệ hoặc bị trùng.</exception>
        public async Task<int> AddAsync(Language data)
        {
            Language item = Normalize(data);
            Validate(item);
            await EnsureNotDuplicatedAsync(item);

            item.LanguageId = 0;
            return await _languageRepository.AddAsync(item);
        }

        /// <summary>
        /// Cập nhật thông tin một ngôn ngữ.
        /// </summary>
        /// <param name="data">Thông tin mới (bao gồm mã cần cập nhật).</param>
        /// <returns><c>true</c> nếu cập nhật thành công; ngược lại <c>false</c>.</returns>
        /// <exception cref="ArgumentNullException">Khi <paramref name="data"/> là null.</exception>
        /// <exception cref="ArgumentException">Khi mã hoặc dữ liệu không hợp lệ hoặc bị trùng.</exception>
        /// <exception cref="InvalidOperationException">Khi bản ghi cần cập nhật không tồn tại.</exception>
        public async Task<bool> UpdateAsync(Language data)
        {
            Language item = Normalize(data);
            ValidateId(item.LanguageId);
            Validate(item);

            if (await _languageRepository.GetAsync(item.LanguageId) == null)
                throw new Exception("Ngôn ngữ cần cập nhật không tồn tại.");

            await EnsureNotDuplicatedAsync(item);

            return await _languageRepository.UpdateAsync(item);
        }

        /// <summary>
        /// Xóa một ngôn ngữ. Chỉ được xóa khi bản ghi tồn tại và chưa có sách nào tham chiếu đến.
        /// </summary>
        /// <param name="id">Mã ngôn ngữ cần xóa (phải lớn hơn 0).</param>
        /// <returns><c>true</c> nếu xóa thành công; ngược lại <c>false</c>.</returns>
        /// <exception cref="ArgumentException">Khi <paramref name="id"/> không hợp lệ.</exception>
        /// <exception cref="InvalidOperationException">Khi bản ghi không tồn tại hoặc đang được sử dụng.</exception>
        public async Task<bool> DeleteAsync(int id)
        {
            ValidateId(id);

            if (await _languageRepository.GetAsync(id) == null)
                throw new Exception("Ngôn ngữ cần xóa không tồn tại.");

            if (await _languageRepository.InUsedAsync(id))
                throw new Exception("Không thể xóa ngôn ngữ này vì đang có sách tham chiếu đến.");

            return await _languageRepository.DeleteAsync(id);
        }

        /// <summary>
        /// Kiểm tra ngôn ngữ có đang được sử dụng (có sách tham chiếu) hay không.
        /// </summary>
        /// <param name="id">Mã ngôn ngữ (phải lớn hơn 0).</param>
        /// <returns><c>true</c> nếu đang được sử dụng; ngược lại <c>false</c>.</returns>
        /// <exception cref="ArgumentException">Khi <paramref name="id"/> không hợp lệ.</exception>
        public async Task<bool> InUsedAsync(int id)
        {
            ValidateId(id);
            return await _languageRepository.InUsedAsync(id);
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
                throw new Exception("Mã ngôn ngữ không hợp lệ.");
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
        private static Language Normalize(Language data)
        {
            if (data == null)
                throw new Exception("Dữ liệu ngôn ngữ không được để trống.");

            return new Language
            {
                LanguageId = data.LanguageId,
                LanguageCode = (data.LanguageCode ?? string.Empty).Trim(),
                LanguageName = (data.LanguageName ?? string.Empty).Trim(),
                IsActive = data.IsActive
            };
        }

        /// <summary>
        /// Kiểm tra tính hợp lệ của dữ liệu (đã được chuẩn hóa).
        /// </summary>
        /// <exception cref="ArgumentException">Khi dữ liệu không hợp lệ.</exception>
        private static void Validate(Language item)
        {
            if (item.LanguageCode.Length == 0)
                throw new Exception("Mã ngôn ngữ không được để trống.");

            if (item.LanguageCode.Length > MaxCodeLength)
                throw new Exception($"Mã ngôn ngữ không được vượt quá {MaxCodeLength} ký tự.");

            if (!item.LanguageCode.All(c => char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_'))
                throw new Exception("Mã ngôn ngữ chỉ được chứa chữ cái không dấu, chữ số, dấu gạch ngang và gạch dưới (ví dụ: vi, en, zh-CN).");

            if (item.LanguageName.Length == 0)
                throw new Exception("Tên ngôn ngữ không được để trống.");

            if (item.LanguageName.Length > MaxNameLength)
                throw new Exception($"Tên ngôn ngữ không được vượt quá {MaxNameLength} ký tự.");
        }

        /// <summary>
        /// Kiểm tra mã ngôn ngữ chưa bị trùng với ngôn ngữ khác (không phân biệt hoa thường).
        /// </summary>
        /// <exception cref="ArgumentException">Khi mã ngôn ngữ đã tồn tại.</exception>
        private async Task EnsureNotDuplicatedAsync(Language item)
        {
            var list = await _languageRepository.ListAsync();
            bool duplicated = list.Any(x => x.LanguageId != item.LanguageId
                && string.Equals(x.LanguageCode, item.LanguageCode, StringComparison.OrdinalIgnoreCase));

            if (duplicated)
                throw new Exception("Mã ngôn ngữ đã tồn tại.");
        }

    }
}
