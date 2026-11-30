// Mirrors Wayfare.Business/Constants/Roles.cs
export const Roles = {
  Employee: 'Employee',
  Manager: 'Manager',
  DepartmentHead: 'DepartmentHead',
  Finance: 'Finance',
  TravelDesk: 'TravelDesk',
  Executive: 'Executive',
  Admin: 'Admin',
} as const;

// One table decides both what the sidebar shows and what the route guards allow.
export const Access = {
  team: [Roles.Manager, Roles.DepartmentHead],
  approvals: [Roles.Manager, Roles.DepartmentHead, Roles.Executive],
  finance: [Roles.Finance],
  travelDesk: [Roles.TravelDesk, Roles.Admin],
  reports: [Roles.Finance, Roles.Admin, Roles.DepartmentHead],
  admin: [Roles.Admin],
} as const;