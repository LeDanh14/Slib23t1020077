using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.Constants;
using SLib23t1020077.Models.DTOS;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.BusinessLayer;

/// <summary>
/// Cung cấp các chức năng nghiệp vụ liên quan đến độc giả (<see cref="Member"/> / <see cref="MemberDTO"/>):
/// tìm kiếm lọc phân trang, bổ sung (tự sinh mã thẻ, mặc định hạn 1 năm), cập nhật hồ sơ,
/// khóa/mở khóa thẻ, gia hạn thẻ và xóa độc giả.
/// </summary>
public class MemberService
{
    private const int FullNameMaxLength = 200;
    private const int EmailMaxLength = 254;
    private const int PhoneMaxLength = 20;
    private const int AddressMaxLength = 300;
    private const int OrganizationMaxLength = 200;
    private const int NotesMaxLength = 500;
    private const int DefaultValidityYears = 1;

    private readonly IMemberRepository _memberRepository;
    private readonly IMemberTypeRepository _memberTypeRepository;

    /// <summary>
    /// Khởi tạo dịch vụ nghiệp vụ độc giả.
    /// </summary>
    /// <param name="memberRepository">Repository xử lý dữ liệu độc giả.</param>
    /// <param name="memberTypeRepository">Repository xử lý dữ liệu loại độc giả.</param>
    public MemberService(IMemberRepository memberRepository, IMemberTypeRepository memberTypeRepository)
    {
        ArgumentNullException.ThrowIfNull(memberRepository);
        ArgumentNullException.ThrowIfNull(memberTypeRepository);

        _memberRepository = memberRepository;
        _memberTypeRepository = memberTypeRepository;
    }

    /// <summary>
    /// Tìm kiếm, lọc danh sách độc giả có phân trang và trả về kèm tổng số dòng tìm được.
    /// </summary>
    public async Task<(IEnumerable<MemberDTO> Items, int RowCount)> ListAsync(
        int page = 1,
        int pageSize = 10,
        string searchValue = "",
        int memberTypeId = 0,
        string memberStatus = "")
    {
        if (page <= 0) page = 1;
        if (pageSize <= 0) pageSize = 10;

        int rowCount = await _memberRepository.CountAsync(searchValue, memberTypeId, memberStatus);
        var items = await _memberRepository.ListAsync(page, pageSize, searchValue, memberTypeId, memberStatus);

        return (items, rowCount);
    }

    /// <summary>
    /// Lấy thông tin chi tiết của một độc giả theo mã.
    /// </summary>
    public async Task<MemberDTO?> GetAsync(int id)
    {
        ValidateId(id);
        return await _memberRepository.GetAsync(id);
    }

    /// <summary>
    /// Bổ sung một độc giả mới: tự động sinh <c>MemberCode</c>, gán <c>RegisteredAt</c> hiện tại,
    /// <c>ExpiredAt</c> mặc định 1 năm và trạng thái mặc định là <c>"Active"</c>.
    /// </summary>
    public async Task<int> AddAsync(Member data)
    {
        ArgumentNullException.ThrowIfNull(data);

        Normalize(data);
        await ValidateProfileDataAsync(data);

        DateTime now = DateTime.Now;
        data.MemberCode = await GenerateNextMemberCodeAsync(now.Year);
        data.RegisteredAt = now;
        data.ExpiredAt = now.Date.AddYears(DefaultValidityYears);
        data.MemberStatus = DatabaseConstansts.MEMBERS_MEMBERSTATUS_ACTIVE;

        return await _memberRepository.AddAsync(data);
    }

    /// <summary>
    /// Cập nhật thông tin hồ sơ của độc giả đã có (không thay đổi trạng thái và thời gian hết hạn thẻ).
    /// </summary>
    public async Task<bool> UpdateAsync(Member data)
    {
        ArgumentNullException.ThrowIfNull(data);

        ValidateId(data.MemberId);
        Normalize(data);
        await ValidateProfileDataAsync(data);

        return await _memberRepository.UpdateAsync(data);
    }

    /// <summary>
    /// Khóa thẻ độc giả (chuyển trạng thái sang <c>"Suspended"</c>, kèm lý do vào <c>Notes</c> nếu có nhập).
    /// </summary>
    /// <param name="memberId">Mã độc giả cần khóa.</param>
    /// <param name="reason">Lý do khóa thẻ (tùy chọn; nếu nhập sẽ ghi vào trường <c>Notes</c>).</param>
    public async Task<bool> LockAsync(int memberId, string? reason = null)
    {
        ValidateId(memberId);

        var member = await _memberRepository.GetAsync(memberId);
        if (member == null)
            return false;

        if (member.MemberStatus == DatabaseConstansts.MEMBERS_MEMBERSTATUS_CLOSED)
            throw new ValidationException("Thẻ độc giả đã đóng, không thể thực hiện khóa.");

        if (member.MemberStatus == DatabaseConstansts.MEMBERS_MEMBERSTATUS_SUSPENDED)
            throw new ValidationException("Thẻ độc giả này hiện đang bị khóa.");

        string? updatedNotes = member.Notes;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            string trimmedReason = reason.Trim();
            if (trimmedReason.Length > NotesMaxLength)
                throw new ValidationException($"Lý do khóa thẻ không được vượt quá {NotesMaxLength} ký tự.");

            updatedNotes = trimmedReason;
        }

