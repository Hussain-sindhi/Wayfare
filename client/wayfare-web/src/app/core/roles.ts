// Mirrors Wayfare.Business/Constants/Roles.cs
export const Roles = {
  Employee: 'Employee',
  Manager: 'Manager',
  Finance: 'Finance',
  Admin: 'Admin',
} as const;

// One table decides both what the sidebar shows and what the route guards allow.
export const Access = {
  team: [Roles.Manager, Roles.Admin],
  approvals: [Roles.Manager, Roles.Admin],
  finance: [Roles.Finance],
  travelDesk: [Roles.Admin],
  reports: [Roles.Finance, Roles.Admin],
  admin: [Roles.Admin],
} as const;
