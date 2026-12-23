using System.ComponentModel.DataAnnotations;
using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.Constants;
using SLib23t1020077.Models.DTOS;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.BusinessLayer;

/// <summary>
/// Cung cấp các chức năng nghiệp vụ cho quản lý phiếu mượn sách.
/// </summary>
public class LoanService
{
    private const int MaxCopiesPerBook = 5;
    private const int MaxTotalBorrowedBooks = 10;

    private readonly ILoanRepository _loanRepository;

    public LoanService(ILoanRepository loanRepository)
    {
        ArgumentNullException.ThrowIfNull(loanRepository);
        _loanRepository = loanRepository;
    }

    public async Task<(IEnumerable<LoanDTO> Items, int RowCount)> ListLoansAsync(
        int page = 1,
        int pageSize = 10,
        string searchValue = "",
        string loanStatus = "",
        bool? onlyOverdue = null,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        if (page <= 0) page = 1;
        if (pageSize <= 0) pageSize = 10;

        int rowCount = await _loanRepository.CountAsync(searchValue, loanStatus, onlyOverdue, fromDate, toDate);
        var items = await _loanRepository.ListAsync(page, pageSize, searchValue, loanStatus, onlyOverdue, fromDate, toDate);
        return (items, rowCount);
    }

    public async Task<LoanDTO?> GetLoanAsync(int loanId)
    {
        if (loanId <= 0)
            throw new ValidationException("Mã phiếu mượn không hợp lệ.");

        return await _loanRepository.GetAsync(loanId);
    }

    public Task<MemberLoanInfoDTO?> GetMemberLoanInfoAsync(int memberId)
        => _loanRepository.GetMemberLoanInfoAsync(memberId);

    public Task<IEnumerable<MemberDTO>> SearchActiveMembersAsync(string keyword, int maxRows = 20)
        => _loanRepository.SearchActiveMembersAsync(keyword, maxRows);

    public Task<IEnumerable<AvailableBookCopyDTO>> SearchAvailableCopiesAsync(string keyword, int maxRows = 20)
        => _loanRepository.SearchAvailableCopiesAsync(keyword, maxRows);

    public Task<IEnumerable<AvailableBookCopyDTO>> GetCopiesByIdsAsync(IEnumerable<int> bookCopyIds)
        => _loanRepository.GetCopiesByIdsAsync(bookCopyIds);

    public async Task<(IEnumerable<BookDTO> Items, int RowCount)> ListAvailableBooksAsync(
        int page = 1,
        int pageSize = 5,
        string keyword = "")
    {
        if (page <= 0) page = 1;
        if (pageSize <= 0) pageSize = 5;

        int rowCount = await _loanRepository.CountAvailableBooksAsync(keyword);
        var items = await _loanRepository.ListAvailableBooksAsync(page, pageSize, keyword);
        return (items, rowCount);
    }

    public async Task<(IEnumerable<AvailableBookCopyDTO> Items, int RowCount)> ListAvailableCopiesByBookAsync(
        int bookId,
        int page = 1,
        int pageSize = 5,
        string keyword = "")
    {
        if (bookId <= 0) return (Enumerable.Empty<AvailableBookCopyDTO>(), 0);
        if (page <= 0) page = 1;
        if (pageSize <= 0) pageSize = 5;

        int rowCount = await _loanRepository.CountAvailableCopiesByBookAsync(bookId, keyword);
        var items = await _loanRepository.ListAvailableCopiesByBookAsync(bookId, page, pageSize, keyword);
        return (items, rowCount);
    }

