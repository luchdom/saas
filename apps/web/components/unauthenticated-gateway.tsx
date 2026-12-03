'use client';

import Link from 'next/link';
import { Box, Button, IconButton, Stack, Typography } from '@mui/material';
import { BackIcon, CheckIcon, ThemeIcon } from './pos-icons';
import { useThemeMode } from './theme-mode-provider';
import { NoticeBanner } from './ui/notice-banner';

export type GatewayRecovery = 'session-ended' | 'signin-failed' | null;

interface UnauthenticatedGatewayProps {
  recovery: GatewayRecovery;
  helpUrl: string;
  demoMode: boolean;
}

const brandBullets = ['Credentials handled by hosted Identity', 'Authorization Code + PKCE', 'Server-owned tenant access', 'Role-aware workspace return'];

export function UnauthenticatedGateway({ recovery, helpUrl, demoMode }: UnauthenticatedGatewayProps) {
  const { mode, toggleMode } = useThemeMode();
  const nextMode = mode === 'dark' ? 'light' : 'dark';

  return (
    <Box
      component="main"
      data-account-gateway
      sx={{
        minWidth: 0,
        minHeight: '100dvh',
        display: 'grid',
        gridTemplateColumns: 'minmax(0, 1fr)',
        bgcolor: 'background.default',
        '@media (min-width: 1001px)': { gridTemplateColumns: 'minmax(0, 1fr) minmax(0, 1fr)' }
      }}>
      <Box
        component="section"
        aria-label="SaaS account gateway"
        sx={{ minWidth: 0, minHeight: '100dvh', display: 'flex', flexDirection: 'column', overflowY: 'auto' }}>
        <Box
          component="header"
          sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', flexShrink: 0, px: 3.5, py: 2, '@media (max-width: 250px)': { px: 1.25, py: 1.5, alignItems: 'flex-start', gap: 1 } }}>
          <Stack direction="row" spacing={1.25} alignItems="center" aria-label="SaaS POS">
            <Box
              aria-hidden="true"
              sx={{
                width: 34,
                height: 34,
                display: 'grid',
                placeItems: 'center',
                borderRadius: '10px',
                background: 'linear-gradient(135deg, var(--aura-brand), #a07bff)',
                boxShadow: 'var(--aura-shadow-medium)',
                color: '#fff',
                fontSize: 16,
                fontWeight: 900
              }}>
              L
            </Box>
            <Typography component="span" sx={{ fontSize: 16, fontWeight: 800, letterSpacing: '-.01em', '@media (max-width: 250px)': { fontSize: 14 } }}>
              SaaS <Box component="span" sx={{ color: 'text.secondary', fontWeight: 600, '@media (max-width: 250px)': { display: 'none' } }}>POS</Box>
            </Typography>
          </Stack>

          <Stack direction="row" spacing={{ xs: 1, sm: 1.75 }} alignItems="center">
            <Box
              component={Link}
              href="/"
              sx={{ display: 'inline-flex', minHeight: 44, alignItems: 'center', gap: .75, color: 'text.secondary', fontSize: 13.5, fontWeight: 600, '&:hover': { color: 'text.primary' } }}>
              <BackIcon width={15} height={15} />
              <Box component="span" sx={{ '@media (max-width: 250px)': { display: 'none' } }}>Back to site</Box>
            </Box>
            <IconButton aria-label={`Switch to ${nextMode} theme`} title={`Switch to ${nextMode} theme`} onClick={toggleMode} sx={{ width: 44, height: 44, borderRadius: '10px' }}>
              <ThemeIcon width={17} height={17} />
            </IconButton>
          </Stack>
        </Box>

        <Box sx={{ minWidth: 0, flex: 1, display: 'flex', alignItems: 'center', justifyContent: 'center', px: 3, pt: 1.25, pb: 5, '@media (max-width: 250px)': { px: 1.25, alignItems: 'flex-start', pt: 3 } }}>
          <Box component="section" aria-labelledby="gateway-title" sx={{ minWidth: 0, width: '100%', maxWidth: 420 }}>
            <Typography id="gateway-title" variant="h1" sx={{ fontSize: 26, fontWeight: 820, letterSpacing: '-.02em', lineHeight: 1.2, overflowWrap: 'anywhere' }}>
              Enter your workspace
            </Typography>
            <Typography sx={{ mt: .75, color: 'text.secondary', fontSize: 14, overflowWrap: 'anywhere' }}>
              Continue through hosted Identity to get back to the register.
            </Typography>

            <Box
              component="aside"
              aria-label={demoMode ? 'Published demo mode' : 'Hosted Identity boundary'}
              sx={{ mt: 2.75, mb: 2.5, p: 2, border: '1.5px dashed var(--aura-border-strong)', borderRadius: '14px', bgcolor: 'background.surface2' }}>
              <Stack direction="row" spacing={.875} alignItems="center" sx={{ mb: 1.25 }}>
                <Box aria-hidden="true" sx={{ width: 7, height: 7, borderRadius: '50%', bgcolor: 'success.main' }} />
                <Typography variant="overline" sx={{ color: 'text.secondary' }}>{demoMode ? 'Published demo' : 'Hosted Identity'}</Typography>
              </Stack>
              <Typography sx={{ color: 'text.secondary', fontSize: 12.5 }}>
                {demoMode
                  ? 'Sample data only; changes may be reset. Credentials stay on the authorization server.'
                  : 'Credentials stay on the authorization server. Choose a route to continue securely.'}
              </Typography>
            </Box>

            <Box component="nav" aria-label="Account access" sx={{ display: 'flex', gap: .25, p: .375, mb: 2.5, border: '1px solid var(--aura-border)', borderRadius: '11px', bgcolor: 'background.surface3' }}>
              <Box component={Link} href="/auth/login?returnTo=/dashboard" prefetch={false} aria-current="page" sx={{ minHeight: 44, flex: 1, display: 'flex', alignItems: 'center', justifyContent: 'center', borderRadius: '8px', bgcolor: 'background.paper', boxShadow: 'var(--aura-shadow-small)', fontSize: 13.5, fontWeight: 650 }}>
                Sign in
              </Box>
              <Box component={Link} href="/auth/register?returnTo=/dashboard" prefetch={false} sx={{ minHeight: 44, flex: 1, display: 'flex', alignItems: 'center', justifyContent: 'center', borderRadius: '8px', color: 'text.secondary', fontSize: 13.5, fontWeight: 650 }}>
                Sign up
              </Box>
            </Box>

            {recovery === 'session-ended' ? <NoticeBanner severity="warning" role="status" ariaLive="polite">Your session ended. Sign in to continue.</NoticeBanner> : null}
            {recovery === 'signin-failed' ? <NoticeBanner severity="error" role="alert" ariaLive="assertive">We couldn&apos;t complete sign-in. Try again.</NoticeBanner> : null}

            <Stack spacing={1.25} sx={{ mt: recovery ? 2 : 0 }}>
              <Button component={Link} href="/auth/login?returnTo=/dashboard" prefetch={false} variant="contained" sx={{ height: 48, minHeight: 48, borderRadius: '12px', fontSize: 14.5 }}>
                Sign in
              </Button>
              <Button component={Link} href="/auth/register?returnTo=/dashboard" prefetch={false} variant="outlined" sx={{ height: 46, minHeight: 46, borderRadius: '11px', fontSize: 13.5 }}>
                Create account
              </Button>
            </Stack>

            <Box sx={{ display: 'flex', minHeight: 44, alignItems: 'center', justifyContent: 'flex-end', mt: .75 }}>
              <Box component="a" href={helpUrl} sx={{ display: 'inline-flex', minHeight: 44, alignItems: 'center', color: 'primary.main', fontSize: 13, fontWeight: 650 }}>
                Forgot password?
              </Box>
            </Box>
          </Box>
        </Box>

        <Typography component="footer" sx={{ px: 3.5, pt: 2.25, pb: 2.75, color: 'text.secondary', textAlign: 'center', fontSize: 12, flexShrink: 0 }}>
          Hosted identity
        </Typography>
      </Box>

      <Box
        component="aside"
        aria-hidden="true"
        sx={{
          minWidth: 0,
          display: 'none',
          position: 'relative',
          overflow: 'hidden',
          flexDirection: 'column',
          justifyContent: 'center',
          p: 7.5,
          color: '#fff',
          background: 'linear-gradient(160deg, var(--aura-brand) 0%, #3c1f8f 100%)',
          '@media (min-width: 1001px)': { display: 'flex' },
          '&::before': { content: '""', position: 'absolute', inset: 0, pointerEvents: 'none', background: 'radial-gradient(circle at 26% 18%, rgba(255,255,255,.28), transparent 55%)' },
          '&::after': { content: '""', position: 'absolute', inset: 0, pointerEvents: 'none', opacity: .5, backgroundImage: 'radial-gradient(rgba(255,255,255,.22) 1px, transparent 1px)', backgroundSize: '24px 24px' }
        }}>
        <Box sx={{ position: 'relative', zIndex: 1, maxWidth: 440 }}>
          <Typography component="h2" sx={{ mb: 3.75, color: '#fff', fontSize: 32, fontWeight: 800, lineHeight: 1.28, letterSpacing: '-.02em' }}>
            Secure access to the right workspace, from one screen.
          </Typography>
          <Stack spacing={1.75} sx={{ mb: 5.75 }}>
            {brandBullets.map(item => (
              <Stack direction="row" spacing={1.5} alignItems="center" key={item}>
                <Box sx={{ width: 24, height: 24, flex: '0 0 auto', display: 'grid', placeItems: 'center', borderRadius: '50%', bgcolor: 'rgba(255,255,255,.18)' }}><CheckIcon width={14} height={14} /></Box>
                <Typography sx={{ color: '#fff', fontSize: 15, fontWeight: 600 }}>{item}</Typography>
              </Stack>
            ))}
          </Stack>
          <Box sx={{ p: 2.5, border: '1px solid rgba(255,255,255,.18)', borderRadius: '16px', bgcolor: 'rgba(255,255,255,.1)', backdropFilter: 'blur(6px)' }}>
            <Typography sx={{ mb: 1.75, color: '#fff', fontSize: 14.5, lineHeight: 1.55 }}>
              Credentials stay on the authorization server. Workspace access continues only after the secure flow completes.
            </Typography>
            <Stack direction="row" spacing={1.375} alignItems="center">
              <Box sx={{ width: 38, height: 38, display: 'grid', placeItems: 'center', borderRadius: '50%', bgcolor: 'rgba(255,255,255,.25)', fontSize: 13, fontWeight: 700 }}>ID</Box>
              <Box><Typography sx={{ color: '#fff', fontSize: 13.5, fontWeight: 700 }}>Hosted Identity</Typography><Typography sx={{ color: '#fff', fontSize: 12, opacity: .78 }}>Authorization boundary</Typography></Box>
            </Stack>
          </Box>
        </Box>
      </Box>
    </Box>
  );
}
