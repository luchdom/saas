import type { SVGProps } from "react";

export type PosIconProps = SVGProps<SVGSVGElement>;

function PosIcon({ children, ...props }: PosIconProps) {
  return (
    <svg
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth={2}
      width="1em"
      height="1em"
      aria-hidden="true"
      focusable="false"
      {...props}
    >
      {children}
    </svg>
  );
}

function makePathIcon(path: string, rounded = false, joined = rounded) {
  return (props: PosIconProps) => <PosIcon strokeLinecap={rounded ? "round" : undefined} strokeLinejoin={joined ? "round" : undefined} {...props}><path d={path} /></PosIcon>;
}

export function SellIcon(props: PosIconProps) {
  return (
    <PosIcon strokeLinecap="round" strokeLinejoin="round" {...props}>
      <rect x="3" y="3" width="7" height="7" rx="1.5" />
      <rect x="14" y="3" width="7" height="7" rx="1.5" />
      <rect x="3" y="14" width="7" height="7" rx="1.5" />
      <rect x="14" y="14" width="7" height="7" rx="1.5" />
    </PosIcon>
  );
}
export function ScheduleIcon(props: PosIconProps) {
  return (
    <PosIcon strokeLinecap="round" strokeLinejoin="round" {...props}>
      <rect x="3" y="4" width="18" height="18" rx="2" />
      <path d="M16 2v4M8 2v4M3 10h18" />
    </PosIcon>
  );
}
export function ClientsIcon(props: PosIconProps) {
  return (
    <PosIcon strokeLinecap="round" strokeLinejoin="round" {...props}>
      <path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2M23 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75" />
      <circle cx="9" cy="7" r="4" />
    </PosIcon>
  );
}
export function StaffIcon(props: PosIconProps) {
  return (
    <PosIcon strokeLinecap="round" strokeLinejoin="round" {...props}>
      <path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2" />
      <circle cx="9" cy="7" r="4" />
      <path d="M19 8v6M22 11h-6" />
    </PosIcon>
  );
}
export function CatalogIcon(props: PosIconProps) {
  return (
    <PosIcon strokeLinecap="round" strokeLinejoin="round" {...props}>
      <path d="m20.59 13.41-7.17 7.17a2 2 0 0 1-2.83 0L2 12V2h10l8.59 8.59a2 2 0 0 1 0 2.82Z" />
      <path d="M7 7h.01" />
    </PosIcon>
  );
}
export const ReportsIcon = makePathIcon("M18 20V10M12 20V4M6 20v-6", true, false);
export const ThemeIcon = makePathIcon("M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79Z", true);
export function BackIcon(props: PosIconProps) {
  return <PosIcon strokeLinecap="round" strokeLinejoin="round" {...props}><path d="M19 12H5M12 19l-7-7 7-7" /></PosIcon>;
}
export function CheckIcon(props: PosIconProps) {
  return <PosIcon strokeLinecap="round" strokeLinejoin="round" {...props}><path d="m20 6-11 11-5-5" /></PosIcon>;
}
export const BarcodeIcon = makePathIcon("M3 5v14M8 5v14M12 5v14M17 5v14M21 5v14", true, false);
export const TrashIcon = makePathIcon("M3 6h18M8 6V4h8v2M5 6l1 14h12l1-14M10 9v7m4-7v7", true);
export const ParkedSaleIcon = makePathIcon("M6 2v6a6 6 0 0 0 12 0V2M6 2h12M12 14v8", true);
export function RegisterIcon(props: PosIconProps) {
  return (
    <PosIcon strokeLinecap="round" strokeLinejoin="round" {...props}>
      <rect x="2" y="7" width="20" height="14" rx="2" />
      <path d="M16 21V5a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16" />
    </PosIcon>
  );
}
export const MenuIcon = makePathIcon("M4 6h16M4 12h16M4 18h16", true, false);
export const CloseIcon = makePathIcon("m6 6 12 12M18 6 6 18", true, false);
export function ChevronDownIcon(props: PosIconProps) {
  return <PosIcon strokeLinecap="round" strokeLinejoin="round" {...props}><polyline points="6 9 12 15 18 9" /></PosIcon>;
}
export function ProfileIcon(props: PosIconProps) {
  return <PosIcon strokeLinecap="round" strokeLinejoin="round" {...props}><path d="M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2" /><circle cx="12" cy="7" r="4" /></PosIcon>;
}
export function LogoutIcon(props: PosIconProps) {
  return <PosIcon strokeLinecap="round" strokeLinejoin="round" {...props}><path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4" /><polyline points="16 17 21 12 16 7" /><path d="M21 12H9" /></PosIcon>;
}
export function BellIcon(props: PosIconProps) {
  return <PosIcon strokeLinecap="round" strokeLinejoin="round" {...props}><path d="M18 8a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9M10 21h4" /></PosIcon>;
}
export const AddIcon = makePathIcon("M12 5v14M5 12h14", true, false);
export const RemoveIcon = makePathIcon("M5 12h14", true, false);
export const ListIcon = makePathIcon("M8 6h13M8 12h13M8 18h13M3 6h.01M3 12h.01M3 18h.01", true);
export function SearchIcon(props: PosIconProps) {
  return <PosIcon strokeLinecap="round" {...props}><circle cx="11" cy="11" r="8" /><path d="m21 21-4.35-4.35" /></PosIcon>;
}
export const ShoppingBagIcon = makePathIcon("M3 6v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2V6l-3-4H6L3 6Zm0 0h18m-5 4a4 4 0 0 1-8 0", true);
