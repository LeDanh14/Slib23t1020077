namespace SLib23t1020077.Models.DTOS;

/// <summary>
/// Thông tin kiểm tra điều kiện và hạn mức mượn của một độc giả khi lập phiếu mượn.
/// </summary>
public class MemberLoanInfoDTO
{
    public int MemberId { get; set; }
    public string MemberCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string MemberStatus { get; set; } = string.Empty;
    public DateTime? ExpiredAt { get; set; }

    public int MemberTypeId { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public int MaxActiveLoans { get; set; }
    public int LoanPeriodDays { get; set; }
    public bool MemberTypeIsActive { get; set; }

    public int ActiveBorrowedCount { get; set; }
    public int OverdueCount { get; set; }
    public List<int> ActiveBookIds { get; set; } = new();

    public int RemainingQuota => Math.Max(0, MaxActiveLoans - ActiveBorrowedCount);
}