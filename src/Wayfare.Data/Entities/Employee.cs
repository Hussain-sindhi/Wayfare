using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;

namespace Wayfare.Data.Entities
{
    public class Employee : AuditableEntity
    {
        [MaxLength(30)] public string EmployeeCode { get; set; } = string.Empty;
        [MaxLength(150)] public string FullName { get; set; } = string.Empty;
        [MaxLength(256)] public string Email { get; set; } = string.Empty;
        [MaxLength(20)] public string Grade { get; set; } = string.Empty;
        public int DepartmentId { get; set; }
        public int? ManagerId { get; set; }
        [MaxLength(450)] public string IdentityUserId { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;

        public Department? Department { get; set; }
        public Employee? Manager { get; set; }
        public ICollection<Employee> DirectReports { get; set; } = new List<Employee>();
    }
}
