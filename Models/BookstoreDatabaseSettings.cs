namespace BooksApi.Models;

public class BookstoreDatabaseSettings
{
    public string BooksCollectionName { get; set; } = "Books";
    public string ConnectionString { get; set; } = "mongodb://localhost:27017";
    public string DatabaseName { get; set; } = "BookstoreDb";
}
