import { Alert } from '@mui/material';

export function NoticeBanner({
  severity = 'info',
  role = 'alert',
  ariaLive,
  children
}: Readonly<{
  severity?: 'success' | 'info' | 'warning' | 'error';
  role?: 'alert' | 'status';
  ariaLive?: 'polite' | 'assertive';
  children: React.ReactNode;
}>) {
  return <Alert severity={severity} role={role} aria-live={ariaLive}>{children}</Alert>;
}
