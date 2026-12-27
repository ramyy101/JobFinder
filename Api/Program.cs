using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.ComponentModel.DataAnnotations;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
var secret = config["JWT_KEY"] ?? throw new Exception("Set JWT_KEY");
if (secret.Length < 32) throw new Exception("Use a random key of at least 32 characters");
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
builder.Services.AddDbContext<Store>(o => o.UseSqlServer(config.GetConnectionString("Jobs")));
builder.Services.AddAuthentication("Bearer").AddJwtBearer(o => o.TokenValidationParameters = new()
{
    ValidateIssuerSigningKey = true,
    IssuerSigningKey = key,
    ValidIssuer = "JobFinder",
    ValidAudience = "Web",
    ValidateLifetime = true,
    ClockSkew = TimeSpan.Zero
});
builder.Services.AddAuthorization();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();
var app = builder.Build();
app.UseExceptionHandler();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseAuthentication();
app.UseAuthorization();
if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
var api = app.MapGroup("/api");
var hasher = new PasswordHasher<Account>();
api.MapPost("/register", async (Registration r, Store db) =>
{
    if (r.Email is null || !new EmailAddressAttribute().IsValid(r.Email) || r.Email.Length > 200 ||
       r.Password is not { Length: >= 8 and <= 128 } || r.Password != r.ConfirmPassword || r.Role is not ("User" or "Company"))
        return Results.BadRequest("Check email, role and matching passwords (8–128 characters).");
    var a = new Account { Email = r.Email.Trim().ToLowerInvariant(), Role = r.Role };
    a.Hash = hasher.HashPassword(a, r.Password);
    db.Accounts.Add(a);
    try { await db.SaveChangesAsync(); } catch (DbUpdateException e) when (Duplicate(e)) { return Results.Conflict("Email already registered."); }
    return Results.Ok();
});
api.MapPost("/login", async (Credentials r, Store db) =>
{
    if (string.IsNullOrWhiteSpace(r.Email) || r.Email.Length > 200 || r.Password is not { Length: >= 8 and <= 128 }) return Results.Unauthorized();
    var a = await db.Accounts.SingleOrDefaultAsync(x => x.Email == r.Email.Trim().ToLowerInvariant());
    if (a == null || hasher.VerifyHashedPassword(a, a.Hash, r.Password) == PasswordVerificationResult.Failed) return Results.Unauthorized();
    var token = new JwtSecurityToken("JobFinder", "Web", new[] { new Claim(ClaimTypes.NameIdentifier, a.Id.ToString()), new Claim(ClaimTypes.Role, a.Role) }, expires: DateTime.UtcNow.AddHours(1), signingCredentials: new(key, SecurityAlgorithms.HmacSha256));
    return Results.Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token), a.Role });
});
api.MapGet("/jobs", (Store db) => db.Jobs.OrderByDescending(j => j.Id).ToListAsync());
api.MapGet("/jobs/{id:int}", async (int id, Store db) => await db.Jobs.FindAsync(id) is Job j ? Results.Ok(j) : Results.NotFound());
var staff = api.MapGroup("").RequireAuthorization(p => p.RequireRole("Company", "Admin"));
staff.MapGet("/owned", (ClaimsPrincipal user, Store db) => Owned(db,user).OrderByDescending(j=>j.Id).ToListAsync());
staff.MapPost("/jobs", async (JobInput input, ClaimsPrincipal user, Store db) =>
{
    if (!input.Valid()) return Results.BadRequest("Enter title and description.");
    var job = new Job { OwnerId = Id(user), Title = input.Title, Description = input.Description };
    input.CopyDetails(job); db.Jobs.Add(job); await db.SaveChangesAsync(); return Results.Created($"/api/jobs/{job.Id}", job);
});
staff.MapPut("/jobs/{id:int}", async (int id, JobInput input, ClaimsPrincipal user, Store db) =>
{
    var job = await Owned(db, user).SingleOrDefaultAsync(x => x.Id == id);
    if (job == null) return Results.NotFound();
    if (!input.Valid()) return Results.BadRequest("Invalid job.");
    input.CopyDetails(job); job.Title = input.Title; job.Description = input.Description; await db.SaveChangesAsync(); return Results.Ok(job);
});
staff.MapDelete("/jobs/{id:int}", async (int id, ClaimsPrincipal user, Store db) =>
    await Owned(db, user).Where(x => x.Id == id).ExecuteDeleteAsync() == 1 ? Results.NoContent() : Results.NotFound());
