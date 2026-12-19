'use client';

import { Button, Menu, MenuItem, Stack, Typography, useMediaQuery } from '@mui/material';
import { useEffect, useRef, useState } from 'react';
import { CheckIcon, ReportsIcon, SearchIcon } from '../../../components/pos-icons';
import { EmptyState } from '../../../components/ui/empty-state';
import { ErrorState } from '../../../components/ui/error-state';
import { LoadingState } from '../../../components/ui/loading-state';
import { NoticeBanner } from '../../../components/ui/notice-banner';
import { Toast, type ToastSeverity } from '../../../components/ui/toast';
import { Specimen } from './specimen';
import styles from './motion.module.css';

const feedbackStates = ['Empty', 'Loading', 'Error', 'Ready'] as const;
const revealDelays = ['0s', '0.08s', '0.16s', '0.24s'];
const brandmarks = ['Lumen Studios', 'Fern & Field', 'Hearth Goods', 'Juniper Market'];
const toastSamples: Record<ToastSeverity, string> = {
  success: 'Client added in the example.',
  info: 'Switching to the sample business…',
  warning: 'Prices changed in the sample sale.',
  error: 'The sample business could not be changed.'
};

export function FeedbackExamples() {
  const [state, setState] = useState<(typeof feedbackStates)[number]>('Empty');
  const [toast, setToast] = useState<{ severity: ToastSeverity; run: number } | null>(null);

  return (
    <>
      <Specimen title="Floating toast" layout="column">
        <Typography variant="body2" color="text.secondary">
          Confirmations and short-lived outcomes float above the page and never move its content. Success and info hide after five seconds; warnings and errors stay until dismissed.
        </Typography>
        <Stack direction="row" flexWrap="wrap" gap={1} role="group" aria-label="Show a sample toast">
          {(Object.keys(toastSamples) as ToastSeverity[]).map(severity => (
            <Button key={severity} variant="outlined" onClick={() => setToast(current => ({ severity, run: (current?.run ?? 0) + 1 }))}>
              Show {severity} toast
            </Button>
          ))}
        </Stack>
      </Specimen>
      <Specimen title="Persistent status" layout="column">
        <NoticeBanner severity="warning" role="status">Low stock in the sample catalog</NoticeBanner>
        <NoticeBanner severity="info" role="status">Set up a location before managing the sample catalog.</NoticeBanner>
      </Specimen>
      <Specimen title="Content states" layout="column">
        <Stack direction="row" flexWrap="wrap" gap={1} role="group" aria-label="Content state">
          {feedbackStates.map(option => (
            <Button
              key={option}
              aria-pressed={state === option}
              variant={state === option ? 'contained' : 'outlined'}
              onClick={() => setState(option)}>
              {option}
            </Button>
          ))}
        </Stack>
        {state === 'Empty' ? <EmptyState title="No results found" description="Try a different search term." icon={<SearchIcon />} /> : null}
        {state === 'Loading' ? <LoadingState label="Loading sample results…" /> : null}
        {state === 'Error' ? <ErrorState message="Sample results could not load." /> : null}
        {state === 'Ready' ? <NoticeBanner severity="success" role="status">Sample results are ready.</NoticeBanner> : null}
      </Specimen>
      <Toast
        id={toast?.run}
        message={toast ? toastSamples[toast.severity] : null}
        severity={toast?.severity}
        onClose={() => setToast(null)} />
    </>
  );
}

