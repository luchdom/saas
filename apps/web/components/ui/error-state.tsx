import { Alert, Button, Stack } from '@mui/material';

export function ErrorState({
  message,
  actionLabel,
  actionHref,
  onAction
}: Readonly<{ message: string; actionLabel?: string; actionHref?: string; onAction?: () => void }>) {
  return (
    <Stack spacing={1.5}>
      <Alert severity="error">{message}</Alert>
      {actionLabel && (actionHref || onAction) ? (
        <Button href={actionHref} onClick={onAction} variant="outlined">
          {actionLabel}
        </Button>
      ) : null}
    </Stack>
  );
}
