using System.Text.Json.Serialization;

namespace SchoolManagementSystem.Api.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AttendanceStatus
{
    Present,
    Absent,
    Late,
    Excused
}