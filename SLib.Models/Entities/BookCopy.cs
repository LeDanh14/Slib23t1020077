namespace SLib23t1020077.Models.Entities
{
    /// <summary>
    /// Bản sao sách vật lý (bảng BookCopies). Mỗi đối tượng là một cuốn sách cụ thể có thể được mượn.
    /// </summary>
    public class BookCopy
    {
        /// <summary>
        /// Mã bản sao (khóa chính, tự tăng).
        /// </summary>
        public int BookCopyId { get; set; }

        /// <summary>
        /// Mã đầu sách (khóa ngoại tới <see cref="Book"/>).
        /// </summary>
        public int BookId { get; set; }

        /// <summary>
        /// Mã vạch của bản sao; duy nhất trong hệ thống.
        /// </summary>
        public string Barcode { get; set; } = string.Empty;

        /// <summary>
        /// Mã vị trí lưu trữ (khóa ngoại tới <see cref="Location"/>).
        /// </summary>
        public int? LocationId { get; set; }

        /// <summary>
        /// Ngày nhập kho.
        /// </summary>
        public DateTime? AcquisitionDate { get; set; }

        /// <summary>
        /// Giá nhập (không âm).
        /// </summary>
        public decimal? AcquisitionPrice { get; set; }

        /// <summary>
        /// Tình trạng vật lý: New, Good, Fair hoặc Damaged.
        /// </summary>
        public string CopyCondition { get; set; } = "Good";

        /// <summary>
        /// Trạng thái: Available, OnLoan, Reserved, Lost hoặc Withdrawn.
        /// </summary>
        public string CopyStatus { get; set; } = "Available";

        /// <summary>
        /// Ghi chú.
        /// </summary>
        public string? Notes { get; set; }
    }
}
