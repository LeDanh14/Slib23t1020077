namespace SLib23t1020077.Models.Entities
{
    /// <summary>
    /// Ngôn ngữ của sách (bảng Languages).
    /// </summary>
    public class Language
    {
        /// <summary>
        /// Mã ngôn ngữ (khóa chính, tự tăng).
        /// </summary>
        public int LanguageId { get; set; }

        /// <summary>
        /// Mã ngôn ngữ (ví dụ: vi, en); duy nhất trong hệ thống.
        /// </summary>
        public string LanguageCode { get; set; } = string.Empty;

        /// <summary>
        /// Tên ngôn ngữ.
        /// </summary>
        public string LanguageName { get; set; } = string.Empty;

        /// <summary>
        /// Trạng thái hoạt động; <c>true</c> nếu đang được sử dụng.
        /// </summary>
        public bool IsActive { get; set; } = true;
    }
}
