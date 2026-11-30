using System.Collections.Concurrent;
using BooksApi.Models;
using BooksApi.Services;
using MongoDB.Bson;

namespace BooksApi.Tests.Fakes;

public class InMemoryBookService : IBookService
{
    private readonly ConcurrentDictionary<string, Book> _books = new();

    public Task<List<Book>> GetAsync(int skip, int limit, CancellationToken ct = default) =>
        Task.FromResult(_books.Values.OrderBy(b => b.Id, StringComparer.Ordinal).Skip(skip).Take(limit).ToList());

    public Task<List<Book>> GetAllAsync() => GetAsync(0, int.MaxValue);

    public Task<long> CountAsync(CancellationToken ct = default) =>
        Task.FromResult((long)_books.Count);

    public Task<Book?> GetAsync(string id, CancellationToken ct = default) =>
        Task.FromResult(_books.GetValueOrDefault(id));

    public Task<Book> CreateAsync(Book book, CancellationToken ct = default)
    {
        book.Id = ObjectId.GenerateNewId().ToString();
        _books[book.Id] = book;
        return Task.FromResult(book);
    }

    public Task<bool> UpdateAsync(string id, Book bookIn, CancellationToken ct = default)
    {
        if (!_books.ContainsKey(id))
        {
            return Task.FromResult(false);
        }

        bookIn.Id = id;
        _books[id] = bookIn;
        return Task.FromResult(true);
    }

    public Task<bool> RemoveAsync(string id, CancellationToken ct = default) =>
        Task.FromResult(_books.TryRemove(id, out _));

    public Task RemoveAllAsync(CancellationToken ct = default)
    {
        _books.Clear();
        return Task.CompletedTask;
    }

    public Book Seed(string name = "Clean Code", string author = "Robert C. Martin")
    {
        var book = new Book { BookName = name, Author = author, Category = "Computers", Price = 43.15m };
        return CreateAsync(book).Result;
    }
}
