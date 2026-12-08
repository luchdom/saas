import { Box, Typography } from '@mui/material';
import { notFound } from 'next/navigation';
import { ThemeModeToggle } from '../../components/theme-mode-toggle';
import { CatalogExamples } from './catalog-examples';
import { SaleExamples } from './sale-examples';
import { PeopleExamples } from './people-examples';

export default function DesignSystemPage() {
  if (process.env.NODE_ENV !== 'development') notFound();
  return (
    <Box component="main" sx={{ width: 'min(960px, 100%)', mx: 'auto', p: { xs: 2, sm: 4 } }}>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', gap: 2 }}>
        <Typography variant="h1" component="h1">Aura POS design system</Typography>
        <ThemeModeToggle/>
      </Box>
      <Typography variant="h2" component="h2" sx={{ mt: 4, mb: 2 }}>Catalog</Typography>
      <CatalogExamples/>
      <Typography variant="h2" component="h2" sx={{ mt: 4, mb: 2 }}>Clients and staff</Typography>
      <PeopleExamples/>
      <Typography variant="h2" component="h2" sx={{ mt: 4, mb: 2 }}>Current Sale</Typography>
      <SaleExamples />
    </Box>
  );
}
