using Dapper;
using SLib23t1020077.DataLayer.Interfaces;
using SLib23t1020077.Models.DTOS;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.DataLayer.SQLServer;

/// <summary>
/// Cài đặt các phép xử lý dữ liệu cho đầu sách và bản sao sách bằng Dapper và SQL Server.
/// </summary>
public class BookRepository : IBookRepository
{
    private readonly DbHelper _db;

    public BookRepository(DbHelper db)
    {
        _db = db;
    }

    // =====================================================================
    // ĐẦU SÁCH (Books)
    // =====================================================================

    public async Task<IEnumerable<BookDTO>> ListAsync(
        int page = 1,
        int pageSize = 10,
        string searchValue = "",
        int categoryId = 0,
        int publisherId = 0,
        int languageId = 0,
        bool? isActive = null)
    {
        if (page <= 0) page = 1;
        if (pageSize <= 0) pageSize = 10;

        string keyword = string.IsNullOrWhiteSpace(searchValue) ? string.Empty : $"%{searchValue.Trim()}%";
        int offset = (page - 1) * pageSize;

        const string sql = @"
            SELECT b.*,
                   p.PublisherName,
                   l.LanguageName,
                   ISNULL(STUFF((
                       SELECT N', ' + a.AuthorName
                       FROM dbo.BookAuthors AS ba
                       INNER JOIN dbo.Authors AS a ON ba.AuthorId = a.AuthorId
                       WHERE ba.BookId = b.BookId
                       ORDER BY ba.AuthorOrder ASC, a.AuthorName ASC
                       FOR XML PATH(''), TYPE
                   ).value('.', 'nvarchar(max)'), 1, 2, N''), N'') AS AuthorNames,
                   ISNULL(STUFF((
                       SELECT N', ' + c.CategoryName
                       FROM dbo.BookCategories AS bc
                       INNER JOIN dbo.Categories AS c ON bc.CategoryId = c.CategoryId
                       WHERE bc.BookId = b.BookId
                       ORDER BY c.CategoryName ASC
                       FOR XML PATH(''), TYPE
                   ).value('.', 'nvarchar(max)'), 1, 2, N''), N'') AS CategoryNames,
                   (SELECT COUNT(*) FROM dbo.BookCopies AS cp WHERE cp.BookId = b.BookId) AS TotalCopies,
                   (SELECT COUNT(*) FROM dbo.BookCopies AS cp WHERE cp.BookId = b.BookId AND cp.CopyStatus = 'Available') AS AvailableCopies
            FROM dbo.Books AS b
            LEFT JOIN dbo.Publishers AS p ON b.PublisherId = p.PublisherId
            LEFT JOIN dbo.Languages AS l ON b.LanguageId = l.LanguageId
            WHERE (@keyword = N'' OR b.Title LIKE @keyword OR b.ISBN LIKE @keyword)
              AND (@categoryId <= 0 OR EXISTS (
                    SELECT 1 FROM dbo.BookCategories AS bc
                    WHERE bc.BookId = b.BookId AND bc.CategoryId = @categoryId
              ))
              AND (@publisherId <= 0 OR b.PublisherId = @publisherId)
              AND (@languageId <= 0 OR b.LanguageId = @languageId)
              AND (@isActive IS NULL OR b.IsActive = @isActive)
            ORDER BY b.BookId DESC
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;";

        using var connection = _db.GetConnection();
        return await connection.QueryAsync<BookDTO>(sql, new
        {
            keyword,
            categoryId,
            publisherId,
            languageId,
            isActive,
            offset,
            pageSize
        });
    }

