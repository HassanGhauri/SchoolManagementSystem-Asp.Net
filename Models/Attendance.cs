namespace SchoolManagementSystem.Api.Models;

public class Attendance
{
    public int Id { get; set; }

    public int ClassId { get; set; }
    public Class Class { get; set; } = null!;

    public int StudentId { get; set; }
    public User Student { get; set; } = null!;

    public DateOnly AttendanceDate { get; set; }
    public AttendanceStatus Status { get; set; }
    public string? Note { get; set; }

    public int MarkedByUserId { get; set; }
    public DateTimeOffset MarkedAt { get; set; }
}