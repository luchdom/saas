import { Paper, Stack, Typography } from '@mui/material';
import type { SxProps, Theme } from '@mui/material/styles';

interface PanelProps {
  children: React.ReactNode;
  title?: string;
  description?: string;
  sx?: SxProps<Theme>;
}

export function Panel({ children, title, description, sx }: PanelProps) {
  return (
    <Paper sx={{ p: { xs: 2.5, md: 3 }, height: '100%', ...sx }}>
      <Stack spacing={2}>
        {title ? (
          <Stack spacing={0.5}>
            <Typography variant="h6">{title}</Typography>
            {description ? <Typography color="text.secondary">{description}</Typography> : null}
          </Stack>
        ) : null}
        {children}
      </Stack>
    </Paper>
  );
}