api.MapPost("/jobs/{id:int}/apply", async (int id, ClaimsPrincipal user, Store db, Submission? form) =>
{
    if (!await db.Jobs.AnyAsync(x => x.Id == id)) return Results.NotFound();
    if (form?.Note?.Length > 1500 || form?.Portfolio?.Length > 300 ||
        (!string.IsNullOrWhiteSpace(form?.Portfolio) && (!Uri.TryCreate(form.Portfolio,UriKind.Absolute,out var url) || url.Scheme!="https" || url.UserInfo!="")))
        return Results.BadRequest("Use a valid HTTPS portfolio URL and a short introduction.");
    db.Applications.Add(new() { Note=form?.Note, Portfolio=form?.Portfolio, JobId = id, UserId = Id(user) });
    try { await db.SaveChangesAsync(); } catch (DbUpdateException e) when (Duplicate(e)) { return Results.Conflict("Already applied."); }
    return Results.Ok();
}).RequireAuthorization(p => p.RequireRole("User"));
api.MapGet("/mine", (ClaimsPrincipal u, Store db) => db.Applications.Where(a => a.UserId == int.Parse(u.FindFirstValue(ClaimTypes.NameIdentifier)!)).Select(a => new { a.Id, a.JobId, a.Job.Title, a.Note, a.Portfolio, a.Status }).ToListAsync()).RequireAuthorization();
staff.MapGet("/applicants", (ClaimsPrincipal u, Store db) => from a in db.Applications join j in Owned(db, u) on a.JobId equals j.Id select new { a.Id, a.JobId, j.Title, a.User.Email, a.Note, a.Portfolio, a.Status });
staff.MapPut("/applications/{id:int}", async (int id, Decision d, ClaimsPrincipal u, Store db) =>
{
    if (d.Status is not ("Accepted" or "Rejected" or "Pending")) return Results.BadRequest("Invalid status.");
    var ids = Owned(db, u).Select(j => j.Id);
    var a = await db.Applications.SingleOrDefaultAsync(x => x.Id == id && ids.Contains(x.JobId));
    if (a == null) return Results.NotFound();
    a.Status = d.Status; await db.SaveChangesAsync(); return Results.Ok();
});
app.Run();

static int Id(ClaimsPrincipal u) => int.Parse(u.FindFirstValue(ClaimTypes.NameIdentifier)!);
static IQueryable<Job> Owned(Store db, ClaimsPrincipal u) => u.IsInRole("Admin") ? db.Jobs : db.Jobs.Where(x => x.OwnerId == int.Parse(u.FindFirstValue(ClaimTypes.NameIdentifier)!));
static bool Duplicate(DbUpdateException e) => e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 };
record Registration(string Email, string Password, string ConfirmPassword, string Role);
record Credentials(string Email, string Password);
record Decision(string Status);
record Submission(string? Note = null, string? Portfolio = null);
record JobInput(string Title, string Description, string? Company = null, string? Location = null, string? Mode = null, string? Level = null, string? Employment = null, string? Salary = null, string? Skills = null, string? Requirements = null)
{
    public bool Valid() => !string.IsNullOrWhiteSpace(Title) && Title.Length <= 150 && !string.IsNullOrWhiteSpace(Description) && Description.Length <= 5000 && (Company?.Length ?? 0) <= 100 && (Location?.Length ?? 0) <= 100 && (Mode?.Length ?? 0) <= 30 && (Level?.Length ?? 0) <= 40 && (Employment?.Length ?? 0) <= 40 && (Salary?.Length ?? 0) <= 80 && (Skills?.Length ?? 0) <= 300 && (Requirements?.Length ?? 0) <= 2000;
    public void CopyDetails(Job j) {
        if (Company != null) j.Company = Company.Trim();
        if (Location != null) j.Location = Location.Trim();
        if (Mode != null) j.Mode = Mode.Trim();
        if (Level != null) j.Level = Level.Trim();
        if (Employment != null) j.Employment = Employment.Trim();
        if (Salary != null) j.Salary = Salary.Trim();
        if (Skills != null) j.Skills = Skills.Trim();
        if (Requirements != null) j.Requirements = Requirements.Trim();
    }
}
[Index(nameof(Email), IsUnique = true)]
class Account { public int Id { get; set; } public string Email { get; set; } = ""; public string Hash { get; set; } = ""; public string Role { get; set; } = "User"; }
class Job {
    public string? Company { get; set; }
    public string? Location { get; set; }
    public string? Mode { get; set; }
    public string? Level { get; set; }
    public string? Employment { get; set; }
    public string? Salary { get; set; }
    public string? Skills { get; set; }
    public string? Requirements { get; set; }
     public int Id { get; set; } public int OwnerId { get; set; } public string Title { get; set; } = ""; public string Description { get; set; } = ""; }
[Index(nameof(JobId), nameof(UserId), IsUnique = true)]
class Application {
    public string? Note { get; set; }
    public string? Portfolio { get; set; }
     public int Id { get; set; } public int JobId { get; set; } public Job Job { get; set; } = null!; public int UserId { get; set; } public Account User { get; set; } = null!; public string Status { get; set; } = "Pending"; }
class Store(DbContextOptions<Store> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>(); public DbSet<Job> Jobs => Set<Job>(); public DbSet<Application> Applications => Set<Application>();
}
