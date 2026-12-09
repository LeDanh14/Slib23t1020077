namespace SLib23t1020077.Models.Entities
{
    /// <summary>
    /// Liên kết sách - danh mục (bảng BookCategories). Biểu diễn quan hệ nhiều - nhiều giữa <see cref="Book"/> và <see cref="Category"/>.
    /// </summary>
    public class BookCategory
    {
        /// <summary>
        /// Mã đầu sách (thuộc khóa chính, khóa ngoại tới <see cref="Book"/>).
        /// </summary>
        public int BookId { get; set; }

        /// <summary>
        /// Mã danh mục (thuộc khóa chính, khóa ngoại tới <see cref="Category"/>).
        /// </summary>
        public int CategoryId { get; set; }
    }
}
