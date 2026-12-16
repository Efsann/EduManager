using EduManager.DataAccess;
using EduManager.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduManager.Business;

public sealed partial class SchoolService
{
    public Task SaveBookAsync(Book input) => WriteAsync(input.Id == 0 ? "Created" : "Updated", "Book", async (work, _) =>
    {
        var isbn = input.Isbn.Trim().Replace("-", "").Replace(" ", "").ToUpperInvariant();
        if (!ValidIsbn(isbn))
            throw new SchoolException("ISBN-10 və ya ISBN-13 kodunu yoxlayın.", "Enter a valid ISBN-10 or ISBN-13.");
        if (isbn.Length == 10)
        {
            var prefix = "978" + isbn[..9];
            isbn = prefix + ((10 - prefix.Select((digit, index) => (digit - '0') * (index % 2 == 0 ? 1 : 3)).Sum() % 10) % 10);
        }
        if (await work.Set<Book>().Read().AnyAsync(x => x.Isbn == isbn && x.Id != input.Id))
            throw Duplicate();
        var row = await Edit<Book>(work, input.Id);
        var borrowed = row.TotalCopies - row.AvailableCopies;
        if (input.TotalCopies is < 1 or > 10000 || input.TotalCopies < borrowed)
            throw new SchoolException("Nüsxə sayı 1–10 000 olmalı və verilən nüsxələri əhatə etməlidir.",
                "Enter 1–10,000 copies, including all copies currently on loan.");
        if (input.PublicationYear is int year && (year < 1000 || year > Today.Year))
            throw new SchoolException("Nəşr ilini yoxlayın.", "Check the publication year.");
        if (input.Archived && borrowed > 0) throw History();
        row.PublicationYear = input.PublicationYear;
        row.Archived = input.Archived;
        row.Isbn = isbn;
        row.Title = Valid.Text(input.Title, 160, "Kitabın adı", "Book title");
        row.Author = Valid.Text(input.Author, 120, "Müəllif", "Author");
        row.Category = Valid.Text(input.Category, 60, "Kateqoriya", "Category");
        row.TotalCopies = input.TotalCopies;
        row.AvailableCopies = input.TotalCopies - borrowed;
        return row;
    }, adminOnly: true);

    public Task DeleteBookAsync(int id) => DeleteDirectoryEntry<Book>("Book", id,
        work => work.Set<BookLoan>().Read().AnyAsync(x => x.BookId == id));

    public Task BorrowAsync(int bookId, int studentId, DateOnly due) => WriteAsync("Borrowed", "BookLoan", async (work, _) =>
    {
        var book = await Require<Book>(work, bookId);
        if (!(await Require<Student>(work, studentId)).Active) throw Inactive();
        if (due <= Today || due > Today.AddYears(1))
            throw new SchoolException("Son qaytarma tarixi sabahdan bir ilədək olmalıdır.", "Due date must be between tomorrow and one year from today.");
        if (book.Archived || book.AvailableCopies < 1)
            throw new SchoolException("Kitabın boş nüsxəsi yoxdur.", "No copies are available.");
        if (await work.Set<BookLoan>().Read().AnyAsync(x => x.StudentId == studentId && x.BookId == bookId && x.ReturnedOn == null))
            throw Duplicate();
        var loan = new BookLoan { BookId = bookId, StudentId = studentId, BorrowedOn = Today, DueOn = due };
        work.Set<BookLoan>().Add(loan);
        book.AvailableCopies--;
        return loan;
    }, adminOnly: true);

    public Task ReturnAsync(int loanId) => WriteAsync("Returned", "BookLoan", async (work, _) =>
    {
        var loan = await Require<BookLoan>(work, loanId);
        if (loan.ReturnedOn != null)
            throw new SchoolException("Kitab artıq qaytarılıb.", "This loan has already been returned.");
        if (Today < loan.BorrowedOn)
            throw new SchoolException("Sistem tarixini yoxlayın.", "Check the system date.");
        var book = await Require<Book>(work, loan.BookId);
        loan.ReturnedOn = Today;
        book.AvailableCopies++;
        return loan;
    }, adminOnly: true);

    public Task SaveAnnouncementAsync(Announcement input) => WriteAsync(input.Id == 0 ? "Created" : "Updated", "Announcement", async (work, actor) =>
    {
        Valid.Enum(input.Audience);
        Valid.Enum(input.Priority);
        if (input.PublishedOn < new DateOnly(2000, 1, 1) || input.PublishedOn > Today.AddYears(5))
            throw new SchoolException("Yayım tarixini yoxlayın.", "Check the publication date.");
        var row = await Edit<Announcement>(work, input.Id);
        row.Title = Valid.Text(input.Title, 130, "Başlıq", "Title");
        row.Body = Valid.Text(input.Body, 2500, "Mətn", "Message");
        if (input.ExpiresOn < input.PublishedOn) throw new SchoolException("Elanın bitmə tarixini yoxlayın.", "Check the expiration date.");
        if (input.ClassId is int classId) await Require<SchoolClass>(work, classId);
        row.AuthorId ??= actor.Id;
        row.ClassId = input.ClassId;
        row.ExpiresOn = input.ExpiresOn;
        row.PublishedOn = input.PublishedOn;
        row.Audience = input.Audience;
        row.Priority = input.Priority;
        row.Active = input.Active;
        return row;
    }, adminOnly: true);

    public Task DeleteAnnouncementAsync(int id) => DeleteDirectoryEntry<Announcement>("Announcement", id, _ => Task.FromResult(false));

    public Task SaveSchoolNameAsync(string value) => WriteAsync("Updated", "Setting", async (work, _) =>
    {
        const string key = "SchoolName";
        var row = await work.Set<ApplicationSetting>().Query().SingleOrDefaultAsync(x => x.Key == key);
        if (row is null)
        {
            row = new() { Key = key };
            work.Set<ApplicationSetting>().Add(row);
        }
        row.Value = Valid.Text(value, 100, "Məktəbin adı", "School name");
        return row;
    }, adminOnly: true);

    public Task VerifyAdministratorAsync() => ReadAsync((_, actor) =>
    {
        Admin(actor);
        return Task.FromResult(true);
    });

    public Task LogMaintenanceAsync(string action) => WriteAsync(action, "Database", (_, _) =>
        Task.FromResult<Record?>(null), adminOnly: true);

    private static bool ValidIsbn(string value)
    {
        if (value.Length == 13 && (value.StartsWith("978") || value.StartsWith("979")) && value.All(char.IsAsciiDigit))
            return value.Select((digit, index) => (digit - '0') * (index % 2 == 0 ? 1 : 3)).Sum() % 10 == 0;
        return value.Length == 10 && value[..9].All(char.IsAsciiDigit) && (char.IsAsciiDigit(value[9]) || value[9] == 'X') &&
            value.Select((digit, index) => (digit == 'X' ? 10 : digit - '0') * (10 - index)).Sum() % 11 == 0;
    }
}
