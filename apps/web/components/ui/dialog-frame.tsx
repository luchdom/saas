'use client';

import { Dialog, DialogActions, DialogContent, DialogTitle, IconButton } from '@mui/material';

export function DialogFrame({
  open,
  title,
  children,
  actions,
  onClose,
  compact = false,
  stackActions = false,
  closeDisabled = false,
  closeLabel = 'Close dialog',
  narrowActionOrder = 'reverse'
}: Readonly<{
  open: boolean;
  title: string;
  children: React.ReactNode;
  actions?: React.ReactNode;
  onClose: () => void;
  compact?: boolean;
  stackActions?: boolean;
  closeDisabled?: boolean;
  closeLabel?: string;
  narrowActionOrder?: 'source' | 'reverse';
}>) {
  return (
    <Dialog
      open={open}
      onClose={onClose}
      fullWidth
      maxWidth={compact ? false : 'sm'}
      slotProps={compact ? { paper: { sx: { width: { xs: 'calc(100vw - 32px)', sm: 480 }, maxWidth: 480, maxHeight: 'calc(100vh - 48px)', m: { xs: 2, sm: 3 }, borderRadius: 'var(--aura-radius-large)' } } } : undefined}>
      <DialogTitle sx={{ pr: 7 }}>{title}</DialogTitle>
      <IconButton
        aria-label={closeLabel}
        disabled={closeDisabled}
        onClick={onClose}
        sx={{ position: 'absolute', right: 12, top: 12 }}>
        <span aria-hidden="true">×</span>
      </IconButton>
      <DialogContent>{children}</DialogContent>
      {actions ? <DialogActions sx={stackActions ? { p: 2, gap: 1, '& .MuiButton-root': { minHeight: 52 }, '@media (max-width: 360px)': { flexDirection: narrowActionOrder === 'source' ? 'column' : 'column-reverse', alignItems: 'stretch', '& .MuiButton-root': { width: '100%', m: 0 } } } : undefined}>{actions}</DialogActions> : null}
    </Dialog>
  );
}
