record Registration(string Email, string Password, string ConfirmPassword, string Role);
record Credentials(string Email, string Password);
record Decision(string Status);
record Submission(string? Note = null, string? Portfolio = null);
record JobInput(string Title, string Description, string? Company = null, string? Location = null, string? Mode = null, string? Level = null, string? Employment = null, string? Salary = null, string? Skills = null, string? Requirements = null)
{
    public bool Valid() => !string.IsNullOrWhiteSpace(Title) && Title.Length <= 150 && !string.IsNullOrWhiteSpace(Description) && Description.Length <= 5000 && (Company?.Length ?? 0) <= 100 && (Location?.Length ?? 0) <= 100 && (Mode?.Length ?? 0) <= 30 && (Level?.Length ?? 0) <= 40 && (Employment?.Length ?? 0) <= 40 && (Salary?.Length ?? 0) <= 80 && (Skills?.Length ?? 0) <= 300 && (Requirements?.Length ?? 0) <= 2000;
    public void CopyDetails(Job j)
    {
        if (Company != null)
            j.Company = Company.Trim();
        if (Location != null)
            j.Location = Location.Trim();
        if (Mode != null)
            j.Mode = Mode.Trim();
        if (Level != null)
            j.Level = Level.Trim();
        if (Employment != null)
            j.Employment = Employment.Trim();
        if (Salary != null)
            j.Salary = Salary.Trim();
        if (Skills != null)
            j.Skills = Skills.Trim();
        if (Requirements != null)
            j.Requirements = Requirements.Trim();
    }
}
