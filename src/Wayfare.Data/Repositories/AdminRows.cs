using System;
using System.Collections.Generic;
using System.Text;

namespace Wayfare.Data.Repositories
{
    // Read model for the Admin users screen, including the person's Identity roles.
    public class UserRow
    {
        public int Id { get; set; }
        public string EmployeeCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Grade { get; set; } = string.Empty;
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int? ManagerId { get; set; }
        public string? ManagerName { get; set; }
        public bool IsActive { get; set; }
        public string IdentityUserId { get; set; } = string.Empty;
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
        public List<string> Roles { get; set; } = new();
    }
}
