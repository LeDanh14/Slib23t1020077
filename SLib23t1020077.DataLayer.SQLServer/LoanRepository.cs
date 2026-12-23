using Dapper;
using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.Constants;
using SLib23t1020077.Models.DTOS;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.DataLayer.SQLServer;

/// <summary>
/// Cài đặt các phép xử lý dữ liệu mượn/trả sách bằng Dapper và SQL Server.
/// </summary>
public class LoanRepository : ILoanRepository
{
    private readonly DbHelper _db;

    public LoanRepository(DbHelper db)
    {
        _db = db;
    }

    // =====================================================================
    // QUẢN LÝ PHIẾU MƯỢN (Loans)
    // =====================================================================

    public async Task<IEnumerable<LoanDTO>> ListAsync(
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

        string keyword = string.IsNullOrWhiteSpace(searchValue) ? string.Empty : $"%{searchValue.Trim()}%";
        string status = loanStatus?.Trim() ?? string.Empty;
        int offset = (page - 1) * pageSize;
        DateTime? toDateEnd = toDate?.Date.AddDays(1);

        const string sql = @"
            SELECT l.*,
                   m.MemberCode,
                   m.FullName AS MemberFullName,
                   mt.TypeName AS MemberTypeName,
                   LTRIM(RTRIM(ISNULL(e.LastName, N'') + N' ' + ISNULL(e.FirstName, N''))) AS EmployeeName,
                   (SELECT COUNT(*) FROM dbo.LoanItems AS li WHERE li.LoanId = l.LoanId) AS TotalItems,
                   (SELECT COUNT(*) FROM dbo.LoanItems AS li WHERE li.LoanId = l.LoanId AND li.ItemStatus = 'Borrowed') AS BorrowedItems,
                   (SELECT COUNT(*) FROM dbo.LoanItems AS li WHERE li.LoanId = l.LoanId AND li.ItemStatus = 'Returned') AS ReturnedItems,
                   (SELECT COUNT(*) FROM dbo.LoanItems AS li WHERE li.LoanId = l.LoanId AND li.ItemStatus = 'Lost') AS LostItems,
                   (SELECT COUNT(*) FROM dbo.LoanItems AS li
                    WHERE li.LoanId = l.LoanId
                      AND l.LoanStatus = 'Active'
                      AND li.ItemStatus = 'Borrowed'
                      AND CAST(li.DueAt AS DATE) < CAST(GETDATE() AS DATE)) AS OverdueItems
            FROM dbo.Loans AS l
            INNER JOIN dbo.Members AS m ON l.MemberId = m.MemberId
            INNER JOIN dbo.MemberTypes AS mt ON m.MemberTypeId = mt.MemberTypeId
            LEFT JOIN dbo.Employees AS e ON l.EmployeeId = e.EmployeeId
            WHERE (@keyword = N''
                   OR l.LoanCode LIKE @keyword
                   OR m.MemberCode LIKE @keyword
                   OR m.FullName LIKE @keyword
                   OR EXISTS (
                       SELECT 1
                       FROM dbo.LoanItems AS li
                       INNER JOIN dbo.BookCopies AS bc ON li.BookCopyId = bc.BookCopyId
                       WHERE li.LoanId = l.LoanId AND bc.Barcode LIKE @keyword
                   ))
              AND (@status = N'' OR l.LoanStatus = @status)
              AND (@onlyOverdue IS NULL OR @onlyOverdue = 0 OR (
                    l.LoanStatus = 'Active' AND EXISTS (
                        SELECT 1 FROM dbo.LoanItems AS li
                        WHERE li.LoanId = l.LoanId
                          AND li.ItemStatus = 'Borrowed'
                          AND CAST(li.DueAt AS DATE) < CAST(GETDATE() AS DATE)
                    )
              ))
              AND (@fromDate IS NULL OR l.BorrowedAt >= @fromDate)
              AND (@toDateEnd IS NULL OR l.BorrowedAt < @toDateEnd)
            ORDER BY l.LoanId DESC
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;";

        using var connection = _db.GetConnection();
        return await connection.QueryAsync<LoanDTO>(sql, new
        {
            keyword,
            status,
            onlyOverdue,
            fromDate = fromDate?.Date,
            toDateEnd,
            offset,
            pageSize
        });
    }

