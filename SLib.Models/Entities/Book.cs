namespace SLib23t1020077.Models.Entities
{
    /// <summary>
    /// Đầu sách (bảng Books). Biểu diễn thông tin chung của một ấn phẩm, không phải từng cuốn sách vật lý (xem <see cref="BookCopy"/>).
    /// </summary>
    public class Book
    {
        /// <summary>
        /// Mã đầu sách (khóa chính, tự tăng).
        /// </summary>
        public int BookId { get; set; }

        /// <summary>
        /// Mã số sách tiêu chuẩn quốc tế; nếu có thì phải duy nhất.
        /// </summary>
        public string? ISBN { get; set; }

        /// <summary>
        /// Nhan đề sách.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Phụ đề của sách.
        /// </summary>
        public string? Subtitle { get; set; }

        /// <summary>
        /// Mã nhà xuất bản (khóa ngoại tới <see cref="Publisher"/>).
        /// </summary>
        public int? PublisherId { get; set; }

        /// <summary>
        /// Mã ngôn ngữ (khóa ngoại tới <see cref="Language"/>).
        /// </summary>
        public int? LanguageId { get; set; }

        /// <summary>
        /// Năm xuất bản (trong khoảng 1000 - 9999).
        /// </summary>
        public short? PublicationYear { get; set; }

        /// <summary>
        /// Lần tái bản/phiên bản.
        /// </summary>
        public string? Edition { get; set; }

        /// <summary>
        /// Mô tả/tóm tắt nội dung sách.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Số trang (nếu có thì phải lớn hơn 0).
        /// </summary>
        public int? PageCount { get; set; }

        /// <summary>
        /// Đường dẫn ảnh bìa sách.
        /// </summary>
        public string? CoverImagePath { get; set; }

        /// <summary>
        /// Trạng thái hoạt động; <c>true</c> nếu đang được sử dụng.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Thời điểm tạo bản ghi.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Thời điểm cập nhật gần nhất.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }
    }
}
