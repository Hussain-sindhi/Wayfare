using System;
using System.Collections.Generic;
using System.Text;

namespace Wayfare.Business.Constants
{
    public static class Roles
    {
        public const string Employee = "Employee";
        public const string Manager = "Manager";
        public const string DepartmentHead = "DepartmentHead";
        public const string Finance = "Finance";
        public const string TravelDesk = "TravelDesk";
        public const string Executive = "Executive";
        public const string Admin = "Admin";

        public static readonly string[] All =
            { Employee, Manager, DepartmentHead, Finance, TravelDesk, Executive, Admin };
    }
}
