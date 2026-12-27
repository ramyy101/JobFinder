using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
var secret = config["JWT_KEY"] ?? throw new Exception("Set JWT_KEY");
if (secret.Length < 32)
    throw new Exception("Use a random key of at least 32 characters");
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
builder.Services.AddDbContext<Store>(o => o.UseSqlServer(config.GetConnectionString("Jobs")));
builder.Services.AddAuthentication("Bearer").AddJwtBearer(o => o.TokenValidationParameters = new() { ValidateIssuerSigningKey = true, IssuerSigningKey = key, ValidIssuer = "JobFinder", ValidAudience = "Web", ValidateLifetime = true, ClockSkew = TimeSpan.Zero });
builder.Services.AddAuthorization();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();
LoginGuard.Register(builder.Services);
var app = builder.Build();
app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
var api = app.MapGroup("/api");
var staff = api.MapGroup("").RequireAuthorization(p => p.RequireRole("Company", "Admin"));
api.MapAccounts(key);
api.MapJobs(staff);
api.MapApplications(staff);
app.Run();
