namespace SLib23t1020077.Models.Entities
{
    /// <summary>
    /// Thành viên/độc giả của thư viện (bảng Members).
    /// </summary>
    public class Member
    {
        /// <summary>
        /// Mã thành viên (khóa chính, tự tăng).
        /// </summary>
        public int MemberId { get; set; }

        /// <summary>
        /// Mã thẻ thành viên; duy nhất trong hệ thống.
        /// </summary>
        public string MemberCode { get; set; } = string.Empty;

        /// <summary>
        /// Mã loại thành viên (khóa ngoại tới <see cref="MemberType"/>).
        /// </summary>
        public int MemberTypeId { get; set; }

        /// <summary>
        /// Họ và tên.
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Ngày sinh.
        /// </summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>
        /// Giới tính: Male, Female hoặc Other.
        /// </summary>
        public string? Gender { get; set; }

        /// <summary>
        /// Địa chỉ email.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Số điện thoại.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Địa chỉ liên lạc.
        /// </summary>
        public string? Address { get; set; }

        /// <summary>
        /// Cơ quan/tổ chức/trường học công tác hoặc học tập.
        /// </summary>
        public string? Organization { get; set; }

        /// <summary>
        /// Thời điểm đăng ký thành viên.
        /// </summary>
        public DateTime RegisteredAt { get; set; }

        /// <summary>
        /// Ngày hết hạn thẻ; không được nhỏ hơn ngày đăng ký.
        /// </summary>
        public DateTime? ExpiredAt { get; set; }

        /// <summary>
        /// Trạng thái: Active, Suspended, Expired hoặc Closed.
        /// </summary>
        public string MemberStatus { get; set; } = "Active";

        /// <summary>
        /// Ghi chú.
        /// </summary>
        public string? Notes { get; set; }
    }
}
