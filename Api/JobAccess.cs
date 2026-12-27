using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

internal static class JobAccess
{
    internal static int Id(ClaimsPrincipal u) => int.Parse(u.FindFirstValue(ClaimTypes.NameIdentifier)!);
    internal static IQueryable<Job> Owned(Store db, ClaimsPrincipal u) => u.IsInRole("Admin") ? db.Jobs : db.Jobs.Where(x => x.OwnerId == int.Parse(u.FindFirstValue(ClaimTypes.NameIdentifier)!));
    internal static bool Duplicate(DbUpdateException e) => e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 };
}
