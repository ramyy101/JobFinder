using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using static JobAccess;

internal static class AccountsEndpoints
{
    internal static void MapAccounts(this RouteGroupBuilder api, SymmetricSecurityKey key)
    {
        var hasher = new PasswordHasher<Account>();
        var dummy = new Account();
        var dummyHash = hasher.HashPassword(dummy, Guid.NewGuid().ToString("N"));
        api.MapPost("/register", async (Registration r, Store db) =>
        {
            if (r.Email is null || !new EmailAddressAttribute().IsValid(r.Email) || r.Email.Length > 200 || r.Password is not { Length: >= 8 and <= 128 } || r.Password != r.ConfirmPassword || r.Role is not ("User" or "Company"))
                return Results.BadRequest("Check email, role and matching passwords (8–128 characters).");
            var a = new Account
            {
                Email = r.Email.Trim().ToLowerInvariant(),
                Role = r.Role
            };
            a.Hash = hasher.HashPassword(a, r.Password);
            db.Accounts.Add(a);
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException e)when (Duplicate(e))
            {
                return Results.Conflict("Email already registered.");
            }

            return Results.Ok();
        }).RequireRateLimiting("authentication");
        api.MapPost("/login", async (Credentials r, Store db, LoginGuard guard) =>
        {
            if (string.IsNullOrWhiteSpace(r.Email) || r.Email.Length > 200 || r.Password is not { Length: >= 8 and <= 128 })
                return Results.Unauthorized();
            var email = r.Email.Trim().ToLowerInvariant();
            if (guard.Blocked(email))
                return Results.StatusCode(429);
            var a = await db.Accounts.SingleOrDefaultAsync(x => x.Email == email);
            var result = hasher.VerifyHashedPassword(a ?? dummy, a?.Hash ?? dummyHash, r.Password);
            if (a == null || result == PasswordVerificationResult.Failed)
            {
                guard.Failed(email);
                return Results.Unauthorized();
            }

            guard.Clear(email);
            var token = new JwtSecurityToken("JobFinder", "Web", new[] { new Claim(ClaimTypes.NameIdentifier, a.Id.ToString()), new Claim(ClaimTypes.Role, a.Role) }, expires: DateTime.UtcNow.AddHours(1), signingCredentials: new(key, SecurityAlgorithms.HmacSha256));
            return Results.Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token), a.Role });
        }).RequireRateLimiting("authentication");
    }
}
