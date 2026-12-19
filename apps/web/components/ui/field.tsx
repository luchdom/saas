import { TextField } from '@mui/material';
import styles from './field.module.css';

export function Field({
  label,
  hint,
  helperText,
  stacked = false,
  className,
  ...props
}: Readonly<React.ComponentProps<typeof TextField> & { hint?: string; stacked?: boolean }>) {
  return <TextField label={label} helperText={helperText ?? hint}
    className={stacked ? [styles.stacked, className].filter(Boolean).join(' ') : className} {...props} />;
}
