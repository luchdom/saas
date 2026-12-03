import { TextField } from '@mui/material';

export function Field({
  label,
  hint,
  helperText,
  ...props
}: Readonly<React.ComponentProps<typeof TextField> & { hint?: string }>) {
  return <TextField label={label} helperText={helperText ?? hint} {...props} />;
}
