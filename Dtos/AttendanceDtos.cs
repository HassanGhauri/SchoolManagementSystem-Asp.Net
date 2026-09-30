using System.ComponentModel.DataAnnotations;
using SchoolManagementSystem.Api.Models;

namespace SchoolManagementSystem.Api.DTOs;

/// <summary>A student's attendance state in a class on a particular date.</summary>
public sealed record ClassAttendanceStudentResponse(
    int StudentId,
    string FullName,
    AttendanceStatus? Status,
    string? Note,
    bool IsMarked);

/// <summary>The roster and saved attendance for a class on a selected date.</summary>
public sealed record ClassAttendanceResponse(
    int ClassId,
    string ClassName,
    DateOnly Date,
    IReadOnlyList<ClassAttendanceStudentResponse> Students);

/// <summary>Attendance values to save for one student in a class.</summary>
public sealed record AttendanceEntryRequest
{
    [Range(1, int.MaxValue)]
    public required int StudentId { get; init; }

    public required AttendanceStatus Status { get; init; }

    [MaxLength(500)]
    public string? Note { get; init; }
}

/// <summary>Attendance for every student in a class on one date.</summary>
public sealed record SaveClassAttendanceRequest
{
    public required DateOnly Date { get; init; }

    [Required]
    public required List<AttendanceEntryRequest> Records { get; init; }
}

/// <summary>A student's attendance entry with its class and date.</summary>
public sealed record StudentAttendanceResponse(
    DateOnly Date,
    int ClassId,
    string ClassName,
    AttendanceStatus Status,
    string? Note);