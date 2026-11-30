namespace BooksApi.Models;

/// <summary>Feature flags bound from the <c>BooksApi</c> configuration section.</summary>
public class BooksApiOptions
{
    public const string SectionName = "BooksApi";

    /// <summary>Enables <c>DELETE /api/Books</c> (wipes the whole collection). Off by default.</summary>
    public bool AllowDeleteAll { get; set; }

    /// <summary>Exposes the diagnostic <c>/api/test/*</c> endpoints. Off by default.</summary>
    public bool EnableTestEndpoints { get; set; }

    /// <summary>Upper bound for the <c>pageSize</c> query parameter.</summary>
    public int MaxPageSize { get; set; } = 100;
}
