using System.ComponentModel.DataAnnotations;
using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.Constants;
using SLib23t1020077.Models.DTOS;

namespace SLib23t1020077.BusinessLayer;

/// <summary>
/// Cung cấp các chức năng nghiệp vụ cho quản lý trả sách và báo mất sách.
/// </summary>
public class ReturnService
{
    public const string KeepOriginalCondition = "KEEP";

    // Bậc tình trạng từ tốt nhất (0) đến tệ nhất (3): chỉ được giữ nguyên hoặc tệ hơn (rank >=)
    private static readonly Dictionary<string, int> ConditionRank = new(StringComparer.Ordinal)
    {
        [DatabaseConstansts.LOANITEMS_RETURNCONDITION_NEW] = 0,
        [DatabaseConstansts.LOANITEMS_RETURNCONDITION_GOOD] = 1,
        [DatabaseConstansts.LOANITEMS_RETURNCONDITION_FAIR] = 2,
        [DatabaseConstansts.LOANITEMS_RETURNCONDITION_DAMAGED] = 3
    };

    private readonly ILoanRepository _loanRepository;

    public ReturnService(ILoanRepository loanRepository)
    {
        ArgumentNullException.ThrowIfNull(loanRepository);
        _loanRepository = loanRepository;
    }

    public async Task<(IEnumerable<LoanItemDTO> Items, int RowCount)> ListLoanItemsAsync(
        int page = 1,
        int pageSize = 10,
        string searchValue = "",
        string itemStatus = "",
        bool? onlyOverdue = null,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        if (page <= 0) page = 1;
        if (pageSize <= 0) pageSize = 10;

        int rowCount = await _loanRepository.CountLoanItemsAsync(searchValue, itemStatus, onlyOverdue, fromDate, toDate);
        var items = await _loanRepository.ListLoanItemsAsync(page, pageSize, searchValue, itemStatus, onlyOverdue, fromDate, toDate);
        return (items, rowCount);
    }

    public async Task<int> ReturnSingleItemAsync(int loanItemId, string returnCondition, string? notes)
    {
        if (loanItemId <= 0)
            throw new ValidationException("Mã chi tiết phiếu mượn không hợp lệ.");

        var item = await _loanRepository.GetLoanItemAsync(loanItemId);
        if (item == null)
            throw new ValidationException("Không tìm thấy thông tin sách đang mượn.");

        if (item.LoanStatus != DatabaseConstansts.LOANS_LOANSTATUS_ACTIVE
            || item.ItemStatus != DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED)
            throw new ValidationException("Cuốn sách này đã được xử lý trả/mất hoặc phiếu mượn không còn hoạt động.");

        string originalCondition = NormalizeCondition(item.CopyCondition);
        string targetCondition = string.IsNullOrWhiteSpace(returnCondition)
            ? originalCondition
            : NormalizeCondition(returnCondition);

        // Chỉ cho phép giữ nguyên hoặc tệ hơn tình trạng lúc mượn
        if (ConditionRank[targetCondition] < ConditionRank[originalCondition])
        {
            throw new ValidationException(
                $"Tình trạng khi trả ({FormatConditionVi(targetCondition)}) không thể tốt hơn tình trạng lúc mượn ({FormatConditionVi(originalCondition)}).");
        }

        return await _loanRepository.ReturnItemsAsync(
            new[] { (loanItemId, targetCondition, notes) },
            DateTime.Now);
    }

    public async Task<int> ReturnBatchItemsAsync(List<int> loanItemIds, string returnCondition, string? notes)
    {
        var ids = (loanItemIds ?? new List<int>()).Where(id => id > 0).Distinct().ToList();
        if (ids.Count == 0)
            throw new ValidationException("Vui lòng chọn ít nhất một cuốn sách để trả.");

        bool keepOriginal = string.IsNullOrWhiteSpace(returnCondition)
                            || string.Equals(returnCondition.Trim(), KeepOriginalCondition, StringComparison.OrdinalIgnoreCase);

        string? selectedCondition = keepOriginal ? null : NormalizeCondition(returnCondition);

        var entries = new List<(int LoanItemId, string ReturnCondition, string? Notes)>();
        foreach (int id in ids)
        {
            var item = await _loanRepository.GetLoanItemAsync(id);
            if (item == null
                || item.LoanStatus != DatabaseConstansts.LOANS_LOANSTATUS_ACTIVE
                || item.ItemStatus != DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED)
            {
                continue;
            }

            string originalCondition = NormalizeCondition(item.CopyCondition);
            string finalCondition;

            if (keepOriginal || selectedCondition == null)
            {
                finalCondition = originalCondition;
            }
            else
            {
                // Không bao giờ nâng cấp tình trạng: nếu tình trạng gốc tệ hơn mức chọn chung thì giữ tình trạng gốc
                finalCondition = ConditionRank[selectedCondition] >= ConditionRank[originalCondition]
                    ? selectedCondition
                    : originalCondition;
            }

            entries.Add((id, finalCondition, notes));
        }

        if (entries.Count == 0)
            throw new ValidationException("Không có cuốn sách hợp lệ nào được trả.");

        return await _loanRepository.ReturnItemsAsync(entries, DateTime.Now);
    }

    public async Task<bool> MarkItemLostAsync(int loanItemId, string? notes)
    {
        if (loanItemId <= 0)
            throw new ValidationException("Mã chi tiết phiếu mượn không hợp lệ.");

        if (string.IsNullOrWhiteSpace(notes))
            throw new ValidationException("Vui lòng nhập ghi chú xử lý khi báo mất sách.");

        var item = await _loanRepository.GetLoanItemAsync(loanItemId);
        if (item == null)
            throw new ValidationException("Không tìm thấy thông tin sách đang mượn.");

        if (item.LoanStatus != DatabaseConstansts.LOANS_LOANSTATUS_ACTIVE
            || item.ItemStatus != DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED)
            throw new ValidationException("Cuốn sách này không ở trạng thái đang mượn.");

        return await _loanRepository.MarkItemLostAsync(loanItemId, DateTime.Now, notes);
    }

    private static string NormalizeCondition(string? condition)
    {
        string value = string.IsNullOrWhiteSpace(condition)
            ? DatabaseConstansts.LOANITEMS_RETURNCONDITION_GOOD
            : condition.Trim();

        if (!ConditionRank.ContainsKey(value))
            throw new ValidationException("Tình trạng sách khi trả không hợp lệ (Mới, Tốt, Trung bình, Hư hỏng).");

        return value;
    }

    private static string FormatConditionVi(string condition) => condition switch
    {
        DatabaseConstansts.LOANITEMS_RETURNCONDITION_NEW => "Mới",
        DatabaseConstansts.LOANITEMS_RETURNCONDITION_GOOD => "Tốt",
        DatabaseConstansts.LOANITEMS_RETURNCONDITION_FAIR => "Trung bình",
        DatabaseConstansts.LOANITEMS_RETURNCONDITION_DAMAGED => "Hư hỏng",
        _ => condition
    };
}