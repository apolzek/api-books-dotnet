using BooksApi.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace BooksApi.Services;

public class BookService : IBookService
{
    private readonly IMongoCollection<Book> _books;

    public BookService(IMongoClient client, IOptions<BookstoreDatabaseSettings> options)
    {
        var settings = options.Value;
        var database = client.GetDatabase(settings.DatabaseName);
        _books = database.GetCollection<Book>(settings.BooksCollectionName);
    }

    public Task<List<Book>> GetAsync(int skip, int limit, CancellationToken ct = default) =>
        _books.Find(FilterDefinition<Book>.Empty)
            .SortBy(book => book.Id) // stable order so pages don't overlap
            .Skip(skip)
            .Limit(limit)
            .ToListAsync(ct);

    public Task<long> CountAsync(CancellationToken ct = default) =>
        _books.CountDocumentsAsync(FilterDefinition<Book>.Empty, cancellationToken: ct);

    public async Task<Book?> GetAsync(string id, CancellationToken ct = default) =>
        await _books.Find(book => book.Id == id).FirstOrDefaultAsync(ct);

    public async Task<Book> CreateAsync(Book book, CancellationToken ct = default)
    {
        book.Id = null; // let MongoDB generate the ObjectId
        await _books.InsertOneAsync(book, cancellationToken: ct);
        return book;
    }

    public async Task<bool> UpdateAsync(string id, Book bookIn, CancellationToken ct = default)
    {
        bookIn.Id = id;
        var result = await _books.ReplaceOneAsync(book => book.Id == id, bookIn, cancellationToken: ct);
        return result.MatchedCount > 0;
    }

    public async Task<bool> RemoveAsync(string id, CancellationToken ct = default)
    {
        var result = await _books.DeleteOneAsync(book => book.Id == id, ct);
        return result.DeletedCount > 0;
    }

    public Task RemoveAllAsync(CancellationToken ct = default) =>
        _books.DeleteManyAsync(FilterDefinition<Book>.Empty, ct);
}