    public async Task<int> CreateLoanAsync(int memberId, int? employeeId, List<int> bookCopyIds, string? notes)
    {
        if (memberId <= 0)
            throw new ValidationException("Vui lòng chọn độc giả mượn sách.");

        var distinctCopyIds = (bookCopyIds ?? new List<int>())
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        if (distinctCopyIds.Count == 0)
            throw new ValidationException("Vui lòng chọn ít nhất một bản sao sách để mượn.");

        // 1. Kiểm tra điều kiện độc giả
        var memberInfo = await _loanRepository.GetMemberLoanInfoAsync(memberId);
        if (memberInfo == null)
            throw new ValidationException("Không tìm thấy thông tin độc giả.");

        if (memberInfo.MemberStatus != DatabaseConstansts.MEMBERS_MEMBERSTATUS_ACTIVE)
        {
            string statusVi = memberInfo.MemberStatus switch
            {
                DatabaseConstansts.MEMBERS_MEMBERSTATUS_SUSPENDED => "Bị tạm ngưng",
                DatabaseConstansts.MEMBERS_MEMBERSTATUS_EXPIRED => "Đã hết hạn",
                DatabaseConstansts.MEMBERS_MEMBERSTATUS_CLOSED => "Đã đóng thẻ",
                _ => memberInfo.MemberStatus
            };
            throw new ValidationException($"Thẻ độc giả hiện đang ở trạng thái '{statusVi}', không thể mượn sách.");
        }

        if (memberInfo.ExpiredAt.HasValue && memberInfo.ExpiredAt.Value.Date < DateTime.Today)
            throw new ValidationException($"Thẻ độc giả đã hết hạn từ ngày {memberInfo.ExpiredAt.Value:dd/MM/yyyy}.");

        if (!memberInfo.MemberTypeIsActive)
            throw new ValidationException($"Loại độc giả '{memberInfo.TypeName}' đang tạm ngưng áp dụng.");

        if (memberInfo.OverdueCount > 0)
            throw new ValidationException($"Độc giả hiện có {memberInfo.OverdueCount} cuốn sách quá hạn chưa trả. Vui lòng trả sách trước khi mượn thêm.");

        int effectiveMaxLoans = MaxTotalBorrowedBooks;
        int remainingQuota = Math.Max(0, effectiveMaxLoans - memberInfo.ActiveBorrowedCount);
        if (memberInfo.ActiveBorrowedCount + distinctCopyIds.Count > effectiveMaxLoans)
            throw new ValidationException(
                $"Vượt quá hạn mức mượn ({effectiveMaxLoans} cuốn). Độc giả đang mượn {memberInfo.ActiveBorrowedCount} cuốn, chỉ có thể mượn thêm tối đa {remainingQuota} cuốn. Vui lòng điều chỉnh lại số lượng sách.");

        // 2. Kiểm tra điều kiện từng bản sao sách (tối đa 5 bản sao / đầu sách, không giới hạn số đầu sách)
        var copies = (await _loanRepository.GetCopiesByIdsAsync(distinctCopyIds)).ToList();
        if (copies.Count != distinctCopyIds.Count)
            throw new ValidationException("Một hoặc nhiều bản sao sách không tồn tại trong hệ thống.");

        var activeCountByBook = memberInfo.ActiveBookIds
            .GroupBy(id => id)
            .ToDictionary(g => g.Key, g => g.Count());

        var newCountByBook = new Dictionary<int, int>();

        foreach (var copy in copies)
        {
            if (!copy.BookIsActive)
                throw new ValidationException($"Đầu sách '{copy.Title}' hiện đã ngừng lưu hành.");

            if (copy.CopyStatus != DatabaseConstansts.BOOKCOPIES_COPYSTATUS_AVAILABLE)
                throw new ValidationException($"Bản sao '{copy.Barcode}' ({copy.Title}) không còn sẵn sàng cho mượn.");

            newCountByBook[copy.BookId] = newCountByBook.GetValueOrDefault(copy.BookId) + 1;
            int totalForThisBook = activeCountByBook.GetValueOrDefault(copy.BookId) + newCountByBook[copy.BookId];

            if (totalForThisBook > MaxCopiesPerBook)
                throw new ValidationException($"Đầu sách '{copy.Title}' chỉ được mượn tối đa {MaxCopiesPerBook} bản sao cùng lúc. Vui lòng điều chỉnh lại số lượng.");
        }

        // 3. Sinh mã phiếu mượn và khởi tạo dữ liệu
        DateTime now = DateTime.Now;
        DateTime dueAt = now.AddDays(memberInfo.LoanPeriodDays);
        string loanCode = await GenerateLoanCodeAsync(now);

        var loan = new Loan
        {
            LoanCode = loanCode,
            MemberId = memberId,
            EmployeeId = employeeId,
            BorrowedAt = now,
            LoanStatus = DatabaseConstansts.LOANS_LOANSTATUS_ACTIVE,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
        };

        var loanItems = copies.Select(c => new LoanItem
        {
            BookCopyId = c.BookCopyId,
            DueAt = dueAt,
            ItemStatus = DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED
        }).ToList();

        return await _loanRepository.CreateLoanAsync(loan, loanItems);
    }

