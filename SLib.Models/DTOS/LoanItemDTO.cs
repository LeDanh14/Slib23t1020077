using SLib23t1020077.Models.Constants;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.Models.DTOS;

/// <summary>
/// DTO chi tiết từng cuốn sách trong phiếu mượn (dùng cho cả trang Mượn và Trả sách).
/// </summary>
public class LoanItemDTO : LoanItem
{
    public string LoanCode { get; set; } = string.Empty;
    public DateTime BorrowedAt { get; set; }
    public string LoanStatus { get; set; } = string.Empty;

    public int MemberId { get; set; }
    public string MemberCode { get; set; } = string.Empty;
    public string MemberFullName { get; set; } = string.Empty;

    public int BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public string? ISBN { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string CopyCondition { get; set; } = string.Empty;
    public string CopyStatus { get; set; } = string.Empty;

    /// <summary>Đang mượn và đã quá hạn trả.</summary>
    public bool IsOverdue =>
        LoanStatus == DatabaseConstansts.LOANS_LOANSTATUS_ACTIVE
        && ItemStatus == DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED
        && DueAt.Date < DateTime.Today;

    /// <summary>Số ngày quá hạn (tính đến hôm nay nếu đang mượn, hoặc tính đến ngày trả nếu đã trả trễ).</summary>
    public int OverdueDays
    {
        get
        {
            if (ItemStatus == DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED)
            {
                return DueAt.Date < DateTime.Today ? (DateTime.Today - DueAt.Date).Days : 0;
            }
            if (ReturnedAt.HasValue && ReturnedAt.Value.Date > DueAt.Date)
            {
                return (ReturnedAt.Value.Date - DueAt.Date).Days;
            }
            return 0;
        }
    }
}