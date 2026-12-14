using Microsoft.EntityFrameworkCore;
using MinMax.Application;
using MinMax.Application.Contracts;
using MinMax.Infrastructure;
using MinMax.Infrastructure.Entities;

namespace MinMax.Service;

public static class InviteEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/me", (HttpContext http) =>
        {
            var principal = http.Items[AuthPrincipal.HttpContextItemKey] as AuthPrincipal;
            if (principal is null)
            {
                return Results.Unauthorized();
            }

            return Results.Ok(new MeDto(principal.Kind, principal.UserId, principal.DisplayName));
        });

        app.MapGet("/users", async (WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            var users = await db.Users
                .AsNoTracking()
                .OrderBy(item => item.CreatedAt)
                .Select(item => new UserDto(
                    item.Id,
                    item.DisplayName,
                    item.IsActive,
                    item.CreatedAt,
                    item.LastSeenAt))
                .ToListAsync(cancellationToken);

            return Results.Ok(users);
        });

        var invites = app.MapGroup("/invites");

        invites.MapGet("/", async (WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            var items = await db.Invites
                .AsNoTracking()
                .Include(item => item.CreatedByUser)
                .Include(item => item.RedeemedByUser)
                .OrderByDescending(item => item.CreatedAt)
                .ToListAsync(cancellationToken);

            return Results.Ok(items.Select(ToDto).ToList());
        });

        invites.MapPost("/", async (
            CreateInviteRequest? request,
            HttpContext http,
            WorkoutDbContext db,
            CancellationToken cancellationToken) =>
        {
            var principal = http.Items[AuthPrincipal.HttpContextItemKey] as AuthPrincipal;
            if (principal is null)
            {
                return Results.Unauthorized();
            }

            var days = request?.ExpiresInDays;
            if (days is < 1 or > 365)
            {
                return Results.BadRequest(new { error = "ExpiresInDays must be between 1 and 365 when set." });
            }

            var now = DateTimeOffset.UtcNow;
            var invite = new Invite
            {
                Id = Guid.NewGuid(),
                Code = AuthTokens.CreateInviteCode(),
                CreatedByApiKey = principal.IsApiKey,
                CreatedByUserId = principal.UserId,
                CreatedAt = now,
                ExpiresAt = days is null ? null : now.AddDays(days.Value),
                Note = string.IsNullOrWhiteSpace(request?.Note) ? null : request!.Note.Trim()
            };

            db.Invites.Add(invite);
            await db.SaveChangesAsync(cancellationToken);

            if (principal.UserId is Guid creatorId)
            {
                invite.CreatedByUser = await db.Users.AsNoTracking()
                    .FirstOrDefaultAsync(item => item.Id == creatorId, cancellationToken);
            }

            return Results.Created($"/invites/{invite.Id}", ToDto(invite));
        });

        // Public redeem — registered without auth via middleware allow-list.
        invites.MapPost("/redeem", async (
            RedeemInviteRequest request,
            WorkoutDbContext db,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Code))
            {
                return Results.BadRequest(new { error = "Code is required." });
            }

            if (string.IsNullOrWhiteSpace(request.DisplayName))
            {
                return Results.BadRequest(new { error = "DisplayName is required." });
            }

            var code = request.Code.Trim();
            var invite = await db.Invites
                .FirstOrDefaultAsync(item => item.Code == code, cancellationToken);

            if (invite is null)
            {
                return Results.NotFound(new { error = "Invite not found." });
            }

            if (invite.RedeemedAt is not null)
            {
                return Results.Conflict(new { error = "Invite already redeemed." });
            }

            if (invite.ExpiresAt is not null && invite.ExpiresAt < DateTimeOffset.UtcNow)
            {
                return Results.BadRequest(new { error = "Invite has expired." });
            }

            var accessToken = AuthTokens.CreateAccessToken();
            var now = DateTimeOffset.UtcNow;
            var user = new User
            {
                Id = Guid.NewGuid(),
                DisplayName = request.DisplayName.Trim(),
                AccessTokenHash = AuthTokens.HashToken(accessToken),
                IsActive = true,
                CreatedAt = now,
                LastSeenAt = now
            };

            invite.RedeemedAt = now;
            invite.RedeemedByUserId = user.Id;

            db.Users.Add(user);
            await db.SaveChangesAsync(cancellationToken);

            var dto = new UserDto(user.Id, user.DisplayName, user.IsActive, user.CreatedAt, user.LastSeenAt);
            return Results.Ok(new RedeemInviteResponse(dto, accessToken, "Bearer"));
        });
    }

    private static InviteDto ToDto(Invite invite) =>
        new(
            invite.Id,
            invite.Code,
            $"/join/{invite.Code}",
            invite.CreatedByApiKey,
            invite.CreatedByUserId,
            invite.CreatedByUser?.DisplayName,
            invite.CreatedAt,
            invite.ExpiresAt,
            invite.RedeemedAt,
            invite.RedeemedByUserId,
            invite.RedeemedByUser?.DisplayName,
            invite.Note);
}
