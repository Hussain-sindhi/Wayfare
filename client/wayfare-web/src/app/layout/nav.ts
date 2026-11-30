import { Access, Roles } from '../core/roles';

export interface NavItem {
  label: string;
  icon: string;
  route: string;
  roles?: readonly string[];   // omitted = everyone who is signed in
}

export const NAV_ITEMS: readonly NavItem[] = [
  { label: 'Dashboard', icon: 'space_dashboard', route: '/dashboard' },
  { label: 'My trips', icon: 'luggage', route: '/travel-requests' },
  { label: 'Team trips', icon: 'groups', route: '/team', roles: Access.team },
  { label: 'Approvals', icon: 'task_alt', route: '/approvals', roles: Access.approvals },
  { label: 'Expenses', icon: 'receipt_long', route: '/expenses' },
  { label: 'Finance', icon: 'payments', route: '/finance', roles: Access.finance },
  { label: 'Travel desk', icon: 'travel_explore', route: '/travel-desk', roles: Access.travelDesk },
  { label: 'Support', icon: 'support_agent', route: '/support' },
  { label: 'Reports', icon: 'insights', route: '/reports', roles: Access.reports },
  { label: 'Admin', icon: 'admin_panel_settings', route: '/admin', roles: Access.admin },
];

export { Roles };