namespace SLib23t1020077.Models.Entities
{
    /// <summary>
    /// Nhà xuất bản (bảng Publishers). Lưu thông tin đơn vị xuất bản sách.
    /// </summary>
    public class Publisher
    {
        /// <summary>
        /// Mã nhà xuất bản (khóa chính, tự tăng).
        /// </summary>
        public int PublisherId { get; set; }

        /// <summary>
        /// Tên nhà xuất bản.
        /// </summary>
        public string PublisherName { get; set; } = string.Empty;

        /// <summary>
        /// Địa chỉ nhà xuất bản.
        /// </summary>
        public string? Address { get; set; }

        /// <summary>
        /// Số điện thoại liên hệ.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Địa chỉ email liên hệ.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Địa chỉ website.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Trạng thái hoạt động; <c>true</c> nếu đang được sử dụng.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Thời điểm tạo bản ghi.
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }
}
