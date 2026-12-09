namespace SLib23t1020077.Models.Entities
{
    /// <summary>
    /// Thể loại/danh mục sách (bảng Categories). Hỗ trợ cấu trúc phân cấp cha - con.
    /// </summary>
    public class Category
    {
        /// <summary>
        /// Mã danh mục (khóa chính, tự tăng).
        /// </summary>
        public int CategoryId { get; set; }

        /// <summary>
        /// Tên danh mục.
        /// </summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>
        /// Mã danh mục cha; <c>null</c> nếu là danh mục gốc. Không được trùng với chính nó.
        /// </summary>
        public int? ParentCategoryId { get; set; }

        /// <summary>
        /// Mô tả danh mục.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Trạng thái hoạt động; <c>true</c> nếu đang được sử dụng.
        /// </summary>
        public bool IsActive { get; set; } = true;
    }
}
