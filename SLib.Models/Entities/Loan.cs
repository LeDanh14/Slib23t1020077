namespace SLib23t1020077.Models.Entities
{
    /// <summary>
    /// Phiếu mượn sách (bảng Loans). Mỗi phiếu có thể gồm nhiều cuốn (xem <see cref="LoanItem"/>).
    /// </summary>
    public class Loan
    {
        /// <summary>
        /// Mã phiếu mượn (khóa chính, tự tăng).
        /// </summary>
        public int LoanId { get; set; }

        /// <summary>
        /// Mã phiếu mượn; duy nhất trong hệ thống.
        /// </summary>
        public string LoanCode { get; set; } = string.Empty;

        /// <summary>
        /// Mã thành viên mượn sách (khóa ngoại tới <see cref="Member"/>).
        /// </summary>
        public int MemberId { get; set; }

        /// <summary>
        /// Mã nhân viên lập phiếu (khóa ngoại tới <see cref="Employee"/>); dự phòng cho mở rộng sau.
        /// </summary>
        public int? EmployeeId { get; set; }

        /// <summary>
        /// Thời điểm lập phiếu mượn.
        /// </summary>
        public DateTime BorrowedAt { get; set; }

        /// <summary>
        /// Trạng thái: Active, Completed hoặc Cancelled.
        /// </summary>
        public string LoanStatus { get; set; } = "Active";

        /// <summary>
        /// Ghi chú.
        /// </summary>
        public string? Notes { get; set; }
    }
}