        return await _memberRepository.UpdateStatusAsync(
            memberId,
            DatabaseConstansts.MEMBERS_MEMBERSTATUS_SUSPENDED,
            updatedNotes);
    }

    /// <summary>
    /// Mở khóa thẻ độc giả: chuyển về <c>"Active"</c> nếu thẻ còn hạn hoặc vô thời hạn,
    /// hoặc chuyển về <c>"Expired"</c> nếu thẻ đã quá ngày hết hạn.
    /// </summary>
    /// <param name="memberId">Mã độc giả cần mở khóa.</param>
    public async Task<bool> UnlockAsync(int memberId)
    {
        ValidateId(memberId);

        var member = await _memberRepository.GetAsync(memberId);
        if (member == null)
            return false;

        if (member.MemberStatus == DatabaseConstansts.MEMBERS_MEMBERSTATUS_CLOSED)
            throw new ValidationException("Thẻ độc giả đã đóng, không thể mở khóa.");

        if (member.MemberStatus != DatabaseConstansts.MEMBERS_MEMBERSTATUS_SUSPENDED)
            throw new ValidationException("Chỉ có thể mở khóa cho thẻ đang ở trạng thái tạm khóa.");

        string targetStatus = (member.ExpiredAt.HasValue && member.ExpiredAt.Value.Date < DateTime.Today)
            ? DatabaseConstansts.MEMBERS_MEMBERSTATUS_EXPIRED
            : DatabaseConstansts.MEMBERS_MEMBERSTATUS_ACTIVE;

        return await _memberRepository.UpdateStatusAsync(memberId, targetStatus, member.Notes);
    }

    /// <summary>
    /// Gia hạn thẻ độc giả thêm mặc định 1 năm.
    /// Chỉ cho phép gia hạn khi thẻ đang ở trạng thái <c>"Active"</c> hoặc <c>"Expired"</c>.
    /// Nếu thẻ đang <c>"Expired"</c>, trạng thái sẽ tự động chuyển về <c>"Active"</c>.
    /// </summary>
    /// <param name="memberId">Mã độc giả cần gia hạn.</param>
    public async Task<bool> RenewCardAsync(int memberId)
    {
        ValidateId(memberId);

        var member = await _memberRepository.GetAsync(memberId);
        if (member == null)
            return false;

        if (member.MemberStatus == DatabaseConstansts.MEMBERS_MEMBERSTATUS_SUSPENDED
            || member.MemberStatus == DatabaseConstansts.MEMBERS_MEMBERSTATUS_CLOSED)
        {
            throw new ValidationException("Không thể gia hạn thẻ đang bị tạm khóa hoặc đã đóng.");
        }

        if (!member.ExpiredAt.HasValue)
            throw new ValidationException("Thẻ thành viên này không giới hạn thời hạn nên không cần gia hạn.");

        DateTime today = DateTime.Today;
        DateTime baseDate = member.ExpiredAt.Value.Date >= today
            ? member.ExpiredAt.Value.Date
            : today;

        DateTime newExpiredAt = baseDate.AddYears(DefaultValidityYears);

        string newStatus = member.MemberStatus == DatabaseConstansts.MEMBERS_MEMBERSTATUS_EXPIRED
            ? DatabaseConstansts.MEMBERS_MEMBERSTATUS_ACTIVE
            : member.MemberStatus;

        return await _memberRepository.RenewCardAsync(memberId, newExpiredAt, newStatus);
    }

    /// <summary>
    /// Xóa một độc giả theo mã. Chỉ được xóa khi độc giả chưa có phiếu mượn nào trong hệ thống.
    /// </summary>
    public async Task<bool> DeleteAsync(int id)
    {
        ValidateId(id);

        if (await _memberRepository.InUsedAsync(id))
            throw new ValidationException("Không thể xóa độc giả này vì đã có lịch sử mượn sách.");

        return await _memberRepository.DeleteAsync(id);
    }

    /// <summary>
    /// Kiểm tra độc giả có đang phát sinh phiếu mượn hay không.
    /// </summary>
    public async Task<bool> InUsedAsync(int id)
    {
        ValidateId(id);
        return await _memberRepository.InUsedAsync(id);
    }

    // ---------------------------------------------------------------------
    // Các hàm hỗ trợ nội bộ
    // ---------------------------------------------------------------------

    private static void ValidateId(int id)
    {
        if (id <= 0)
            throw new ValidationException("Mã độc giả không hợp lệ.");
    }

    private static void Normalize(Member data)
    {
        data.FullName = (data.FullName ?? string.Empty).Trim();
        data.DateOfBirth = data.DateOfBirth?.Date;
        data.Gender = string.IsNullOrWhiteSpace(data.Gender) ? null : data.Gender.Trim();
        data.Email = string.IsNullOrWhiteSpace(data.Email) ? null : data.Email.Trim();
        data.Phone = string.IsNullOrWhiteSpace(data.Phone) ? null : data.Phone.Trim();
        data.Address = string.IsNullOrWhiteSpace(data.Address) ? null : data.Address.Trim();
        data.Organization = string.IsNullOrWhiteSpace(data.Organization) ? null : data.Organization.Trim();
        data.Notes = string.IsNullOrWhiteSpace(data.Notes) ? null : data.Notes.Trim();
    }

    private async Task ValidateProfileDataAsync(Member data)
    {
        if (data.MemberTypeId <= 0)
            throw new ValidationException("Vui lòng chọn loại độc giả.");

        var memberType = await _memberTypeRepository.GetAsync(data.MemberTypeId);
        if (memberType == null)
            throw new ValidationException("Loại độc giả được chọn không tồn tại.");

        if (data.MemberId == 0 && !memberType.IsActive)
            throw new ValidationException("Loại độc giả được chọn đã ngừng sử dụng.");

        if (data.FullName.Length == 0)
            throw new ValidationException("Họ và tên độc giả không được để trống.");

        if (data.FullName.Length > FullNameMaxLength)
            throw new ValidationException($"Họ và tên độc giả không được vượt quá {FullNameMaxLength} ký tự.");

        if (data.DateOfBirth.HasValue && data.DateOfBirth.Value > DateTime.Today)
            throw new ValidationException("Ngày sinh không được lớn hơn ngày hiện tại.");

        if (data.Gender != null
            && data.Gender != DatabaseConstansts.MEMBERS_GENDER_MALE
            && data.Gender != DatabaseConstansts.MEMBERS_GENDER_FEMALE
            && data.Gender != DatabaseConstansts.MEMBERS_GENDER_OTHER)
        {
            throw new ValidationException("Giới tính không hợp lệ.");
        }

        if (data.Email != null)
        {
            if (data.Email.Length > EmailMaxLength)
                throw new ValidationException($"Email không được vượt quá {EmailMaxLength} ký tự.");

            if (!MailAddress.TryCreate(data.Email, out _))
                throw new ValidationException("Địa chỉ email không đúng định dạng.");
        }

        if (data.Phone != null && data.Phone.Length > PhoneMaxLength)
            throw new ValidationException($"Số điện thoại không được vượt quá {PhoneMaxLength} ký tự.");

        if (data.Address != null && data.Address.Length > AddressMaxLength)
            throw new ValidationException($"Địa chỉ không được vượt quá {AddressMaxLength} ký tự.");

        if (data.Organization != null && data.Organization.Length > OrganizationMaxLength)
            throw new ValidationException($"Đơn vị/tổ chức không được vượt quá {OrganizationMaxLength} ký tự.");

        if (data.Notes != null && data.Notes.Length > NotesMaxLength)
            throw new ValidationException($"Ghi chú không được vượt quá {NotesMaxLength} ký tự.");
    }

    /// <summary>
    /// Sinh mã thẻ tự động theo định dạng <c>MB-{Năm}-{Số thứ tự 3 chữ số}</c> (ví dụ: <c>MB-2026-001</c>).
    /// </summary>
    private async Task<string> GenerateNextMemberCodeAsync(int year)
    {
        string prefix = $"MB-{year}-";
        string? maxCode = await _memberRepository.GetMaxMemberCodeByPrefixAsync(prefix);

        int nextNumber = 1;
        if (!string.IsNullOrEmpty(maxCode) && maxCode.Length > prefix.Length)
        {
            string numericPart = maxCode[prefix.Length..];
            if (int.TryParse(numericPart, out int currentNumber))
            {
                nextNumber = currentNumber + 1;
            }
        }

        string candidateCode = $"{prefix}{nextNumber:D3}";
        while (await _memberRepository.ExistsMemberCodeAsync(candidateCode))
        {
            nextNumber++;
            candidateCode = $"{prefix}{nextNumber:D3}";
        }

        return candidateCode;
    }
}