export function MotionExamples() {
  const [paused, setPaused] = useState(false);
  const [revealed, setRevealed] = useState(false);
  const [revealRun, setRevealRun] = useState(0);
  const [shakeRun, setShakeRun] = useState(0);
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [submitFeedback, setSubmitFeedback] = useState('');
  const revealArea = useRef<HTMLDivElement>(null);
  const reduceMotion = useMediaQuery('(prefers-reduced-motion: reduce)');

  useEffect(() => {
    if (!revealArea.current || !window.IntersectionObserver) return;
    const observer = new IntersectionObserver(entries => {
      if (!entries.some(entry => entry.isIntersecting)) return;
      setRevealed(true);
      observer.disconnect();
    }, { threshold: 0.35 });
    observer.observe(revealArea.current);
    return () => observer.disconnect();
  }, []);

  useEffect(() => {
    if (!submitting) return;
    const timer = window.setTimeout(() => {
      setSubmitting(false);
      setSubmitFeedback('Sample submitted.');
    }, 700);
    return () => window.clearTimeout(timer);
  }, [submitting]);

  return (
    <div className={styles.motion} data-paused={paused}>
      <Specimen title="Ambient loops">
        <div className={styles.motionSample}>
          <div className={styles.floatCard} data-ambient>
            <span className={styles.floatIcon}><ReportsIcon /></span>
            <div><small>Today’s sample sales</small><strong>$18,420</strong></div>
          </div>
          <small>Float · 6 s</small>
        </div>
        <div className={styles.motionSample}>
          <span className={styles.liveDot} aria-hidden="true" data-ambient />
          <small>Pulse ring · 2.2 s</small>
        </div>
        <div className={styles.motionSample}>
          <strong className={styles.shimmer} data-ambient>Gradient</strong>
          <small>Shimmer · 7 s</small>
        </div>
        <Button variant="outlined" aria-pressed={paused} onClick={() => setPaused(current => !current)}>
          {paused ? 'Resume ambient motion' : 'Pause ambient motion'}
        </Button>
      </Specimen>
      <Specimen title="Background orbs" layout="flush">
        <div className={styles.orbs} aria-hidden="true">
          <span data-ambient /><span data-ambient /><span data-ambient />
        </div>
      </Specimen>
      <Specimen title="Logo marquee" layout="flush">
        <div className={styles.marquee} aria-hidden="true">
          <div className={styles.track} data-ambient>
            {[0, 1].map(iteration => (
              <div className={styles.trackItems} key={iteration}>
                {brandmarks.map(brand => <span className={styles.brand} key={brand}>{brand}</span>)}
              </div>
            ))}
          </div>
        </div>
      </Specimen>
      <Specimen title="Scroll reveal" layout="column">
        <div ref={revealArea} className={styles.revealRow} key={revealRun} data-revealed={revealed}>
          {revealDelays.map(delay => (
            <span key={delay} className={styles.revealBox} style={{ animationDelay: delay }}>{delay}</span>
          ))}
        </div>
        <div><Button variant="outlined" onClick={() => { setRevealed(true); setRevealRun(run => run + 1); }}>Replay reveal</Button></div>
      </Specimen>
      <Specimen title="Interaction feedback">
        <div className={styles.motionSample}>
          <Typography
            key={shakeRun}
            data-shaken={shakeRun > 0}
            className={styles.shakeTarget}
            component="div"
            role="status">
            {shakeRun > 0 ? 'Sample sign-in failed' : 'Sign-in card'}
          </Typography>
          <Button variant="outlined" onClick={() => setShakeRun(run => run + 1)}>Trigger error</Button>
          <small>Shake · 0.4 s</small>
        </div>
        <div className={styles.motionSample}>
          <Button
            variant="outlined"
            aria-haspopup="menu"
            aria-expanded={Boolean(anchor)}
            onClick={event => setAnchor(event.currentTarget)}>
            Open motion menu
          </Button>
          <Menu
            anchorEl={anchor}
            open={Boolean(anchor)}
            onClose={() => setAnchor(null)}
            transitionDuration={reduceMotion ? 0 : 140}
            slotProps={{ list: { 'aria-label': 'Motion preview' } }}>
            <MenuItem onClick={() => setAnchor(null)}><CheckIcon />&nbsp;Aura Salon &amp; Spa</MenuItem>
          </Menu>
          <small>Fade and scale · 0.14 s</small>
        </div>
        <div className={styles.motionSample}>
          <Button
            variant="contained"
            loading={submitting}
            onClick={() => { setSubmitFeedback(''); setSubmitting(true); }}>Submit sample</Button>
          <small>Spinner · 0.7 s</small>
          {submitFeedback ? <Typography variant="body2" role="status">{submitFeedback}</Typography> : null}
        </div>
        <div className={styles.motionSample}>
          <span className={styles.demoPill}><span data-ambient />Demo environment</span>
          <small>Pulse · 1.7 s</small>
        </div>
      </Specimen>
    </div>
  );
}
