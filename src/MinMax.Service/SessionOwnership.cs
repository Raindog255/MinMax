using MinMax.Infrastructure.Entities;

namespace MinMax.Service;

/// <summary>
/// Whose workouts a caller may read or change. Everyone gets only their own: a joined person the ones
/// they started, the shared household key the ones with no owner.
/// </summary>
public static class SessionOwnership
{
    public static AuthPrincipal GetPrincipal(HttpContext http) =>
        http.Items[AuthPrincipal.HttpContextItemKey] as AuthPrincipal
        ?? throw new InvalidOperationException("Session endpoints need an authenticated caller.");

    /// <summary>The owner to store on, and match against, <see cref="Session.CreatedByUserId"/>.</summary>
    public static Guid? OwnerId(AuthPrincipal principal) =>
        principal.IsApiKey
            ? null
            : principal.UserId ?? throw new InvalidOperationException("A signed-in person needs a user id.");

    public static IQueryable<Session> OwnedBy(this IQueryable<Session> query, AuthPrincipal principal)
    {
        var ownerId = OwnerId(principal);
        return query.Where(item => item.CreatedByUserId == ownerId);
    }

    public static IQueryable<SessionSet> OwnedBy(this IQueryable<SessionSet> query, AuthPrincipal principal)
    {
        var ownerId = OwnerId(principal);
        return query.Where(item => item.Session.CreatedByUserId == ownerId);
    }
}
