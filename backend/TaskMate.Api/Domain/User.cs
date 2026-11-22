namespace TaskMate.Api.Domain;

public sealed class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
    public ICollection<Course> Courses { get; set; } = new List<Course>();
    public ICollection<WeeklyScheduleItem> WeeklySchedules { get; set; } = new List<WeeklyScheduleItem>();
    public ICollection<WeeklyGoal> WeeklyGoals { get; set; } = new List<WeeklyGoal>();
}
