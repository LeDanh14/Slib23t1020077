namespace SLib23t1020077.Models.Entities
{
    /// <summary>
    /// Chi tiết phiếu mượn (bảng LoanItems). Mỗi đối tượng ứng với một bản sao sách trong phiếu mượn.
    /// </summary>
    public class LoanItem
    {
        /// <summary>
        /// Mã chi tiết phiếu mượn (khóa chính, tự tăng).
        /// </summary>
        public int LoanItemId { get; set; }

        /// <summary>
        /// Mã phiếu mượn (khóa ngoại tới <see cref="Loan"/>).
        /// </summary>
        public int LoanId { get; set; }

        /// <summary>
        /// Mã bản sao được mượn (khóa ngoại tới <see cref="BookCopy"/>).
        /// </summary>
        public int BookCopyId { get; set; }

        /// <summary>
        /// Hạn trả sách.
        /// </summary>
        public DateTime DueAt { get; set; }

        /// <summary>
        /// Thời điểm trả sách; <c>null</c> khi đang mượn, bắt buộc có khi đã trả hoặc mất.
        /// </summary>
        public DateTime? ReturnedAt { get; set; }

        /// <summary>
        /// Trạng thái: Borrowed, Returned hoặc Lost.
        /// </summary>
        public string ItemStatus { get; set; } = "Borrowed";

        /// <summary>
        /// Tình trạng sách khi trả: New, Good, Fair hoặc Damaged.
        /// </summary>
        public string? ReturnCondition { get; set; }

        /// <summary>
        /// Ghi chú.
        /// </summary>
        public string? Notes { get; set; }
    }
}
