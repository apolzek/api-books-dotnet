using BooksApi.Models;

namespace BooksApi.Services;

public interface IBookService
{
    Task<List<Book>> GetAsync(int skip, int limit, CancellationToken ct = default);
    Task<long> CountAsync(CancellationToken ct = default);
    Task<Book?> GetAsync(string id, CancellationToken ct = default);
    Task<Book> CreateAsync(Book book, CancellationToken ct = default);
    Task<bool> UpdateAsync(string id, Book bookIn, CancellationToken ct = default);
    Task<bool> RemoveAsync(string id, CancellationToken ct = default);
    Task RemoveAllAsync(CancellationToken ct = default);
}
