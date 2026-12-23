using SLib23t1020077.Models.DTOS;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.DataLayer.Interfaces;

/// <summary>
/// Định nghĩa các phép xử lý dữ liệu cho nghiệp vụ mượn sách (Loans) và trả sách (LoanItems).
/// </summary>
public interface ILoanRepository
{
    // =====================================================================
    // QUẢN LÝ PHIẾU MƯỢN (Loans)
    // =====================================================================

    Task<IEnumerable<LoanDTO>> ListAsync(
        int page = 1,
        int pageSize = 10,
        string searchValue = "",
        string loanStatus = "",
        bool? onlyOverdue = null,
        DateTime? fromDate = null,
        DateTime? toDate = null);

    Task<int> CountAsync(
        string searchValue = "",
        string loanStatus = "",
        bool? onlyOverdue = null,
        DateTime? fromDate = null,
        DateTime? toDate = null);

    Task<LoanDTO?> GetAsync(int loanId);

    Task<string?> GetMaxLoanCodeByPrefixAsync(string prefix);

    Task<MemberLoanInfoDTO?> GetMemberLoanInfoAsync(int memberId);

    Task<IEnumerable<MemberDTO>> SearchActiveMembersAsync(string keyword, int maxRows = 20);

    Task<IEnumerable<AvailableBookCopyDTO>> SearchAvailableCopiesAsync(string keyword, int maxRows = 20);

    Task<IEnumerable<BookDTO>> ListAvailableBooksAsync(int page = 1, int pageSize = 5, string keyword = "");

    Task<int> CountAvailableBooksAsync(string keyword = "");

    Task<IEnumerable<AvailableBookCopyDTO>> ListAvailableCopiesByBookAsync(int bookId, int page = 1, int pageSize = 5, string keyword = "");

    Task<int> CountAvailableCopiesByBookAsync(int bookId, string keyword = "");

    Task<IEnumerable<AvailableBookCopyDTO>> GetCopiesByIdsAsync(IEnumerable<int> bookCopyIds);

    Task<int> CreateLoanAsync(Loan loan, IEnumerable<LoanItem> items);

    Task<bool> CancelLoanAsync(int loanId, string? cancelNotes);

    Task<bool> RenewLoanItemAsync(int loanItemId, DateTime newDueAt, string? appendNote);

    // =====================================================================
    // QUẢN LÝ TRẢ SÁCH (LoanItems)
    // =====================================================================

    Task<IEnumerable<LoanItemDTO>> ListLoanItemsAsync(
        int page = 1,
        int pageSize = 10,
        string searchValue = "",
        string itemStatus = "",
        bool? onlyOverdue = null,
        DateTime? fromDate = null,
        DateTime? toDate = null);

    Task<int> CountLoanItemsAsync(
        string searchValue = "",
        string itemStatus = "",
        bool? onlyOverdue = null,
        DateTime? fromDate = null,
        DateTime? toDate = null);

    Task<LoanItemDTO?> GetLoanItemAsync(int loanItemId);

    Task<int> ReturnItemsAsync(
        IEnumerable<(int LoanItemId, string ReturnCondition, string? Notes)> returns,
        DateTime returnedAt);

    Task<bool> MarkItemLostAsync(int loanItemId, DateTime reportedAt, string? notes);
}