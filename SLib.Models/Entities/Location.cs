namespace SLib23t1020077.Models.Entities
{
    /// <summary>
    /// Vị trí lưu trữ sách trong thư viện (bảng Locations).
    /// </summary>
    public class Location
    {
        /// <summary>
        /// Mã vị trí (khóa chính, tự tăng).
        /// </summary>
        public int LocationId { get; set; }

        /// <summary>
        /// Mã vị trí; duy nhất trong hệ thống.
        /// </summary>
        public string LocationCode { get; set; } = string.Empty;

        /// <summary>
        /// Tên vị trí.
        /// </summary>
        public string LocationName { get; set; } = string.Empty;

        /// <summary>
        /// Tầng.
        /// </summary>
        public string? Floor { get; set; }

        /// <summary>
        /// Phòng.
        /// </summary>
        public string? Room { get; set; }

        /// <summary>
        /// Kệ sách.
        /// </summary>
        public string? Shelf { get; set; }

        /// <summary>
        /// Mô tả vị trí.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Trạng thái hoạt động; <c>true</c> nếu đang được sử dụng.
        /// </summary>
        public bool IsActive { get; set; } = true;
    }
}
