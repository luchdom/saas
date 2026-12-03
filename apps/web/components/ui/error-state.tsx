import { Alert, Button, Stack } from '@mui/material';

export function ErrorState({
  message,
  actionLabel,
  actionHref
}: Readonly<{ message: string; actionLabel?: string; actionHref?: string }>) {
  return (
    <Stack spacing={1.5}>
      <Alert severity="error">{message}</Alert>
      {actionLabel && actionHref ? (
        <Button href={actionHref} variant="outlined">
          {actionLabel}
        </Button>
      ) : null}
    </Stack>
  );
}
