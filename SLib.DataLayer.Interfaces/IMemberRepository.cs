using SLib23t1020077.Models.DTOS;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.DataLayer.Interfaces;

/// <summary>
/// Định nghĩa các phép xử lý dữ liệu trên bảng <c>Members</c> (độc giả).
/// </summary>
public interface IMemberRepository
{
    /// <summary>
    /// Tìm kiếm, lọc danh sách độc giả có phân trang.
    /// </summary>
    /// <param name="page">Số trang cần lấy (bắt đầu từ 1).</param>
    /// <param name="pageSize">Số dòng hiển thị trên mỗi trang.</param>
    /// <param name="searchValue">Từ khóa tìm kiếm tương đối theo họ tên độc giả (bỏ qua nếu rỗng).</param>
    /// <param name="memberTypeId">Mã loại độc giả cần lọc (0 hoặc nhỏ hơn để lấy tất cả).</param>
    /// <param name="memberStatus">Trạng thái cần lọc (bỏ qua nếu rỗng).</param>
    /// <returns>Danh sách <see cref="MemberDTO"/> thuộc trang yêu cầu.</returns>
    Task<IEnumerable<MemberDTO>> ListAsync(int page = 1, int pageSize = 10, string searchValue = "", int memberTypeId = 0, string memberStatus = "");

    /// <summary>
    /// Đếm tổng số độc giả thỏa mãn điều kiện tìm kiếm và lọc.
    /// </summary>
    /// <param name="searchValue">Từ khóa tìm kiếm tương đối theo họ tên độc giả.</param>
    /// <param name="memberTypeId">Mã loại độc giả cần lọc.</param>
    /// <param name="memberStatus">Trạng thái cần lọc.</param>
    /// <returns>Tổng số bản ghi khớp điều kiện.</returns>
    Task<int> CountAsync(string searchValue = "", int memberTypeId = 0, string memberStatus = "");

    /// <summary>
    /// Lấy thông tin chi tiết của một độc giả (bao gồm tên phân loại) theo mã.
    /// </summary>
    /// <param name="id">Mã độc giả (<c>MemberId</c>).</param>
    /// <returns>Đối tượng <see cref="MemberDTO"/> tìm được; <c>null</c> nếu không tồn tại.</returns>
    Task<MemberDTO?> GetAsync(int id);

    /// <summary>
    /// Lấy mã số thẻ (<c>MemberCode</c>) lớn nhất theo tiền tố năm (ví dụ: <c>"MB-2026-"</c>)
    /// để phục vụ việc sinh mã thẻ tự động.
    /// </summary>
    /// <param name="prefix">Tiền tố mã thẻ (ví dụ: <c>"MB-2026-"</c>).</param>
    /// <returns>Mã thẻ lớn nhất hiện có; <c>null</c> nếu chưa có mã nào khớp tiền tố.</returns>
    Task<string?> GetMaxMemberCodeByPrefixAsync(string prefix);

    /// <summary>
    /// Kiểm tra mã số thẻ (<c>MemberCode</c>) đã tồn tại trong hệ thống hay chưa.
    /// </summary>
    /// <param name="memberCode">Mã số thẻ cần kiểm tra.</param>
    /// <returns><c>true</c> nếu mã đã tồn tại; ngược lại là <c>false</c>.</returns>
    Task<bool> ExistsMemberCodeAsync(string memberCode);

    /// <summary>
    /// Bổ sung một độc giả mới vào cơ sở dữ liệu.
    /// </summary>
    /// <param name="data">Dữ liệu độc giả cần bổ sung.</param>
    /// <returns>Mã độc giả (<c>MemberId</c>) vừa được tự sinh.</returns>
    Task<int> AddAsync(Member data);

    /// <summary>
    /// Cập nhật thông tin hồ sơ của độc giả (không thay đổi <c>MemberCode</c>,
    /// <c>RegisteredAt</c>, <c>ExpiredAt</c> và <c>MemberStatus</c>).
    /// </summary>
    /// <param name="data">Dữ liệu cập nhật của độc giả.</param>
    /// <returns><c>true</c> nếu cập nhật thành công; <c>false</c> nếu không tìm thấy bản ghi.</returns>
    Task<bool> UpdateAsync(Member data);

    /// <summary>
    /// Cập nhật trạng thái khóa/mở khóa và ghi chú của độc giả.
    /// </summary>
    /// <param name="memberId">Mã độc giả.</param>
    /// <param name="memberStatus">Trạng thái mới (<c>"Active"</c>, <c>"Expired"</c>, <c>"Suspended"</c>).</param>
    /// <param name="notes">Ghi chú cập nhật (ví dụ: lý do khóa thẻ).</param>
    /// <returns><c>true</c> nếu cập nhật thành công; <c>false</c> nếu không tìm thấy bản ghi.</returns>
    Task<bool> UpdateStatusAsync(int memberId, string memberStatus, string? notes);

    /// <summary>
    /// Gia hạn thẻ thành viên (cập nhật ngày hết hạn và trạng thái hoạt động).
    /// </summary>
    /// <param name="memberId">Mã độc giả.</param>
    /// <param name="expiredAt">Ngày hết hạn mới.</param>
    /// <param name="memberStatus">Trạng thái sau gia hạn.</param>
    /// <returns><c>true</c> nếu gia hạn thành công; <c>false</c> nếu không tìm thấy bản ghi.</returns>
    Task<bool> RenewCardAsync(int memberId, DateTime expiredAt, string memberStatus);

    /// <summary>
    /// Xóa một độc giả khỏi cơ sở dữ liệu theo mã.
    /// </summary>
    /// <param name="id">Mã độc giả cần xóa.</param>
    /// <returns><c>true</c> nếu xóa thành công; <c>false</c> nếu không tìm thấy bản ghi.</returns>
    Task<bool> DeleteAsync(int id);

    /// <summary>
    /// Kiểm tra xem độc giả có đang phát sinh dữ liệu liên quan ở bảng <c>Loans</c> hay không.
    /// </summary>
    /// <param name="id">Mã độc giả cần kiểm tra.</param>
    /// <returns><c>true</c> nếu độc giả đã có phiếu mượn (không thể xóa); ngược lại là <c>false</c>.</returns>
    Task<bool> InUsedAsync(int id);
}
