using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using static JobAccess;

internal static class JobsEndpoints
{
    internal static void MapJobs(this RouteGroupBuilder api, RouteGroupBuilder staff)
    {
        api.MapGet("/jobs", (Store db) => db.Jobs.OrderByDescending(j => j.Id).ToListAsync());
        api.MapGet("/jobs/{id:int}", async (int id, Store db) => await db.Jobs.FindAsync(id)is Job j ? Results.Ok(j) : Results.NotFound());
        staff.MapGet("/owned", (ClaimsPrincipal user, Store db) => Owned(db, user).OrderByDescending(j => j.Id).ToListAsync());
        staff.MapPost("/jobs", async (JobInput input, ClaimsPrincipal user, Store db) =>
        {
            if (!input.Valid())
                return Results.BadRequest("Enter title and description.");
            var job = new Job
            {
                OwnerId = Id(user),
                Title = input.Title,
                Description = input.Description
            };
            input.CopyDetails(job);
            db.Jobs.Add(job);
            await db.SaveChangesAsync();
            return Results.Created($"/api/jobs/{job.Id}", job);
        });
        staff.MapPut("/jobs/{id:int}", async (int id, JobInput input, ClaimsPrincipal user, Store db) =>
        {
            var job = await Owned(db, user).SingleOrDefaultAsync(x => x.Id == id);
            if (job == null)
                return Results.NotFound();
            if (!input.Valid())
                return Results.BadRequest("Invalid job.");
            input.CopyDetails(job);
            job.Title = input.Title;
            job.Description = input.Description;
            await db.SaveChangesAsync();
            return Results.Ok(job);
        });
        staff.MapDelete("/jobs/{id:int}", async (int id, ClaimsPrincipal user, Store db) => await Owned(db, user).Where(x => x.Id == id).ExecuteDeleteAsync() == 1 ? Results.NoContent() : Results.NotFound());
    }
}
