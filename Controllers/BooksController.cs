using BooksApi.Models;
using BooksApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace BooksApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class BooksController(IBookService bookService, IOptions<BooksApiOptions> options) : ControllerBase
{
    public const string TotalCountHeader = "X-Total-Count";
    public const int DefaultPageSize = 50;

    /// <summary>Lists books, paginated. The total number of books is returned in the <c>X-Total-Count</c> header.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<Book>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<Book>>> Get(
        CancellationToken ct,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = DefaultPageSize)
    {
        var maxPageSize = options.Value.MaxPageSize;
        if (page < 1)
        {
            ModelState.AddModelError(nameof(page), "page must be >= 1.");
        }
        if (pageSize < 1 || pageSize > maxPageSize)
        {
            ModelState.AddModelError(nameof(pageSize), $"pageSize must be between 1 and {maxPageSize}.");
        }
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        Response.Headers[TotalCountHeader] = (await bookService.CountAsync(ct)).ToString();
        return await bookService.GetAsync((page - 1) * pageSize, pageSize, ct);
    }

    [HttpGet("{id:length(24)}", Name = "GetBook")]
    [ProducesResponseType(typeof(Book), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Book>> Get(string id, CancellationToken ct)
    {
        var book = await bookService.GetAsync(id, ct);
        return book is null ? NotFound() : book;
    }

    [HttpPost]
    [ProducesResponseType(typeof(Book), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Book>> Create(Book book, CancellationToken ct)
    {
        var created = await bookService.CreateAsync(book, ct);
        return CreatedAtRoute("GetBook", new { id = created.Id }, created);
    }

    [HttpPut("{id:length(24)}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(string id, Book bookIn, CancellationToken ct) =>
        await bookService.UpdateAsync(id, bookIn, ct) ? NoContent() : NotFound();

    [HttpDelete("{id:length(24)}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        await bookService.RemoveAsync(id, ct) ? NoContent() : NotFound();

    /// <summary>Deletes every book. Disabled unless <c>BooksApi:AllowDeleteAll</c> is true.</summary>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(CancellationToken ct)
    {
        if (!options.Value.AllowDeleteAll)
        {
            return Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Bulk delete is disabled",
                detail: "Set BooksApi:AllowDeleteAll=true to enable DELETE /api/Books.");
        }

        await bookService.RemoveAllAsync(ct);
        return NoContent();
    }
}
