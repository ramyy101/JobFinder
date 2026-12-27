using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using static JobAccess;

internal static class ApplicationsEndpoints
{
    internal static void MapApplications(this RouteGroupBuilder api, RouteGroupBuilder staff)
    {
        api.MapPost("/jobs/{id:int}/apply", async (int id, ClaimsPrincipal user, Store db, Submission? form) =>
        {
            if (!await db.Jobs.AnyAsync(x => x.Id == id))
                return Results.NotFound();
            if (form?.Note?.Length > 1500 || form?.Portfolio?.Length > 300 || (!string.IsNullOrWhiteSpace(form?.Portfolio) && (!Uri.TryCreate(form.Portfolio, UriKind.Absolute, out var url) || url.Scheme != "https" || url.UserInfo != "" || string.IsNullOrWhiteSpace(url.Host))))
                return Results.BadRequest("Use a valid HTTPS portfolio URL and a short introduction.");
            db.Applications.Add(new() { Note = form?.Note, Portfolio = form?.Portfolio, JobId = id, UserId = Id(user) });
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException e)when (Duplicate(e))
            {
                return Results.Conflict("Already applied.");
            }

            return Results.Ok();
        }).RequireAuthorization(p => p.RequireRole("User"));
        api.MapGet("/mine", (ClaimsPrincipal u, Store db) => db.Applications.Where(a => a.UserId == int.Parse(u.FindFirstValue(ClaimTypes.NameIdentifier)!)).Select(a => new { a.Id, a.JobId, a.Job.Title, a.Note, a.Portfolio, a.Status }).ToListAsync()).RequireAuthorization();
        staff.MapGet("/applicants", (ClaimsPrincipal u, Store db) =>
            from a in db.Applications
            join j in Owned(db, u)on a.JobId equals j.Id
            select new { a.Id, a.JobId, j.Title, a.User.Email, a.Note, a.Portfolio, a.Status });
        staff.MapPut("/applications/{id:int}", async (int id, Decision d, ClaimsPrincipal u, Store db) =>
        {
            if (d.Status is not ("Accepted" or "Rejected" or "Pending"))
                return Results.BadRequest("Invalid status.");
            var ids = Owned(db, u).Select(j => j.Id);
            var a = await db.Applications.SingleOrDefaultAsync(x => x.Id == id && ids.Contains(x.JobId));
            if (a == null)
                return Results.NotFound();
            a.Status = d.Status;
            await db.SaveChangesAsync();
            return Results.Ok();
        });
    }
}
