namespace SLib23t1020077.Models.Entities
{
    /// <summary>
    /// Loại thành viên/độc giả (bảng MemberTypes). Quy định chính sách mượn sách.
    /// </summary>
    public class MemberType
    {
        /// <summary>
        /// Mã loại thành viên (khóa chính, tự tăng).
        /// </summary>
        public int MemberTypeId { get; set; }

        /// <summary>
        /// Tên loại thành viên; duy nhất trong hệ thống.
        /// </summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>
        /// Số sách tối đa được mượn cùng lúc (không âm).
        /// </summary>
        public int MaxActiveLoans { get; set; } = 3;

        /// <summary>
        /// Số ngày mượn tối đa cho mỗi lượt (lớn hơn 0).
        /// </summary>
        public int LoanPeriodDays { get; set; } = 14;

        /// <summary>
        /// Số lần gia hạn tối đa (không âm).
        /// </summary>
        public int MaxRenewals { get; set; } = 0;

        /// <summary>
        /// Trạng thái hoạt động; <c>true</c> nếu đang được sử dụng.
        /// </summary>
        public bool IsActive { get; set; } = true;
    }
}
