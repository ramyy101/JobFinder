using Microsoft.EntityFrameworkCore;

[Index(nameof(Email), IsUnique = true)]
class Account
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string Hash { get; set; } = "";
    public string Role { get; set; } = "User";
}

class Job
{
    public string? Company { get; set; }
    public string? Location { get; set; }
    public string? Mode { get; set; }
    public string? Level { get; set; }
    public string? Employment { get; set; }
    public string? Salary { get; set; }
    public string? Skills { get; set; }
    public string? Requirements { get; set; }
    public int Id { get; set; }
    public int OwnerId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
}

[Index(nameof(JobId), nameof(UserId), IsUnique = true)]
class Application
{
    public string? Note { get; set; }
    public string? Portfolio { get; set; }
    public int Id { get; set; }
    public int JobId { get; set; }
    public Job Job { get; set; } = null !;
    public int UserId { get; set; }
    public Account User { get; set; } = null !;
    public string Status { get; set; } = "Pending";
}

class Store(DbContextOptions<Store> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<Application> Applications => Set<Application>();
}
