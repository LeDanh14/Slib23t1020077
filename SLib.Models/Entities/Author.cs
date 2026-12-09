namespace SLib23t1020077.Models.Entities
{
    /// <summary>
    /// Tác giả (bảng Authors). Lưu thông tin người sáng tác sách.
    /// </summary>
    public class Author
    {
        /// <summary>
        /// Mã tác giả (khóa chính, tự tăng).
        /// </summary>
        public int AuthorId { get; set; }

        /// <summary>
        /// Tên tác giả.
        /// </summary>
        public string AuthorName { get; set; } = string.Empty;

        /// <summary>
        /// Tiểu sử tác giả.
        /// </summary>
        public string? Biography { get; set; }

        /// <summary>
        /// Ngày sinh của tác giả.
        /// </summary>
        public DateTime? BirthDate { get; set; }

        /// <summary>
        /// Ngày mất của tác giả (nếu có); không được nhỏ hơn ngày sinh.
        /// </summary>
        public DateTime? DeathDate { get; set; }

        /// <summary>
        /// Trạng thái hoạt động; <c>true</c> nếu đang được sử dụng.
        /// </summary>
        public bool IsActive { get; set; } = true;
    }
}
