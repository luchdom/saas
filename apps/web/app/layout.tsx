import type { Metadata } from 'next';
import { cookies } from 'next/headers';
import { AppRouterCacheProvider } from '@mui/material-nextjs/v15-appRouter';
import { Inter } from 'next/font/google';
import { AnalyticsBoundary } from '../components/analytics-boundary';
import { ThemeModeProvider } from '../components/theme-mode-provider';
import './globals.css';

const inter = Inter({
  subsets: ['latin'],
  display: 'swap',
  variable: '--font-inter'
});

export const metadata: Metadata = {
  title: 'Aura POS | Point of sale workspace',
  description: 'Aura POS is a point-of-sale workspace for retail counters and services.'
};

export const dynamic = 'force-dynamic';

export default async function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  const storedMode = (await cookies()).get('saas-color-mode')?.value;
  const savedMode = storedMode === 'dark' || storedMode === 'light' ? storedMode : undefined;
  const initialMode = savedMode ?? 'light';

  return (
    <html lang="en" className={inter.variable} data-aura-color-mode={initialMode} data-scroll-behavior="smooth" suppressHydrationWarning>
      <body>
        <AppRouterCacheProvider>
          <ThemeModeProvider initialMode={initialMode} savedMode={savedMode}>
            <AnalyticsBoundary>
              {children}
            </AnalyticsBoundary>
          </ThemeModeProvider>
        </AppRouterCacheProvider>
      </body>
    </html>
  );
}
