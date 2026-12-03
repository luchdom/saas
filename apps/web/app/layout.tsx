import type { Metadata } from 'next';
import { cookies } from 'next/headers';
import { AppRouterCacheProvider } from '@mui/material-nextjs/v15-appRouter';
import { Box } from '@mui/material';
import { Inter } from 'next/font/google';
import { AnalyticsBoundary } from '../components/analytics-boundary';
import { ThemeModeProvider } from '../components/theme-mode-provider';
import { isDemoModeEnabled } from '../lib/session';
import './globals.css';

const inter = Inter({
  subsets: ['latin'],
  display: 'swap',
  variable: '--font-inter'
});

export const metadata: Metadata = {
  title: 'SaaS POS | Retail point of sale workspace',
  description: 'SaaS POS is a retail-focused point-of-sale workspace.'
};

export const dynamic = 'force-dynamic';

export default async function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  const demoMode = isDemoModeEnabled();
  const storedMode = (await cookies()).get('saas-color-mode')?.value;
  const initialMode = storedMode === 'dark' ? 'dark' : 'light';

  return (
    <html lang="en" className={inter.variable} data-scroll-behavior="smooth" suppressHydrationWarning>
      <body>
        <AppRouterCacheProvider>
          <ThemeModeProvider initialMode={initialMode}>
            <AnalyticsBoundary>
              {demoMode ? (
                <Box
                  component="aside"
                  data-demo-banner
                  role="status"
                  sx={{
                    bgcolor: 'warning.light',
                    color: 'warning.contrastText',
                    px: 2,
                    py: 1,
                    textAlign: 'center',
                    fontWeight: 700,
                    'body:has(main[data-account-gateway]) &, body:has(main[data-landing-page]) &': { display: 'none' }
                  }}>
                  Published demo · deterministic sample data only · changes may be reset
                </Box>
              ) : null}
              {children}
            </AnalyticsBoundary>
          </ThemeModeProvider>
        </AppRouterCacheProvider>
      </body>
    </html>
  );
}
