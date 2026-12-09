namespace SLib23t1020077.Models.Constants
{
    /// <summary>
    /// Chứa các hằng giá trị được sử dụng trong các cột của cơ sở dữ liệu LibraryManagementDB
    /// (các giá trị bị ràng buộc bởi CHECK constraint hoặc giá trị mặc định).
    /// Quy tắc đặt tên: TENBANG_TENCOT_GIATRI.
    /// </summary>
    public static class DatabaseConstansts
    {
        #region BookCopies.CopyCondition

        /// <summary>
        /// Giá trị "New" của tình trạng vật lý của bản sao sách (cột CopyCondition, bảng BookCopies): Mới, chưa qua sử dụng.
        /// </summary>
        public const string BOOKCOPIES_COPYCONDITION_NEW = "New";

        /// <summary>
        /// Giá trị "Good" của tình trạng vật lý của bản sao sách (cột CopyCondition, bảng BookCopies): Tốt.
        /// </summary>
        public const string BOOKCOPIES_COPYCONDITION_GOOD = "Good";

        /// <summary>
        /// Giá trị "Fair" của tình trạng vật lý của bản sao sách (cột CopyCondition, bảng BookCopies): Trung bình, có dấu hiệu sử dụng.
        /// </summary>
        public const string BOOKCOPIES_COPYCONDITION_FAIR = "Fair";

        /// <summary>
        /// Giá trị "Damaged" của tình trạng vật lý của bản sao sách (cột CopyCondition, bảng BookCopies): Hư hỏng.
        /// </summary>
        public const string BOOKCOPIES_COPYCONDITION_DAMAGED = "Damaged";

        #endregion

        #region BookCopies.CopyStatus

        /// <summary>
        /// Giá trị "Available" của trạng thái của bản sao sách (cột CopyStatus, bảng BookCopies): Sẵn sàng cho mượn.
        /// </summary>
        public const string BOOKCOPIES_COPYSTATUS_AVAILABLE = "Available";

        /// <summary>
        /// Giá trị "OnLoan" của trạng thái của bản sao sách (cột CopyStatus, bảng BookCopies): Đang được mượn.
        /// </summary>
        public const string BOOKCOPIES_COPYSTATUS_ONLOAN = "OnLoan";

        /// <summary>
        /// Giá trị "Reserved" của trạng thái của bản sao sách (cột CopyStatus, bảng BookCopies): Đã được đặt trước.
        /// </summary>
        public const string BOOKCOPIES_COPYSTATUS_RESERVED = "Reserved";

        /// <summary>
        /// Giá trị "Lost" của trạng thái của bản sao sách (cột CopyStatus, bảng BookCopies): Đã mất.
        /// </summary>
        public const string BOOKCOPIES_COPYSTATUS_LOST = "Lost";

        /// <summary>
        /// Giá trị "Withdrawn" của trạng thái của bản sao sách (cột CopyStatus, bảng BookCopies): Đã rút khỏi kho (thanh lý/ngừng lưu hành).
        /// </summary>
        public const string BOOKCOPIES_COPYSTATUS_WITHDRAWN = "Withdrawn";

        #endregion

        #region Members.Gender

        /// <summary>
        /// Giá trị "Male" của giới tính của thành viên (cột Gender, bảng Members): Nam.
        /// </summary>
        public const string MEMBERS_GENDER_MALE = "Male";

        /// <summary>
        /// Giá trị "Female" của giới tính của thành viên (cột Gender, bảng Members): Nữ.
        /// </summary>
        public const string MEMBERS_GENDER_FEMALE = "Female";

        /// <summary>
        /// Giá trị "Other" của giới tính của thành viên (cột Gender, bảng Members): Khác.
        /// </summary>
        public const string MEMBERS_GENDER_OTHER = "Other";

        #endregion

        #region Members.MemberStatus

        /// <summary>
        /// Giá trị "Active" của trạng thái của thành viên (cột MemberStatus, bảng Members): Đang hoạt động.
        /// </summary>
        public const string MEMBERS_MEMBERSTATUS_ACTIVE = "Active";

        /// <summary>
        /// Giá trị "Suspended" của trạng thái của thành viên (cột MemberStatus, bảng Members): Bị tạm ngưng.
        /// </summary>
        public const string MEMBERS_MEMBERSTATUS_SUSPENDED = "Suspended";

        /// <summary>
        /// Giá trị "Expired" của trạng thái của thành viên (cột MemberStatus, bảng Members): Đã hết hạn.
        /// </summary>
        public const string MEMBERS_MEMBERSTATUS_EXPIRED = "Expired";

        /// <summary>
        /// Giá trị "Closed" của trạng thái của thành viên (cột MemberStatus, bảng Members): Đã đóng thẻ.
        /// </summary>
        public const string MEMBERS_MEMBERSTATUS_CLOSED = "Closed";

        #endregion

        #region Loans.LoanStatus

        /// <summary>
        /// Giá trị "Active" của trạng thái của phiếu mượn (cột LoanStatus, bảng Loans): Đang hoạt động (còn sách chưa trả).
        /// </summary>
        public const string LOANS_LOANSTATUS_ACTIVE = "Active";

        /// <summary>
        /// Giá trị "Completed" của trạng thái của phiếu mượn (cột LoanStatus, bảng Loans): Đã hoàn tất.
        /// </summary>
        public const string LOANS_LOANSTATUS_COMPLETED = "Completed";

        /// <summary>
        /// Giá trị "Cancelled" của trạng thái của phiếu mượn (cột LoanStatus, bảng Loans): Đã hủy.
        /// </summary>
        public const string LOANS_LOANSTATUS_CANCELLED = "Cancelled";

        #endregion

        #region LoanItems.ItemStatus

        /// <summary>
        /// Giá trị "Borrowed" của trạng thái của từng cuốn trong phiếu mượn (cột ItemStatus, bảng LoanItems): Đang được mượn.
        /// </summary>
        public const string LOANITEMS_ITEMSTATUS_BORROWED = "Borrowed";

        /// <summary>
        /// Giá trị "Returned" của trạng thái của từng cuốn trong phiếu mượn (cột ItemStatus, bảng LoanItems): Đã trả.
        /// </summary>
        public const string LOANITEMS_ITEMSTATUS_RETURNED = "Returned";

        /// <summary>
        /// Giá trị "Lost" của trạng thái của từng cuốn trong phiếu mượn (cột ItemStatus, bảng LoanItems): Đã mất.
        /// </summary>
        public const string LOANITEMS_ITEMSTATUS_LOST = "Lost";

        #endregion

        #region LoanItems.ReturnCondition

        /// <summary>
        /// Giá trị "New" của tình trạng sách khi trả (cột ReturnCondition, bảng LoanItems): Mới.
        /// </summary>
        public const string LOANITEMS_RETURNCONDITION_NEW = "New";

        /// <summary>
        /// Giá trị "Good" của tình trạng sách khi trả (cột ReturnCondition, bảng LoanItems): Tốt.
        /// </summary>
        public const string LOANITEMS_RETURNCONDITION_GOOD = "Good";

        /// <summary>
        /// Giá trị "Fair" của tình trạng sách khi trả (cột ReturnCondition, bảng LoanItems): Trung bình.
        /// </summary>
        public const string LOANITEMS_RETURNCONDITION_FAIR = "Fair";

        /// <summary>
        /// Giá trị "Damaged" của tình trạng sách khi trả (cột ReturnCondition, bảng LoanItems): Hư hỏng.
        /// </summary>
        public const string LOANITEMS_RETURNCONDITION_DAMAGED = "Damaged";

        #endregion
    }
}