    public async Task<int> CountAsync(
        string searchValue = "",
        int categoryId = 0,
        int publisherId = 0,
        int languageId = 0,
        bool? isActive = null)
    {
        string keyword = string.IsNullOrWhiteSpace(searchValue) ? string.Empty : $"%{searchValue.Trim()}%";

        const string sql = @"
            SELECT COUNT(*)
            FROM dbo.Books AS b
            WHERE (@keyword = N'' OR b.Title LIKE @keyword OR b.ISBN LIKE @keyword)
              AND (@categoryId <= 0 OR EXISTS (
                    SELECT 1 FROM dbo.BookCategories AS bc
                    WHERE bc.BookId = b.BookId AND bc.CategoryId = @categoryId
              ))
              AND (@publisherId <= 0 OR b.PublisherId = @publisherId)
              AND (@languageId <= 0 OR b.LanguageId = @languageId)
              AND (@isActive IS NULL OR b.IsActive = @isActive);";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<int>(sql, new
        {
            keyword,
            categoryId,
            publisherId,
            languageId,
            isActive
        });
    }

    public async Task<BookDTO?> GetAsync(int id)
    {
        const string sqlBook = @"
            SELECT b.*,
                   p.PublisherName,
                   l.LanguageName,
                   (SELECT COUNT(*) FROM dbo.BookCopies AS cp WHERE cp.BookId = b.BookId) AS TotalCopies,
                   (SELECT COUNT(*) FROM dbo.BookCopies AS cp WHERE cp.BookId = b.BookId AND cp.CopyStatus = 'Available') AS AvailableCopies
            FROM dbo.Books AS b
            LEFT JOIN dbo.Publishers AS p ON b.PublisherId = p.PublisherId
            LEFT JOIN dbo.Languages AS l ON b.LanguageId = l.LanguageId
            WHERE b.BookId = @id;";

        const string sqlAuthors = @"
            SELECT ba.BookId,
                   ba.AuthorId,
                   ba.AuthorOrder,
                   ba.Contribution,
                   a.AuthorName
            FROM dbo.BookAuthors AS ba
            INNER JOIN dbo.Authors AS a ON ba.AuthorId = a.AuthorId
            WHERE ba.BookId = @id
            ORDER BY ba.AuthorOrder ASC, a.AuthorName ASC;";

        const string sqlCategories = @"
            SELECT bc.CategoryId
            FROM dbo.BookCategories AS bc
            WHERE bc.BookId = @id;";

        using var connection = _db.GetConnection();
        var book = await connection.QueryFirstOrDefaultAsync<BookDTO>(sqlBook, new { id });
        if (book == null)
            return null;

        var authors = (await connection.QueryAsync<BookAuthorDTO>(sqlAuthors, new { id })).ToList();
        var categoryIds = (await connection.QueryAsync<int>(sqlCategories, new { id })).ToList();

        book.Authors = authors;
        book.SelectedCategoryIds = categoryIds;
        book.AuthorNames = string.Join(", ", authors.Select(a => a.AuthorName));

        const string sqlCategoryNames = @"
            SELECT c.CategoryName
            FROM dbo.BookCategories AS bc
            INNER JOIN dbo.Categories AS c ON bc.CategoryId = c.CategoryId
            WHERE bc.BookId = @id
            ORDER BY c.CategoryName ASC;";

        var categoryNames = await connection.QueryAsync<string>(sqlCategoryNames, new { id });
        book.CategoryNames = string.Join(", ", categoryNames);

        return book;
    }

    public async Task<bool> ExistsIsbnAsync(string isbn, int excludeBookId = 0)
    {
        const string sql = @"
            SELECT CASE
                       WHEN EXISTS (
                           SELECT 1 FROM dbo.Books
                           WHERE ISBN = @isbn AND BookId <> @excludeBookId
                       )
                       THEN 1 ELSE 0
                   END;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<bool>(sql, new { isbn, excludeBookId });
    }

    public async Task<int> AddAsync(Book data, IEnumerable<BookAuthor> authors, IEnumerable<int> categoryIds)
    {
        const string sqlInsertBook = @"
            INSERT INTO dbo.Books
            (
                ISBN, Title, Subtitle, PublisherId, LanguageId,
                PublicationYear, Edition, Description, PageCount,
                CoverImagePath, IsActive, CreatedAt, UpdatedAt
            )
            VALUES
            (
                @ISBN, @Title, @Subtitle, @PublisherId, @LanguageId,
                @PublicationYear, @Edition, @Description, @PageCount,
                @CoverImagePath, @IsActive, @CreatedAt, @UpdatedAt
            );

            SELECT CAST(SCOPE_IDENTITY() AS int);";

        const string sqlInsertAuthor = @"
            INSERT INTO dbo.BookAuthors (BookId, AuthorId, AuthorOrder, Contribution)
            VALUES (@BookId, @AuthorId, @AuthorOrder, @Contribution);";

        const string sqlInsertCategory = @"
            INSERT INTO dbo.BookCategories (BookId, CategoryId)
            VALUES (@BookId, @CategoryId);";

        using var connection = _db.GetConnection();
        await connection.OpenAsync();
        using var transaction = connection.BeginTransaction();

        try
        {
            int newBookId = await connection.ExecuteScalarAsync<int>(sqlInsertBook, data, transaction);

            foreach (var author in authors)
            {
                await connection.ExecuteAsync(sqlInsertAuthor, new
                {
                    BookId = newBookId,
                    author.AuthorId,
                    author.AuthorOrder,
                    author.Contribution
                }, transaction);
            }

            foreach (int catId in categoryIds.Distinct())
            {
                await connection.ExecuteAsync(sqlInsertCategory, new
                {
                    BookId = newBookId,
                    CategoryId = catId
                }, transaction);
            }

            transaction.Commit();
            return newBookId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> UpdateAsync(Book data, IEnumerable<BookAuthor> authors, IEnumerable<int> categoryIds)
    {
        const string sqlUpdateBook = @"
            UPDATE dbo.Books
            SET ISBN = @ISBN,
                Title = @Title,
                Subtitle = @Subtitle,
                PublisherId = @PublisherId,
                LanguageId = @LanguageId,
                PublicationYear = @PublicationYear,
                Edition = @Edition,
                Description = @Description,
                PageCount = @PageCount,
                UpdatedAt = @UpdatedAt
            WHERE BookId = @BookId;";

        const string sqlDeleteAuthors = @"DELETE FROM dbo.BookAuthors WHERE BookId = @BookId;";
        const string sqlDeleteCategories = @"DELETE FROM dbo.BookCategories WHERE BookId = @BookId;";

        const string sqlInsertAuthor = @"
            INSERT INTO dbo.BookAuthors (BookId, AuthorId, AuthorOrder, Contribution)
            VALUES (@BookId, @AuthorId, @AuthorOrder, @Contribution);";

        const string sqlInsertCategory = @"
            INSERT INTO dbo.BookCategories (BookId, CategoryId)
            VALUES (@BookId, @CategoryId);";

        using var connection = _db.GetConnection();
        await connection.OpenAsync();
        using var transaction = connection.BeginTransaction();

        try
        {
            int rows = await connection.ExecuteAsync(sqlUpdateBook, data, transaction);
            if (rows <= 0)
            {
                transaction.Rollback();
                return false;
            }

            await connection.ExecuteAsync(sqlDeleteAuthors, new { data.BookId }, transaction);
            await connection.ExecuteAsync(sqlDeleteCategories, new { data.BookId }, transaction);

            foreach (var author in authors)
            {
                await connection.ExecuteAsync(sqlInsertAuthor, new
                {
                    data.BookId,
                    author.AuthorId,
                    author.AuthorOrder,
                    author.Contribution
                }, transaction);
            }

            foreach (int catId in categoryIds.Distinct())
            {
                await connection.ExecuteAsync(sqlInsertCategory, new
                {
                    data.BookId,
                    CategoryId = catId
                }, transaction);
            }

            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> UpdateActiveStatusAsync(int bookId, bool isActive)
    {
        const string sql = @"
            UPDATE dbo.Books
            SET IsActive = @isActive,
                UpdatedAt = SYSDATETIME()
            WHERE BookId = @bookId;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteAsync(sql, new { bookId, isActive }) > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        const string sqlDeleteAuthors = @"DELETE FROM dbo.BookAuthors WHERE BookId = @id;";
        const string sqlDeleteCategories = @"DELETE FROM dbo.BookCategories WHERE BookId = @id;";
        const string sqlDeleteBook = @"DELETE FROM dbo.Books WHERE BookId = @id;";

        using var connection = _db.GetConnection();
        await connection.OpenAsync();
        using var transaction = connection.BeginTransaction();

        try
        {
            await connection.ExecuteAsync(sqlDeleteAuthors, new { id }, transaction);
            await connection.ExecuteAsync(sqlDeleteCategories, new { id }, transaction);
            int rows = await connection.ExecuteAsync(sqlDeleteBook, new { id }, transaction);

            transaction.Commit();
            return rows > 0;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> InUsedAsync(int id)
    {
        const string sql = @"
            SELECT CASE
                       WHEN EXISTS (SELECT 1 FROM dbo.BookCopies WHERE BookId = @id)
                       THEN 1 ELSE 0
                   END;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<bool>(sql, new { id });
    }

    // =====================================================================
    // BẢN SAO SÁCH (BookCopies)
    // =====================================================================

    public async Task<IEnumerable<BookCopyDTO>> ListCopiesByBookAsync(int bookId)
    {
        const string sql = @"
            SELECT cp.*,
                   loc.LocationCode,
                   loc.LocationName
            FROM dbo.BookCopies AS cp
            LEFT JOIN dbo.Locations AS loc ON cp.LocationId = loc.LocationId
            WHERE cp.BookId = @bookId
            ORDER BY cp.BookCopyId ASC;";

        using var connection = _db.GetConnection();
        return await connection.QueryAsync<BookCopyDTO>(sql, new { bookId });
    }

    public async Task<BookCopyDTO?> GetCopyAsync(int bookCopyId)
    {
        const string sql = @"
            SELECT cp.*,
                   loc.LocationCode,
                   loc.LocationName
            FROM dbo.BookCopies AS cp
            LEFT JOIN dbo.Locations AS loc ON cp.LocationId = loc.LocationId
            WHERE cp.BookCopyId = @bookCopyId;";

        using var connection = _db.GetConnection();
        return await connection.QueryFirstOrDefaultAsync<BookCopyDTO>(sql, new { bookCopyId });
    }

    public async Task<string?> GetMaxBarcodeByPrefixAsync(string prefix)
    {
        const string sql = @"
            SELECT TOP (1) Barcode
            FROM dbo.BookCopies
            WHERE Barcode LIKE @pattern
            ORDER BY LEN(Barcode) DESC, Barcode DESC;";

        using var connection = _db.GetConnection();
        return await connection.QueryFirstOrDefaultAsync<string>(sql, new { pattern = $"{prefix}%" });
    }

    public async Task<bool> ExistsBarcodeAsync(string barcode)
    {
        const string sql = @"
            SELECT CASE
                       WHEN EXISTS (SELECT 1 FROM dbo.BookCopies WHERE Barcode = @barcode)
                       THEN 1 ELSE 0
                   END;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<bool>(sql, new { barcode });
    }

    public async Task<int> AddCopyAsync(BookCopy data)
    {
        const string sql = @"
            INSERT INTO dbo.BookCopies
            (
                BookId, Barcode, LocationId, AcquisitionDate,
                AcquisitionPrice, CopyCondition, CopyStatus, Notes
            )
            VALUES
            (
                @BookId, @Barcode, @LocationId, @AcquisitionDate,
                @AcquisitionPrice, @CopyCondition, @CopyStatus, @Notes
            );

            SELECT CAST(SCOPE_IDENTITY() AS int);";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<int>(sql, data);
    }

    public async Task<bool> UpdateCopyAsync(BookCopy data)
    {
        const string sql = @"
            UPDATE dbo.BookCopies
            SET LocationId = @LocationId,
                AcquisitionDate = @AcquisitionDate,
                AcquisitionPrice = @AcquisitionPrice,
                CopyCondition = @CopyCondition,
                CopyStatus = @CopyStatus,
                Notes = @Notes
            WHERE BookCopyId = @BookCopyId;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteAsync(sql, data) > 0;
    }

    public async Task<bool> DeleteCopyAsync(int bookCopyId)
    {
        const string sql = @"DELETE FROM dbo.BookCopies WHERE BookCopyId = @bookCopyId;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteAsync(sql, new { bookCopyId }) > 0;
    }

    public async Task<bool> CopyInUsedAsync(int bookCopyId)
    {
        const string sql = @"
            SELECT CASE
                       WHEN EXISTS (SELECT 1 FROM dbo.LoanItems WHERE BookCopyId = @bookCopyId)
                       THEN 1 ELSE 0
                   END;";

        using var connection = _db.GetConnection();
        return await connection.ExecuteScalarAsync<bool>(sql, new { bookCopyId });
    }
}
