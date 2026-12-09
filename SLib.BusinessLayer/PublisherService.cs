using System.Net.Mail;
using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.BusinessLayer
{
    /// <summary>
    /// Cung cấp các chức năng nghiệp vụ liên quan đến nhà xuất bản (Publisher):
    /// kiểm tra dữ liệu, kiểm tra ràng buộc nghiệp vụ và điều phối các thao tác xuống tầng dữ liệu.
    /// <para>
    /// Quy ước chung: khi dữ liệu đầu vào không hợp lệ hoặc vi phạm quy tắc nghiệp vụ thì ném ngoại lệ
    /// (<see cref="ArgumentException"/> cho dữ liệu sai, <see cref="InvalidOperationException"/> cho thao tác không được phép).
    /// </para>
    /// </summary>
    public class PublisherService
    {
        /// <summary>Độ dài tối đa của tên nhà xuất bản (cột PublisherName NVARCHAR(200)).</summary>
        private const int MaxNameLength = 200;

        /// <summary>Độ dài tối đa của địa chỉ (cột Address NVARCHAR(300)).</summary>
        private const int MaxAddressLength = 300;

        /// <summary>Độ dài tối đa của số điện thoại (cột Phone VARCHAR(20)).</summary>
        private const int MaxPhoneLength = 20;

        /// <summary>Độ dài tối đa của email (cột Email VARCHAR(254)).</summary>
        private const int MaxEmailLength = 254;

        /// <summary>Độ dài tối đa của website (cột Website VARCHAR(300)).</summary>
        private const int MaxWebsiteLength = 300;

        private readonly IPublisherRepository _publisherRepository;

        /// <summary>
        /// Khởi tạo <see cref="PublisherService"/>.
        /// </summary>
        /// <param name="publisherRepository">Đối tượng xử lý dữ liệu nhà xuất bản ở tầng dữ liệu.</param>
        /// <exception cref="ArgumentNullException">Khi <paramref name="publisherRepository"/> là null.</exception>
        public PublisherService(IPublisherRepository publisherRepository)
        {
            _publisherRepository = publisherRepository ?? throw new Exception("Đối tượng xử lý dữ liệu không được để trống.");
        }

        /// <summary>
        /// Lấy danh sách toàn bộ nhà xuất bản.
        /// </summary>
        /// <returns>Danh sách nhà xuất bản (rỗng nếu chưa có dữ liệu).</returns>
        public async Task<IEnumerable<Publisher>> ListAsync()
        {
            return await _publisherRepository.ListAsync();
        }

        /// <summary>
        /// Lấy thông tin một nhà xuất bản theo mã.
        /// </summary>
        /// <param name="id">Mã nhà xuất bản (phải lớn hơn 0).</param>
        /// <returns>Nhà xuất bản tìm được; <c>null</c> nếu không tồn tại.</returns>
        /// <exception cref="ArgumentException">Khi <paramref name="id"/> không hợp lệ.</exception>
        public async Task<Publisher?> GetAsync(int id)
        {
            ValidateId(id);
            return await _publisherRepository.GetAsync(id);
        }

        /// <summary>
        /// Bổ sung một nhà xuất bản mới.
        /// </summary>
        /// <param name="data">Thông tin nhà xuất bản cần bổ sung (mã do CSDL tự sinh nên được bỏ qua).</param>
        /// <returns>Mã của nhà xuất bản vừa được bổ sung.</returns>
        /// <exception cref="ArgumentNullException">Khi <paramref name="data"/> là null.</exception>
        /// <exception cref="ArgumentException">Khi dữ liệu không hợp lệ.</exception>
        public async Task<int> AddAsync(Publisher data)
        {
            Publisher publisher = Normalize(data);
            Validate(publisher);

            publisher.PublisherId = 0;
            return await _publisherRepository.AddAsync(publisher);
        }

        /// <summary>
        /// Cập nhật thông tin một nhà xuất bản.
        /// </summary>
        /// <param name="data">Thông tin mới của nhà xuất bản (bao gồm mã cần cập nhật).</param>
        /// <returns><c>true</c> nếu cập nhật thành công; ngược lại <c>false</c>.</returns>
        /// <exception cref="ArgumentNullException">Khi <paramref name="data"/> là null.</exception>
        /// <exception cref="ArgumentException">Khi mã hoặc dữ liệu không hợp lệ.</exception>
        /// <exception cref="InvalidOperationException">Khi nhà xuất bản cần cập nhật không tồn tại.</exception>
        public async Task<bool> UpdateAsync(Publisher data)
        {
            Publisher publisher = Normalize(data);
            ValidateId(publisher.PublisherId);
            Validate(publisher);

            if (await _publisherRepository.GetAsync(publisher.PublisherId) == null)
                throw new Exception("Nhà xuất bản cần cập nhật không tồn tại.");

            return await _publisherRepository.UpdateAsync(publisher);
        }

        /// <summary>
        /// Xóa một nhà xuất bản. Chỉ được xóa khi nhà xuất bản tồn tại và chưa có sách nào tham chiếu đến.
        /// </summary>
        /// <param name="id">Mã nhà xuất bản cần xóa (phải lớn hơn 0).</param>
        /// <returns><c>true</c> nếu xóa thành công; ngược lại <c>false</c>.</returns>
        /// <exception cref="ArgumentException">Khi <paramref name="id"/> không hợp lệ.</exception>
        /// <exception cref="InvalidOperationException">Khi nhà xuất bản không tồn tại hoặc đang được sử dụng.</exception>
        public async Task<bool> DeleteAsync(int id)
        {
            ValidateId(id);

            if (await _publisherRepository.GetAsync(id) == null)
                throw new Exception("Nhà xuất bản cần xóa không tồn tại.");

            if (await _publisherRepository.InUsedAsync(id))
                throw new Exception("Không thể xóa nhà xuất bản này vì đang có sách tham chiếu đến.");

            return await _publisherRepository.DeleteAsync(id);
        }

        /// <summary>
        /// Kiểm tra nhà xuất bản có đang được sử dụng (có sách tham chiếu) hay không.
        /// </summary>
        /// <param name="id">Mã nhà xuất bản (phải lớn hơn 0).</param>
        /// <returns><c>true</c> nếu đang được sử dụng; ngược lại <c>false</c>.</returns>
        /// <exception cref="ArgumentException">Khi <paramref name="id"/> không hợp lệ.</exception>
        public async Task<bool> InUsedAsync(int id)
        {
            ValidateId(id);
            return await _publisherRepository.InUsedAsync(id);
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
                throw new Exception("Mã nhà xuất bản không hợp lệ.");
        }

        /// <summary>
        /// Đổi chuỗi rỗng hoặc toàn khoảng trắng thành null, ngược lại cắt khoảng trắng đầu/cuối.
        /// </summary>
        private static string? NullIfEmpty(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Tạo bản sao đã chuẩn hóa của dữ liệu đầu vào (cắt khoảng trắng thừa, chuỗi rỗng đổi thành null),
        /// không làm thay đổi đối tượng gốc do nơi gọi truyền vào.
        /// </summary>
        /// <exception cref="ArgumentNullException">Khi <paramref name="data"/> là null.</exception>
        private static Publisher Normalize(Publisher data)
        {
            if (data == null)
                throw new Exception("Dữ liệu nhà xuất bản không được để trống.");

            return new Publisher
            {
                PublisherId = data.PublisherId,
                PublisherName = (data.PublisherName ?? string.Empty).Trim(),
                Address = NullIfEmpty(data.Address),
                Phone = NullIfEmpty(data.Phone),
                Email = NullIfEmpty(data.Email),
                Website = NullIfEmpty(data.Website),
                IsActive = data.IsActive,
                CreatedAt = data.CreatedAt
            };
        }

        /// <summary>
        /// Kiểm tra tính hợp lệ của dữ liệu nhà xuất bản (đã được chuẩn hóa).
        /// </summary>
        /// <exception cref="ArgumentException">Khi dữ liệu không hợp lệ.</exception>
        private static void Validate(Publisher publisher)
        {
            if (publisher.PublisherName.Length == 0)
                throw new Exception("Tên nhà xuất bản không được để trống.");

            if (publisher.PublisherName.Length > MaxNameLength)
                throw new Exception($"Tên nhà xuất bản không được vượt quá {MaxNameLength} ký tự.");

            if (publisher.Address != null && publisher.Address.Length > MaxAddressLength)
                throw new Exception($"Địa chỉ không được vượt quá {MaxAddressLength} ký tự.");

            if (publisher.Phone != null)
            {
                if (publisher.Phone.Length > MaxPhoneLength)
                    throw new Exception($"Số điện thoại không được vượt quá {MaxPhoneLength} ký tự.");

                if (!publisher.Phone.All(c => char.IsAsciiDigit(c) || c == ' ' || c == '+' || c == '-' || c == '(' || c == ')' || c == '.'))
                    throw new Exception("Số điện thoại chỉ được chứa chữ số, khoảng trắng và các ký tự + - ( ) .");
            }

            if (publisher.Email != null)
            {
                if (publisher.Email.Length > MaxEmailLength)
                    throw new Exception($"Email không được vượt quá {MaxEmailLength} ký tự.");

                if (!IsValidEmail(publisher.Email))
                    throw new Exception("Email không hợp lệ.");
            }

            if (publisher.Website != null)
            {
                if (publisher.Website.Length > MaxWebsiteLength)
                    throw new Exception($"Website không được vượt quá {MaxWebsiteLength} ký tự.");

                if (!IsValidWebsite(publisher.Website))
                    throw new Exception("Website không hợp lệ (phải bắt đầu bằng http:// hoặc https://).");
            }
        }

        /// <summary>
        /// Kiểm tra email có đúng định dạng hay không.
        /// </summary>
        private static bool IsValidEmail(string email)
        {
            try
            {
                var address = new MailAddress(email);
                return address.Address == email;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        /// <summary>
        /// Kiểm tra website là địa chỉ tuyệt đối dùng giao thức http hoặc https.
        /// </summary>
        private static bool IsValidWebsite(string website)
        {
            return Uri.TryCreate(website, UriKind.Absolute, out Uri? uri)
                   && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }
    }
}
