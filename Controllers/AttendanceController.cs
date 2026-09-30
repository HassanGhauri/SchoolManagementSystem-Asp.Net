using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using SchoolManagementSystem.Api.Data;
using SchoolManagementSystem.Api.DTOs;
using SchoolManagementSystem.Api.Models;

namespace SchoolManagementSystem.Api.Controllers;

[ApiController]
[Route("sms")]
[Authorize]
public class AttendanceController : ControllerBase
{
    private readonly AppDbContext _context;

    public AttendanceController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("class/{classId:int}/attendance")]
    public async Task<IActionResult> GetClassAttendance(
        int classId,
        [FromQuery] DateOnly date)
    {
        var classData = await _context.Classes
            .AsNoTracking()
            .Include(classItem => classItem.Students)
                .ThenInclude(classStudent => classStudent.Student)
            .FirstOrDefaultAsync(classItem => classItem.Id == classId);

        if (classData == null)
            return NotFound("Class not found");

        if (!CanMarkAttendance(classData))
            return Forbid();

        var records = await _context.Attendances
            .AsNoTracking()
            .Where(record => record.ClassId == classId && record.AttendanceDate == date)
            .ToDictionaryAsync(record => record.StudentId);

        var students = classData.Students
            .Where(classStudent => IsStudent(classStudent.Student.Role))
            .OrderBy(classStudent => classStudent.Student.FirstName)
            .ThenBy(classStudent => classStudent.Student.LastName)
            .Select(classStudent =>
            {
                records.TryGetValue(classStudent.StudentId, out var record);
                return new ClassAttendanceStudentResponse(
                    classStudent.StudentId,
                    $"{classStudent.Student.FirstName} {classStudent.Student.LastName}",
                    record?.Status,
                    record?.Note,
                    record != null);
            })
            .ToList();

        return Ok(new ClassAttendanceResponse(classId, classData.ClassName, date, students));
    }

    [HttpPut("class/{classId:int}/attendance")]
    public async Task<IActionResult> SaveClassAttendance(
        int classId,
        [FromBody] SaveClassAttendanceRequest request)
    {
        var classData = await _context.Classes
            .AsNoTracking()
            .FirstOrDefaultAsync(classItem => classItem.Id == classId);

        if (classData == null)
            return NotFound("Class not found");

        if (!CanMarkAttendance(classData))
            return Forbid();

        if (request.Records == null)
            return BadRequest("Attendance records are required");

        var enrolledStudentIds = await _context.ClassStudents
            .Where(classStudent =>
                classStudent.ClassId == classId &&
                classStudent.Student.Role.ToLower() == "student")
            .Select(classStudent => classStudent.StudentId)
            .ToListAsync();

        var submittedStudentIds = request.Records
            .Select(record => record.StudentId)
            .ToList();

        if (submittedStudentIds.Count != submittedStudentIds.Distinct().Count() ||
            submittedStudentIds.Count != enrolledStudentIds.Count ||
            !enrolledStudentIds.ToHashSet().SetEquals(submittedStudentIds))
        {
            return BadRequest("Attendance must include each enrolled student exactly once");
        }

        if (request.Records.Any(record => !Enum.IsDefined(record.Status)))
            return BadRequest("An attendance status is invalid");

        var markedByUserId = CurrentUserId;
        if (markedByUserId == null)
            return Unauthorized();

        var existingRecords = await _context.Attendances
            .Where(record => record.ClassId == classId && record.AttendanceDate == request.Date)
            .ToDictionaryAsync(record => record.StudentId);

        var changedExistingRecord = request.Records.Any(submittedRecord =>
            existingRecords.TryGetValue(submittedRecord.StudentId, out var existingRecord) &&
            existingRecord.Status != submittedRecord.Status);

        if (changedExistingRecord)
            return Conflict("Attendance is already marked for this student on this date");

        foreach (var submittedRecord in request.Records)
        {
            if (existingRecords.ContainsKey(submittedRecord.StudentId))
                continue;

            _context.Attendances.Add(new Attendance
            {
                ClassId = classId,
                StudentId = submittedRecord.StudentId,
                AttendanceDate = request.Date,
                Status = submittedRecord.Status,
                Note = submittedRecord.Note?.Trim(),
                MarkedByUserId = markedByUserId.Value,
                MarkedAt = DateTimeOffset.UtcNow
            });
        }

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("student/{studentId:int}/attendance")]
    public async Task<IActionResult> GetStudentAttendance(
        int studentId,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to)
    {
        if (from.HasValue && to.HasValue && from.Value > to.Value)
            return BadRequest("The start date must not be after the end date");

        var studentExists = await _context.Users
            .AnyAsync(user => user.Id == studentId && user.Role.ToLower() == "student");

        if (!studentExists)
            return NotFound("Student not found");

        var currentUserId = CurrentUserId;
        var isPrincipal = HasRole("Principal");
        var isTeacher = HasRole("Teacher");
        var isStudent = HasRole("Student");

        if (!isPrincipal && !isTeacher && !isStudent)
            return Forbid();

        if (isStudent && !isPrincipal && currentUserId != studentId)
            return Forbid();

        var query = _context.Attendances
            .AsNoTracking()
            .Where(record => record.StudentId == studentId);

        if (isTeacher && !isPrincipal)
        {
            if (currentUserId == null)
                return Unauthorized();

            query = query.Where(record => record.Class.ClassTeacherId == currentUserId.Value);
        }

        if (from.HasValue)
            query = query.Where(record => record.AttendanceDate >= from.Value);

        if (to.HasValue)
            query = query.Where(record => record.AttendanceDate <= to.Value);

        var history = await query
            .OrderByDescending(record => record.AttendanceDate)
            .ThenBy(record => record.Class.ClassName)
            .Select(record => new StudentAttendanceResponse(
                record.AttendanceDate,
                record.ClassId,
                record.Class.ClassName,
                record.Status,
                record.Note))
            .ToListAsync();

        return Ok(history);
    }

    private bool CanMarkAttendance(Class classData)
    {
        if (HasRole("Principal"))
            return true;

        return HasRole("Teacher") &&
            CurrentUserId.HasValue &&
            classData.ClassTeacherId == CurrentUserId.Value;
    }

    private bool HasRole(string role) => User.Claims
        .Where(claim => claim.Type == ClaimTypes.Role || claim.Type == "role")
        .Any(claim => string.Equals(claim.Value, role, StringComparison.OrdinalIgnoreCase));

    private int? CurrentUserId =>
        int.TryParse(User.FindFirst("id")?.Value, out var userId) ? userId : null;

    private static bool IsStudent(string role) =>
        string.Equals(role, "student", StringComparison.OrdinalIgnoreCase);
}