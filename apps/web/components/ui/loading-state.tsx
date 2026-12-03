import { CircularProgress, Stack, Typography } from '@mui/material';

export function LoadingState({
  label
}: Readonly<{ label: string }>) {
  return (
    <Stack role="status" aria-live="polite" spacing={1.5} alignItems="center" justifyContent="center" sx={{ py: 4 }}>
      <CircularProgress size={28} />
      <Typography color="text.secondary">{label}</Typography>
    </Stack>
  );
}
