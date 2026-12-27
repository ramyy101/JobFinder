using Microsoft.Extensions.Caching.Memory;
using System.Threading.RateLimiting;

internal sealed class LoginGuard : IDisposable
{
    private readonly MemoryCache failures = new(new MemoryCacheOptions { SizeLimit = 10000 });
    private readonly object sync = new();
    public bool Blocked(string email)
    {
        lock (sync)
            return failures.Get<int>(email) >= 5;
    }

    public void Failed(string email)
    {
        lock (sync)
        {
            int count = failures.Get<int>(email);
            failures.Set(email, count + 1, new MemoryCacheEntryOptions().SetSize(1).SetAbsoluteExpiration(TimeSpan.FromMinutes(1)));
        }
    }

    public void Clear(string email) => failures.Remove(email);
    public void Dispose() => failures.Dispose();
    public static void Register(IServiceCollection services)
    {
        services.AddSingleton<LoginGuard>();
        services.AddRateLimiter(settings =>
        {
            settings.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            settings.AddPolicy("authentication", ctx => RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions { PermitLimit = 40, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
        });
    }
}