    public async Task<int> CountAsync(
        string searchValue = "",
        string loanStatus = "",
        bool? onlyOverdue = null,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        string keyword = string.IsNullOrWhiteSpace(searchValue) ? string.Empty : $"%{searchValue.Trim()}%";
        string status = loanStatus?.Trim() ?? string.Empty;
        DateTime? toDateEnd = toDate?.Date.AddDays(1);

        const string sql = @"
            SELECT COUNT(*)
            FROM dbo.Loans AS l
            INNER JOIN dbo.Members AS m ON l.MemberId = m.MemberId
            WHERE (@keyword = N''
                   OR l.LoanCode LIKE @keyword
                   OR m.MemberCode LIKE @keyword
                   OR m.FullName LIKE @keyword
                   OR EXISTS (
                       SELECT 1
                       FROM dbo.LoanItems AS li
                       INNER JOIN dbo.BookCopies AS bc ON li.BookCopyId = bc.BookCopyId
                       WHERE li.LoanId = l.LoanId AND bc.Barcode LIKE @keyword
                   ))
              AND (@status = N'' OR l.LoanStatus = @status)
              AND (@onlyOverdue IS NULL OR @onlyOverdue = 0 OR (
                    l.LoanStatus = 'Active' AND EXISTS (
                        SELECT 1 FROM dbo.LoanItems AS li
                        WHERE li.LoanId = l.LoanId
                          AND li.ItemStatus = 'Borrowed'
                          AND CAST(li.DueAt AS DATE) < CAST(GETDATE() AS DATE)
                    )
              ))
              AND (@fromDate IS NULL OR l.BorrowedAt >= @fromDate)
              AND (@toDateEnd IS NULL OR l.BorrowedAt < @toDateEnd);";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<int>(sql, new
        {
            keyword,
            status,
            onlyOverdue,
            fromDate = fromDate?.Date,
            toDateEnd
        });
    }

    public async Task<LoanDTO?> GetAsync(int loanId)
    {
        const string sqlLoan = @"
            SELECT l.*,
                   m.MemberCode,
                   m.FullName AS MemberFullName,
                   mt.TypeName AS MemberTypeName,
                   mt.LoanPeriodDays,
                   mt.MaxRenewals,
                   LTRIM(RTRIM(ISNULL(e.LastName, N'') + N' ' + ISNULL(e.FirstName, N''))) AS EmployeeName,
                   (SELECT COUNT(*) FROM dbo.LoanItems AS li WHERE li.LoanId = l.LoanId) AS TotalItems,
                   (SELECT COUNT(*) FROM dbo.LoanItems AS li WHERE li.LoanId = l.LoanId AND li.ItemStatus = 'Borrowed') AS BorrowedItems,
                   (SELECT COUNT(*) FROM dbo.LoanItems AS li WHERE li.LoanId = l.LoanId AND li.ItemStatus = 'Returned') AS ReturnedItems,
                   (SELECT COUNT(*) FROM dbo.LoanItems AS li WHERE li.LoanId = l.LoanId AND li.ItemStatus = 'Lost') AS LostItems,
                   (SELECT COUNT(*) FROM dbo.LoanItems AS li
                    WHERE li.LoanId = l.LoanId
                      AND l.LoanStatus = 'Active'
                      AND li.ItemStatus = 'Borrowed'
                      AND CAST(li.DueAt AS DATE) < CAST(GETDATE() AS DATE)) AS OverdueItems
            FROM dbo.Loans AS l
            INNER JOIN dbo.Members AS m ON l.MemberId = m.MemberId
            INNER JOIN dbo.MemberTypes AS mt ON m.MemberTypeId = mt.MemberTypeId
            LEFT JOIN dbo.Employees AS e ON l.EmployeeId = e.EmployeeId
            WHERE l.LoanId = @loanId;";

        const string sqlItems = @"
            SELECT li.*,
                   l.LoanCode,
                   l.BorrowedAt,
                   l.LoanStatus,
                   m.MemberId,
                   m.MemberCode,
                   m.FullName AS MemberFullName,
                   b.BookId,
                   b.Title AS BookTitle,
                   b.ISBN,
                   bc.Barcode,
                   bc.CopyCondition,
                   bc.CopyStatus
            FROM dbo.LoanItems AS li
            INNER JOIN dbo.Loans AS l ON li.LoanId = l.LoanId
            INNER JOIN dbo.Members AS m ON l.MemberId = m.MemberId
            INNER JOIN dbo.BookCopies AS bc ON li.BookCopyId = bc.BookCopyId
            INNER JOIN dbo.Books AS b ON bc.BookId = b.BookId
            WHERE li.LoanId = @loanId
            ORDER BY li.LoanItemId ASC;";

        using var connection = _db.GetConnection();
        var loan = await connection.QueryFirstOrDefaultAsync<LoanDTO>(sqlLoan, new { loanId });
        if (loan == null) return null;

        loan.Items = (await connection.QueryAsync<LoanItemDTO>(sqlItems, new { loanId })).ToList();
        return loan;
    }

    public async Task<string?> GetMaxLoanCodeByPrefixAsync(string prefix)
    {
        const string sql = @"
            SELECT MAX(LoanCode)
            FROM dbo.Loans
            WHERE LoanCode LIKE @pattern;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<string?>(sql, new { pattern = $"{prefix}%" });
    }

    public async Task<MemberLoanInfoDTO?> GetMemberLoanInfoAsync(int memberId)
    {
        const string sqlInfo = @"
            SELECT m.MemberId,
                   m.MemberCode,
                   m.FullName,
                   m.MemberStatus,
                   m.ExpiredAt,
                   mt.MemberTypeId,
                   mt.TypeName,
                   mt.MaxActiveLoans,
                   mt.LoanPeriodDays,
                   mt.IsActive AS MemberTypeIsActive,
                   (SELECT COUNT(*)
                    FROM dbo.LoanItems AS li
                    INNER JOIN dbo.Loans AS l ON li.LoanId = l.LoanId
                    WHERE l.MemberId = m.MemberId
                      AND l.LoanStatus = 'Active'
                      AND li.ItemStatus = 'Borrowed') AS ActiveBorrowedCount,
                   (SELECT COUNT(*)
                    FROM dbo.LoanItems AS li
                    INNER JOIN dbo.Loans AS l ON li.LoanId = l.LoanId
                    WHERE l.MemberId = m.MemberId
                      AND l.LoanStatus = 'Active'
                      AND li.ItemStatus = 'Borrowed'
                      AND CAST(li.DueAt AS DATE) < CAST(GETDATE() AS DATE)) AS OverdueCount
            FROM dbo.Members AS m
            INNER JOIN dbo.MemberTypes AS mt ON m.MemberTypeId = mt.MemberTypeId
            WHERE m.MemberId = @memberId;";

        const string sqlActiveBookIds = @"
            SELECT bc.BookId
            FROM dbo.LoanItems AS li
            INNER JOIN dbo.Loans AS l ON li.LoanId = l.LoanId
            INNER JOIN dbo.BookCopies AS bc ON li.BookCopyId = bc.BookCopyId
            WHERE l.MemberId = @memberId
              AND l.LoanStatus = 'Active'
              AND li.ItemStatus = 'Borrowed';";

        using var connection = _db.GetConnection();
        var info = await connection.QueryFirstOrDefaultAsync<MemberLoanInfoDTO>(sqlInfo, new { memberId });
        if (info == null) return null;

        info.ActiveBookIds = (await connection.QueryAsync<int>(sqlActiveBookIds, new { memberId })).ToList();
        return info;
    }

    public async Task<IEnumerable<MemberDTO>> SearchActiveMembersAsync(string keyword, int maxRows = 20)
    {
        string pattern = string.IsNullOrWhiteSpace(keyword) ? string.Empty : $"%{keyword.Trim()}%";

        const string sql = @"
            SELECT TOP (@maxRows)
                   m.*,
                   mt.TypeName
            FROM dbo.Members AS m
            INNER JOIN dbo.MemberTypes AS mt ON m.MemberTypeId = mt.MemberTypeId
            WHERE (@pattern = N''
                   OR m.MemberCode LIKE @pattern
                   OR m.FullName LIKE @pattern
                   OR m.Phone LIKE @pattern)
            ORDER BY CASE WHEN m.MemberStatus = 'Active' THEN 0 ELSE 1 END, m.FullName ASC;";

        using var connection = _db.GetConnection();
        return await connection.QueryAsync<MemberDTO>(sql, new { pattern, maxRows });
    }

    public async Task<IEnumerable<AvailableBookCopyDTO>> SearchAvailableCopiesAsync(string keyword, int maxRows = 20)
    {
        string pattern = string.IsNullOrWhiteSpace(keyword) ? string.Empty : $"%{keyword.Trim()}%";

        const string sql = @"
            SELECT TOP (@maxRows)
                   bc.BookCopyId,
                   bc.BookId,
                   bc.Barcode,
                   b.Title,
                   b.ISBN,
                   bc.CopyCondition,
                   bc.CopyStatus,
                   b.IsActive AS BookIsActive,
                   loc.LocationCode
            FROM dbo.BookCopies AS bc
            INNER JOIN dbo.Books AS b ON bc.BookId = b.BookId
            LEFT JOIN dbo.Locations AS loc ON bc.LocationId = loc.LocationId
            WHERE bc.CopyStatus = 'Available'
              AND b.IsActive = 1
              AND (@pattern = N''
                   OR bc.Barcode LIKE @pattern
                   OR b.Title LIKE @pattern
                   OR b.ISBN LIKE @pattern)
            ORDER BY bc.Barcode ASC;";

        using var connection = _db.GetConnection();
        return await connection.QueryAsync<AvailableBookCopyDTO>(sql, new { pattern, maxRows });
    }

    public async Task<IEnumerable<BookDTO>> ListAvailableBooksAsync(int page = 1, int pageSize = 5, string keyword = "")
    {
        if (page <= 0) page = 1;
        if (pageSize <= 0) pageSize = 5;

        string pattern = string.IsNullOrWhiteSpace(keyword) ? string.Empty : $"%{keyword.Trim()}%";
        int offset = (page - 1) * pageSize;

        const string sql = @"
            SELECT b.BookId,
                   b.ISBN,
                   b.Title,
                   b.Subtitle,
                   ISNULL(STUFF((
                       SELECT N', ' + a.AuthorName
                       FROM dbo.BookAuthors AS ba
                       INNER JOIN dbo.Authors AS a ON ba.AuthorId = a.AuthorId
                       WHERE ba.BookId = b.BookId
                       ORDER BY ba.AuthorOrder ASC, a.AuthorName ASC
                       FOR XML PATH(''), TYPE
                   ).value('.', 'nvarchar(max)'), 1, 2, N''), N'') AS AuthorNames,
                   (SELECT COUNT(*)
                    FROM dbo.BookCopies AS cp
                    WHERE cp.BookId = b.BookId AND cp.CopyStatus = 'Available') AS AvailableCopies
            FROM dbo.Books AS b
            WHERE b.IsActive = 1
              AND EXISTS (
                  SELECT 1 FROM dbo.BookCopies AS cp
                  WHERE cp.BookId = b.BookId AND cp.CopyStatus = 'Available'
              )
              AND (@pattern = N''
                   OR b.Title LIKE @pattern
                   OR b.ISBN LIKE @pattern
                   OR EXISTS (
                       SELECT 1 FROM dbo.BookCopies AS cp
                       WHERE cp.BookId = b.BookId
                         AND cp.CopyStatus = 'Available'
                         AND cp.Barcode LIKE @pattern
                   ))
            ORDER BY b.Title ASC
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;";

        using var connection = _db.GetConnection();
        return await connection.QueryAsync<BookDTO>(sql, new { pattern, offset, pageSize });
    }

    public async Task<int> CountAvailableBooksAsync(string keyword = "")
    {
        string pattern = string.IsNullOrWhiteSpace(keyword) ? string.Empty : $"%{keyword.Trim()}%";

        const string sql = @"
            SELECT COUNT(*)
            FROM dbo.Books AS b
            WHERE b.IsActive = 1
              AND EXISTS (
                  SELECT 1 FROM dbo.BookCopies AS cp
                  WHERE cp.BookId = b.BookId AND cp.CopyStatus = 'Available'
              )
              AND (@pattern = N''
                   OR b.Title LIKE @pattern
                   OR b.ISBN LIKE @pattern
                   OR EXISTS (
                       SELECT 1 FROM dbo.BookCopies AS cp
                       WHERE cp.BookId = b.BookId
                         AND cp.CopyStatus = 'Available'
                         AND cp.Barcode LIKE @pattern
                   ));";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<int>(sql, new { pattern });
    }

    public async Task<IEnumerable<AvailableBookCopyDTO>> ListAvailableCopiesByBookAsync(
        int bookId,
        int page = 1,
        int pageSize = 5,
        string keyword = "")
    {
        if (page <= 0) page = 1;
        if (pageSize <= 0) pageSize = 5;

        string pattern = string.IsNullOrWhiteSpace(keyword) ? string.Empty : $"%{keyword.Trim()}%";
        int offset = (page - 1) * pageSize;

        const string sql = @"
            SELECT bc.BookCopyId,
                   bc.BookId,
                   bc.Barcode,
                   b.Title,
                   b.ISBN,
                   bc.CopyCondition,
                   bc.CopyStatus,
                   b.IsActive AS BookIsActive,
                   loc.LocationCode
            FROM dbo.BookCopies AS bc
            INNER JOIN dbo.Books AS b ON bc.BookId = b.BookId
            LEFT JOIN dbo.Locations AS loc ON bc.LocationId = loc.LocationId
            WHERE bc.BookId = @bookId
              AND bc.CopyStatus = 'Available'
              AND b.IsActive = 1
              AND (@pattern = N'' OR bc.Barcode LIKE @pattern)
            ORDER BY bc.Barcode ASC
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;";

        using var connection = _db.GetConnection();
        return await connection.QueryAsync<AvailableBookCopyDTO>(sql, new { bookId, pattern, offset, pageSize });
    }

    public async Task<int> CountAvailableCopiesByBookAsync(int bookId, string keyword = "")
    {
        string pattern = string.IsNullOrWhiteSpace(keyword) ? string.Empty : $"%{keyword.Trim()}%";

        const string sql = @"
            SELECT COUNT(*)
            FROM dbo.BookCopies AS bc
            INNER JOIN dbo.Books AS b ON bc.BookId = b.BookId
            WHERE bc.BookId = @bookId
              AND bc.CopyStatus = 'Available'
              AND b.IsActive = 1
              AND (@pattern = N'' OR bc.Barcode LIKE @pattern);";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<int>(sql, new { bookId, pattern });
    }

    public async Task<IEnumerable<AvailableBookCopyDTO>> GetCopiesByIdsAsync(IEnumerable<int> bookCopyIds)
    {
        var ids = bookCopyIds.Distinct().ToList();
        if (ids.Count == 0) return Enumerable.Empty<AvailableBookCopyDTO>();

        const string sql = @"
            SELECT bc.BookCopyId,
                   bc.BookId,
                   bc.Barcode,
                   b.Title,
                   b.ISBN,
                   bc.CopyCondition,
                   bc.CopyStatus,
                   b.IsActive AS BookIsActive,
                   loc.LocationCode
            FROM dbo.BookCopies AS bc
            INNER JOIN dbo.Books AS b ON bc.BookId = b.BookId
            LEFT JOIN dbo.Locations AS loc ON bc.LocationId = loc.LocationId
            WHERE bc.BookCopyId IN @ids;";

        using var connection = _db.GetConnection();
        return await connection.QueryAsync<AvailableBookCopyDTO>(sql, new { ids });
    }

    public async Task<int> CreateLoanAsync(Loan loan, IEnumerable<LoanItem> items)
    {
        const string sqlInsertLoan = @"
            INSERT INTO dbo.Loans (LoanCode, MemberId, EmployeeId, BorrowedAt, LoanStatus, Notes)
            VALUES (@LoanCode, @MemberId, @EmployeeId, @BorrowedAt, @LoanStatus, @Notes);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        const string sqlInsertItem = @"
            INSERT INTO dbo.LoanItems (LoanId, BookCopyId, DueAt, ReturnedAt, ItemStatus, ReturnCondition, Notes)
            VALUES (@LoanId, @BookCopyId, @DueAt, NULL, @ItemStatus, NULL, @Notes);";

        const string sqlUpdateCopy = @"
            UPDATE dbo.BookCopies
            SET CopyStatus = @OnLoanStatus
            WHERE BookCopyId = @BookCopyId AND CopyStatus = @AvailableStatus;";

        using var connection = _db.GetConnection();
        await connection.OpenAsync();
        using var transaction = connection.BeginTransaction();

        try
        {
            int loanId = await connection.ExecuteScalarAsync<int>(sqlInsertLoan, loan, transaction);

            foreach (var item in items)
            {
                int affected = await connection.ExecuteAsync(sqlUpdateCopy, new
                {
                    item.BookCopyId,
                    OnLoanStatus = DatabaseConstansts.BOOKCOPIES_COPYSTATUS_ONLOAN,
                    AvailableStatus = DatabaseConstansts.BOOKCOPIES_COPYSTATUS_AVAILABLE
                }, transaction);

                if (affected == 0)
                    throw new InvalidOperationException($"Bản sao sách (ID: {item.BookCopyId}) không còn ở trạng thái sẵn sàng cho mượn.");

                item.LoanId = loanId;
                await connection.ExecuteAsync(sqlInsertItem, item, transaction);
            }

            transaction.Commit();
            return loanId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> CancelLoanAsync(int loanId, string? cancelNotes)
    {
        const string sqlCancelLoan = @"
            UPDATE dbo.Loans
            SET LoanStatus = @CancelledStatus,
                Notes = CASE
                            WHEN @cancelNotes IS NULL OR @cancelNotes = N'' THEN Notes
                            WHEN Notes IS NULL OR Notes = N'' THEN @cancelNotes
                            ELSE Notes + N' | Hủy phiếu: ' + @cancelNotes
                        END
            WHERE LoanId = @loanId AND LoanStatus = @ActiveStatus;";

        const string sqlRestoreCopies = @"
            UPDATE bc
            SET bc.CopyStatus = @AvailableStatus
            FROM dbo.BookCopies AS bc
            INNER JOIN dbo.LoanItems AS li ON bc.BookCopyId = li.BookCopyId
            WHERE li.LoanId = @loanId AND li.ItemStatus = @BorrowedStatus;";

        const string sqlDeleteItems = @"
            DELETE FROM dbo.LoanItems
            WHERE LoanId = @loanId AND ItemStatus = @BorrowedStatus;";

        using var connection = _db.GetConnection();
        await connection.OpenAsync();
        using var transaction = connection.BeginTransaction();

        try
        {
            int updated = await connection.ExecuteAsync(sqlCancelLoan, new
            {
                loanId,
                cancelNotes = cancelNotes?.Trim(),
                CancelledStatus = DatabaseConstansts.LOANS_LOANSTATUS_CANCELLED,
                ActiveStatus = DatabaseConstansts.LOANS_LOANSTATUS_ACTIVE
            }, transaction);

            if (updated == 0)
            {
                transaction.Rollback();
                return false;
            }

            await connection.ExecuteAsync(sqlRestoreCopies, new
            {
                loanId,
                AvailableStatus = DatabaseConstansts.BOOKCOPIES_COPYSTATUS_AVAILABLE,
                BorrowedStatus = DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED
            }, transaction);

            await connection.ExecuteAsync(sqlDeleteItems, new
            {
                loanId,
                BorrowedStatus = DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED
            }, transaction);

            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> RenewLoanItemAsync(int loanItemId, DateTime newDueAt, string? appendNote)
    {
        const string sql = @"
            UPDATE li
            SET li.DueAt = @newDueAt,
                li.Notes = CASE
                               WHEN @appendNote IS NULL OR @appendNote = N'' THEN li.Notes
                               WHEN li.Notes IS NULL OR li.Notes = N'' THEN @appendNote
                               ELSE li.Notes + N' | ' + @appendNote
                           END
            FROM dbo.LoanItems AS li
            INNER JOIN dbo.Loans AS l ON li.LoanId = l.LoanId
            WHERE li.LoanItemId = @loanItemId
              AND l.LoanStatus = @ActiveStatus
              AND li.ItemStatus = @BorrowedStatus;";

        using var connection = _db.GetConnection();
        int updated = await connection.ExecuteAsync(sql, new
        {
            loanItemId,
            newDueAt,
            appendNote = appendNote?.Trim(),
            ActiveStatus = DatabaseConstansts.LOANS_LOANSTATUS_ACTIVE,
            BorrowedStatus = DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED
        });

        return updated > 0;
    }

    // =====================================================================
    // QUẢN LÝ TRẢ SÁCH (LoanItems)
    // =====================================================================

    public async Task<IEnumerable<LoanItemDTO>> ListLoanItemsAsync(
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

        string keyword = string.IsNullOrWhiteSpace(searchValue) ? string.Empty : $"%{searchValue.Trim()}%";
        string status = itemStatus?.Trim() ?? string.Empty;
        int offset = (page - 1) * pageSize;
        DateTime? toDateEnd = toDate?.Date.AddDays(1);

        const string sql = @"
            SELECT li.*,
                   l.LoanCode,
                   l.BorrowedAt,
                   l.LoanStatus,
                   m.MemberId,
                   m.MemberCode,
                   m.FullName AS MemberFullName,
                   b.BookId,
                   b.Title AS BookTitle,
                   b.ISBN,
                   bc.Barcode,
                   bc.CopyCondition,
                   bc.CopyStatus
            FROM dbo.LoanItems AS li
            INNER JOIN dbo.Loans AS l ON li.LoanId = l.LoanId
            INNER JOIN dbo.Members AS m ON l.MemberId = m.MemberId
            INNER JOIN dbo.BookCopies AS bc ON li.BookCopyId = bc.BookCopyId
            INNER JOIN dbo.Books AS b ON bc.BookId = b.BookId
            WHERE l.LoanStatus <> 'Cancelled'
              AND (@keyword = N''
                   OR bc.Barcode LIKE @keyword
                   OR b.Title LIKE @keyword
                   OR l.LoanCode LIKE @keyword
                   OR m.MemberCode LIKE @keyword
                   OR m.FullName LIKE @keyword)
              AND (@status = N''
                   OR (@status = N'History' AND li.ItemStatus IN ('Returned', 'Lost'))
                   OR li.ItemStatus = @status)
              AND (@onlyOverdue IS NULL OR @onlyOverdue = 0 OR (
                    li.ItemStatus = 'Borrowed'
                    AND l.LoanStatus = 'Active'
                    AND CAST(li.DueAt AS DATE) < CAST(GETDATE() AS DATE)
              ))
              AND (@fromDate IS NULL OR ISNULL(li.ReturnedAt, l.BorrowedAt) >= @fromDate)
              AND (@toDateEnd IS NULL OR ISNULL(li.ReturnedAt, l.BorrowedAt) < @toDateEnd)
            ORDER BY
                CASE WHEN li.ItemStatus = 'Borrowed' THEN 0 ELSE 1 END,
                li.DueAt ASC,
                li.LoanItemId DESC
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;";

        using var connection = _db.GetConnection();
        return await connection.QueryAsync<LoanItemDTO>(sql, new
        {
            keyword,
            status,
            onlyOverdue,
            fromDate = fromDate?.Date,
            toDateEnd,
            offset,
            pageSize
        });
    }

    public async Task<int> CountLoanItemsAsync(
        string searchValue = "",
        string itemStatus = "",
        bool? onlyOverdue = null,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        string keyword = string.IsNullOrWhiteSpace(searchValue) ? string.Empty : $"%{searchValue.Trim()}%";
        string status = itemStatus?.Trim() ?? string.Empty;
        DateTime? toDateEnd = toDate?.Date.AddDays(1);

        const string sql = @"
            SELECT COUNT(*)
            FROM dbo.LoanItems AS li
            INNER JOIN dbo.Loans AS l ON li.LoanId = l.LoanId
            INNER JOIN dbo.Members AS m ON l.MemberId = m.MemberId
            INNER JOIN dbo.BookCopies AS bc ON li.BookCopyId = bc.BookCopyId
            INNER JOIN dbo.Books AS b ON bc.BookId = b.BookId
            WHERE l.LoanStatus <> 'Cancelled'
              AND (@keyword = N''
                   OR bc.Barcode LIKE @keyword
                   OR b.Title LIKE @keyword
                   OR l.LoanCode LIKE @keyword
                   OR m.MemberCode LIKE @keyword
                   OR m.FullName LIKE @keyword)
              AND (@status = N''
                   OR (@status = N'History' AND li.ItemStatus IN ('Returned', 'Lost'))
                   OR li.ItemStatus = @status)
              AND (@onlyOverdue IS NULL OR @onlyOverdue = 0 OR (
                    li.ItemStatus = 'Borrowed'
                    AND l.LoanStatus = 'Active'
                    AND CAST(li.DueAt AS DATE) < CAST(GETDATE() AS DATE)
              ))
              AND (@fromDate IS NULL OR ISNULL(li.ReturnedAt, l.BorrowedAt) >= @fromDate)
              AND (@toDateEnd IS NULL OR ISNULL(li.ReturnedAt, l.BorrowedAt) < @toDateEnd);";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<int>(sql, new
        {
            keyword,
            status,
            onlyOverdue,
            fromDate = fromDate?.Date,
            toDateEnd
        });
    }

    public async Task<LoanItemDTO?> GetLoanItemAsync(int loanItemId)
    {
        const string sql = @"
            SELECT li.*,
                   l.LoanCode,
                   l.BorrowedAt,
                   l.LoanStatus,
                   m.MemberId,
                   m.MemberCode,
                   m.FullName AS MemberFullName,
                   b.BookId,
                   b.Title AS BookTitle,
                   b.ISBN,
                   bc.Barcode,
                   bc.CopyCondition,
                   bc.CopyStatus
            FROM dbo.LoanItems AS li
            INNER JOIN dbo.Loans AS l ON li.LoanId = l.LoanId
            INNER JOIN dbo.Members AS m ON l.MemberId = m.MemberId
            INNER JOIN dbo.BookCopies AS bc ON li.BookCopyId = bc.BookCopyId
            INNER JOIN dbo.Books AS b ON bc.BookId = b.BookId
            WHERE li.LoanItemId = @loanItemId;";

        using var connection = _db.GetConnection();
        return await connection.QueryFirstOrDefaultAsync<LoanItemDTO>(sql, new { loanItemId });
    }

    public async Task<int> ReturnItemsAsync(
        IEnumerable<(int LoanItemId, string ReturnCondition, string? Notes)> returns,
        DateTime returnedAt)
    {
        var returnList = returns.ToList();
        if (returnList.Count == 0) return 0;

        const string sqlGetItem = @"
            SELECT li.LoanItemId, li.LoanId, li.BookCopyId, li.ItemStatus, l.LoanStatus
            FROM dbo.LoanItems AS li
            INNER JOIN dbo.Loans AS l ON li.LoanId = l.LoanId
            WHERE li.LoanItemId = @LoanItemId;";

        const string sqlUpdateItem = @"
            UPDATE dbo.LoanItems
            SET ItemStatus = @ReturnedStatus,
                ReturnedAt = @ReturnedAt,
                ReturnCondition = @ReturnCondition,
                Notes = @Notes
            WHERE LoanItemId = @LoanItemId AND ItemStatus = @BorrowedStatus;";

        const string sqlUpdateCopy = @"
            UPDATE dbo.BookCopies
            SET CopyStatus = @AvailableStatus,
                CopyCondition = @ReturnCondition
            WHERE BookCopyId = @BookCopyId;";

        const string sqlCompleteLoan = @"
            UPDATE dbo.Loans
            SET LoanStatus = @CompletedStatus
            WHERE LoanId = @LoanId
              AND LoanStatus = @ActiveStatus
              AND NOT EXISTS (
                  SELECT 1 FROM dbo.LoanItems
                  WHERE LoanId = @LoanId AND ItemStatus = @BorrowedStatus
              );";

        using var connection = _db.GetConnection();
        await connection.OpenAsync();
        using var transaction = connection.BeginTransaction();

        try
        {
            int processedCount = 0;
            var affectedLoanIds = new HashSet<int>();

            foreach (var entry in returnList)
            {
                var item = await connection.QueryFirstOrDefaultAsync<dynamic>(
                    sqlGetItem, new { entry.LoanItemId }, transaction);

                if (item == null
                    || (string)item.LoanStatus != DatabaseConstansts.LOANS_LOANSTATUS_ACTIVE
                    || (string)item.ItemStatus != DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED)
                {
                    continue;
                }

                int updated = await connection.ExecuteAsync(sqlUpdateItem, new
                {
                    entry.LoanItemId,
                    ReturnedStatus = DatabaseConstansts.LOANITEMS_ITEMSTATUS_RETURNED,
                    BorrowedStatus = DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED,
                    ReturnedAt = returnedAt,
                    entry.ReturnCondition,
                    Notes = string.IsNullOrWhiteSpace(entry.Notes) ? null : entry.Notes.Trim()
                }, transaction);

                if (updated > 0)
                {
                    await connection.ExecuteAsync(sqlUpdateCopy, new
                    {
                        BookCopyId = (int)item.BookCopyId,
                        AvailableStatus = DatabaseConstansts.BOOKCOPIES_COPYSTATUS_AVAILABLE,
                        entry.ReturnCondition
                    }, transaction);

                    affectedLoanIds.Add((int)item.LoanId);
                    processedCount++;
                }
            }

            foreach (int loanId in affectedLoanIds)
            {
                await connection.ExecuteAsync(sqlCompleteLoan, new
                {
                    LoanId = loanId,
                    CompletedStatus = DatabaseConstansts.LOANS_LOANSTATUS_COMPLETED,
                    ActiveStatus = DatabaseConstansts.LOANS_LOANSTATUS_ACTIVE,
                    BorrowedStatus = DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED
                }, transaction);
            }

            transaction.Commit();
            return processedCount;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> MarkItemLostAsync(int loanItemId, DateTime reportedAt, string? notes)
    {
        const string sqlGetItem = @"
            SELECT li.LoanItemId, li.LoanId, li.BookCopyId, li.ItemStatus, l.LoanStatus
            FROM dbo.LoanItems AS li
            INNER JOIN dbo.Loans AS l ON li.LoanId = l.LoanId
            WHERE li.LoanItemId = @loanItemId;";

        const string sqlUpdateItem = @"
            UPDATE dbo.LoanItems
            SET ItemStatus = @LostStatus,
                ReturnedAt = @ReportedAt,
                ReturnCondition = NULL,
                Notes = @Notes
            WHERE LoanItemId = @loanItemId AND ItemStatus = @BorrowedStatus;";

        const string sqlUpdateCopy = @"
            UPDATE dbo.BookCopies
            SET CopyStatus = @LostStatus
            WHERE BookCopyId = @BookCopyId;";

        const string sqlCompleteLoan = @"
            UPDATE dbo.Loans
            SET LoanStatus = @CompletedStatus
            WHERE LoanId = @LoanId
              AND LoanStatus = @ActiveStatus
              AND NOT EXISTS (
                  SELECT 1 FROM dbo.LoanItems
                  WHERE LoanId = @LoanId AND ItemStatus = @BorrowedStatus
              );";

        using var connection = _db.GetConnection();
        await connection.OpenAsync();
        using var transaction = connection.BeginTransaction();

        try
        {
            var item = await connection.QueryFirstOrDefaultAsync<dynamic>(
                sqlGetItem, new { loanItemId }, transaction);

            if (item == null
                || (string)item.LoanStatus != DatabaseConstansts.LOANS_LOANSTATUS_ACTIVE
                || (string)item.ItemStatus != DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED)
            {
                transaction.Rollback();
                return false;
            }

            int updated = await connection.ExecuteAsync(sqlUpdateItem, new
            {
                loanItemId,
                LostStatus = DatabaseConstansts.LOANITEMS_ITEMSTATUS_LOST,
                BorrowedStatus = DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED,
                ReportedAt = reportedAt,
                Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
            }, transaction);

            if (updated == 0)
            {
                transaction.Rollback();
                return false;
            }

            await connection.ExecuteAsync(sqlUpdateCopy, new
            {
                BookCopyId = (int)item.BookCopyId,
                LostStatus = DatabaseConstansts.BOOKCOPIES_COPYSTATUS_LOST
            }, transaction);

            await connection.ExecuteAsync(sqlCompleteLoan, new
            {
                LoanId = (int)item.LoanId,
                CompletedStatus = DatabaseConstansts.LOANS_LOANSTATUS_COMPLETED,
                ActiveStatus = DatabaseConstansts.LOANS_LOANSTATUS_ACTIVE,
                BorrowedStatus = DatabaseConstansts.LOANITEMS_ITEMSTATUS_BORROWED
            }, transaction);

            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }
}