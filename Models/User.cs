using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SchoolManagementSystem.Api.Models
{
    public class User
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        public int Age { get; set; }

        [Required]
        [EmailAddress]
        [MaxLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Role { get; set; } = string.Empty;

        public ICollection<ClassStudent> StudentClasses { get; set; } = new List<ClassStudent>();

        public ICollection<ClassTeacher> TeachingClasses { get; set; } = new List<ClassTeacher>();

        public ICollection<Attendance> AttendanceRecords { get; set; } = new List<Attendance>();

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    }
}