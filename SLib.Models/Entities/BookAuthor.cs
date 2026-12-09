namespace SLib23t1020077.Models.Entities
{
    /// <summary>
    /// Liên kết sách - tác giả (bảng BookAuthors). Biểu diễn quan hệ nhiều - nhiều giữa <see cref="Book"/> và <see cref="Author"/>.
    /// </summary>
    public class BookAuthor
    {
        /// <summary>
        /// Mã đầu sách (thuộc khóa chính, khóa ngoại tới <see cref="Book"/>).
        /// </summary>
        public int BookId { get; set; }

        /// <summary>
        /// Mã tác giả (thuộc khóa chính, khóa ngoại tới <see cref="Author"/>).
        /// </summary>
        public int AuthorId { get; set; }

        /// <summary>
        /// Thứ tự của tác giả trên sách (lớn hơn 0).
        /// </summary>
        public short AuthorOrder { get; set; } = 1;

        /// <summary>
        /// Vai trò đóng góp (ví dụ: tác giả chính, dịch giả, biên tập).
        /// </summary>
        public string? Contribution { get; set; }
    }
}
