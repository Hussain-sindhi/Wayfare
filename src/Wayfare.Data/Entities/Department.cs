using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;

namespace Wayfare.Data.Entities
{
    public class Department : AuditableEntity
    {
        [MaxLength(100)] public string Name { get; set; } = string.Empty;
        [MaxLength(30)] public string CostCenter { get; set; } = string.Empty;
        public int? HeadEmployeeId { get; set; }
        public decimal AnnualTravelBudget { get; set; }

        public Employee? HeadEmployee { get; set; }
        public ICollection<Employee> Employees { get; set; } = new List<Employee>();
    }
}
