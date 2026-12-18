using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Catalog.Domain;
using TixHub.Modules.Catalog.Infrastructure;

namespace TixHub.Modules.Catalog.Features.ListEvents;

internal static class ListEvents
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 50;

    public sealed record EventItem(
        Guid EventId,
        string Title,
        string Category,
        string City,
        string VenueName,
        DateTime StartsAtUtc,
        DateTime EndsAtUtc,
        string Status);

    public sealed record Response(
        IReadOnlyList<EventItem> Items,
        int Page,
        int PageSize,
        int TotalCount,
        int TotalPages);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/events", Handle)
            .AllowAnonymous();
    }

    private static async Task<IResult> Handle(
        string? city,
        string? category,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int? page,
        int? pageSize,
        CatalogDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (from > to)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid date range",
                detail: "'from' must be before 'to'.");
        }

        var currentPage = Math.Max(page ?? 1, 1);
        var size = Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize);
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        var query = db.Events
            .AsNoTracking()
            .Where(e => e.Status == EventStatus.Published
                     || e.Status == EventStatus.OnSale
                     || e.Status == EventStatus.SoldOut)
            .Where(e => e.StartsAtUtc > nowUtc);

        if (!string.IsNullOrWhiteSpace(city))
        {
            query = query.Where(e => e.City == city.Trim());
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(e => e.Category == category.Trim());
        }

        if (from is not null)
        {
            var fromUtc = from.Value.UtcDateTime;
            query = query.Where(e => e.StartsAtUtc >= fromUtc);
        }

        if (to is not null)
        {
            var toUtc = to.Value.UtcDateTime;
            query = query.Where(e => e.StartsAtUtc <= toUtc);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(e => e.StartsAtUtc)
            .ThenBy(e => e.Id)
            .Skip((currentPage - 1) * size)
            .Take(size)
            .Join(db.Venues, e => e.VenueId, v => v.Id, (e, v) => new EventItem(
                e.Id,
                e.Title,
                e.Category,
                e.City,
                v.Name,
                e.StartsAtUtc,
                e.EndsAtUtc,
                e.Status.ToString()))
            .ToListAsync(cancellationToken);

        var totalPages = (int)Math.Ceiling(totalCount / (double)size);

        return Results.Ok(new Response(items, currentPage, size, totalCount, totalPages));
    }
}