    public async Task<bool> CancelLoanAsync(int loanId, string? cancelNotes)
    {
        if (loanId <= 0)
            throw new ValidationException("Mã phiếu mượn không hợp lệ.");

        var loan = await _loanRepository.GetAsync(loanId);
        if (loan == null)
            throw new ValidationException("Không tìm thấy phiếu mượn.");

        if (loan.LoanStatus != DatabaseConstansts.LOANS_LOANSTATUS_ACTIVE)
            throw new ValidationException("Chỉ có thể hủy phiếu mượn đang mượn.");

        if (loan.ReturnedItems > 0 || loan.LostItems > 0)
            throw new ValidationException("Không thể hủy phiếu mượn đã có sách được trả hoặc báo mất.");

        return await _loanRepository.CancelLoanAsync(loanId, cancelNotes);
    }

    public async Task<DateTime> RenewLoanItemAsync(int loanId, int loanItemId, string? reason)
    {
        if (loanId <= 0 || loanItemId <= 0)
            throw new ValidationException("Thông tin phiếu mượn hoặc cuốn sách không hợp lệ.");

        var loan = await _loanRepository.GetAsync(loanId);
        if (loan == null)
            throw new ValidationException("Không tìm thấy phiếu mượn.");

        if (loan.LoanStatus != DatabaseConstansts.LOANS_LOANSTATUS_ACTIVE)
            throw new ValidationException("Chỉ có thể gia hạn sách thuộc phiếu đang mượn.");

        var item = loan.Items.FirstOrDefault(i => i.LoanItemId == loanItemId);
        if (item == null)
            throw new ValidationException("Không tìm thấy cuốn sách trong phiếu mượn.");

        if (item.ItemStatus != DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED)
            throw new ValidationException("Chỉ có thể gia hạn cuốn sách đang được mượn.");

        if (item.DueAt.Date < DateTime.Today)
            throw new ValidationException("Không thể gia hạn cuốn sách đã quá hạn trả.");

        var memberInfo = await _loanRepository.GetMemberLoanInfoAsync(loan.MemberId);
        if (memberInfo == null)
            throw new ValidationException("Không tìm thấy thông tin độc giả.");

        if (memberInfo.MemberStatus != DatabaseConstansts.MEMBERS_MEMBERSTATUS_ACTIVE)
            throw new ValidationException("Thẻ độc giả hiện không ở trạng thái hoạt động, không thể gia hạn.");

        if (memberInfo.ExpiredAt.HasValue && memberInfo.ExpiredAt.Value.Date < DateTime.Today)
            throw new ValidationException($"Thẻ độc giả đã hết hạn từ ngày {memberInfo.ExpiredAt.Value:dd/MM/yyyy}, không thể gia hạn.");

        if (loan.MaxRenewals <= 0)
            throw new ValidationException($"Loại độc giả '{loan.MemberTypeName}' không được phép gia hạn sách.");

        int totalDays = (item.DueAt.Date - loan.BorrowedAt.Date).Days;
        int usedRenewals = loan.LoanPeriodDays > 0 && totalDays > loan.LoanPeriodDays
            ? (int)Math.Ceiling((double)(totalDays - loan.LoanPeriodDays) / loan.LoanPeriodDays)
            : 0;

        if (usedRenewals >= loan.MaxRenewals)
            throw new ValidationException($"Cuốn sách này đã đạt số lần gia hạn tối đa ({loan.MaxRenewals} lần).");

        DateTime newDueAt = item.DueAt.AddDays(loan.LoanPeriodDays);
        int nextRenewalNo = usedRenewals + 1;
        string noteText = string.IsNullOrWhiteSpace(reason)
            ? $"Gia hạn lần {nextRenewalNo} đến {newDueAt:dd/MM/yyyy}"
            : $"Gia hạn lần {nextRenewalNo} đến {newDueAt:dd/MM/yyyy} ({reason.Trim()})";

        bool ok = await _loanRepository.RenewLoanItemAsync(loanItemId, newDueAt, noteText);
        if (!ok)
            throw new ValidationException("Không thể gia hạn cuốn sách này.");

        return newDueAt;
    }

    private async Task<string> GenerateLoanCodeAsync(DateTime date)
    {
        string prefix = $"PM-{date:yyyyMMdd}-";
        string? maxCode = await _loanRepository.GetMaxLoanCodeByPrefixAsync(prefix);

        int nextNumber = 1;
        if (!string.IsNullOrWhiteSpace(maxCode) && maxCode.Length > prefix.Length)
        {
            string suffix = maxCode.Substring(prefix.Length);
            if (int.TryParse(suffix, out int currentMax))
                nextNumber = currentMax + 1;
        }

        return $"{prefix}{nextNumber:D4}";
    }
}