using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.Models.DTOS;

/// <summary>
/// DTO biểu diễn thông tin đầy đủ của phiếu mượn kèm thông tin độc giả, nhân viên và thống kê số cuốn.
/// </summary>
public class LoanDTO : Loan
{
    public string MemberCode { get; set; } = string.Empty;
    public string MemberFullName { get; set; } = string.Empty;
    public string MemberTypeName { get; set; } = string.Empty;
    public int LoanPeriodDays { get; set; }
    public int MaxRenewals { get; set; }
    public string? EmployeeName { get; set; }

    public int TotalItems { get; set; }
    public int BorrowedItems { get; set; }
    public int ReturnedItems { get; set; }
    public int LostItems { get; set; }
    public int OverdueItems { get; set; }

    public List<LoanItemDTO> Items { get; set; } = new();
}