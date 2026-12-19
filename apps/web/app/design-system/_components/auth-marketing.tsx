'use client';

import { Button, IconButton, InputAdornment, SvgIcon, Tab, Tabs } from '@mui/material';
import { useId, useRef, useState, type FormEvent, type ReactNode } from 'react';
import { CatalogIcon, CheckIcon, ChevronDownIcon, ShoppingBagIcon } from '../../../components/pos-icons';
import { DialogFrame } from '../../../components/ui/dialog-frame';
import { Field } from '../../../components/ui/field';
import { NoticeBanner } from '../../../components/ui/notice-banner';
import landing from '../../landing.module.css';
import styles from './auth-marketing.module.css';
import { Specimen } from './specimen';

const sampleAccounts = [
  { name: 'Jordan Rivera', initials: 'JR', role: 'Owner · 4 businesses', email: 'jordan@example.test', color: 'violet' },
  { name: 'Priya Shah', initials: 'PS', role: 'Manager · 2 businesses', email: 'priya@example.test', color: 'rose' },
  { name: 'Marcus Lee', initials: 'ML', role: 'Cashier · 1 business', email: 'marcus@example.test', color: 'cyan' }
] as const;

const sampleStrengths = ['Weak', 'Medium', 'Strong'] as const;
type Strength = typeof sampleStrengths[number];
type AccountMode = 'sign-in' | 'sign-up';
type AuthResult = 'invalid' | 'sign-in-preview' | 'verification-preview';

function StrengthMeter({ strength }: Readonly<{ strength: Strength | null }>) {
  return (
    <div data-strength={strength} className={styles.strength}>
      <div className={styles.strengthTrack} aria-hidden="true"><span /><span /><span /></div>
      <span>{strength ?? 'Enter a sample password'}</span>
    </div>
  );
}

export function AuthExamples() {
  const id = useId();
  const pickerRef = useRef<HTMLButtonElement>(null);
  const emailRef = useRef<HTMLInputElement>(null);
  const passwordRef = useRef<HTMLInputElement>(null);
  const [pickerOpen, setPickerOpen] = useState(true);
  const [selectedAccount, setSelectedAccount] = useState<typeof sampleAccounts[number]>(sampleAccounts[0]);
  const [fillMessage, setFillMessage] = useState('');
  const [mode, setMode] = useState<AccountMode>('sign-in');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [emailError, setEmailError] = useState('');
  const [passwordError, setPasswordError] = useState('');
  const [authResult, setAuthResult] = useState<AuthResult | null>(null);
  const strengthScore = Number(password.length >= 8)
    + Number(/[a-z]/.test(password) && /[A-Z]/.test(password))
    + Number(/[0-9]/.test(password) && /[^a-z0-9]/i.test(password));
  const strength = password ? sampleStrengths[Math.max(0, strengthScore - 1)] : null;
  const isRegistration = mode === 'sign-up';
  const submitText = isRegistration ? 'Create account' : 'Sign in';

  function resetResult() {
    setEmailError('');
    setPasswordError('');
    setAuthResult(null);
  }

  function selectAccount(account: typeof sampleAccounts[number]) {
    setSelectedAccount(account);
    setPickerOpen(false);
    setMode('sign-in');
    setEmail(account.email);
    setPassword(window.crypto.randomUUID().slice(0, 13));
    setShowPassword(false);
    setFillMessage(`Filled sample details for ${account.name}.`);
    resetResult();
    pickerRef.current?.focus();
  }

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const invalidEmail = !emailRef.current?.validity.valid;
    const invalidPassword = password.length < 8;
    if (invalidEmail || invalidPassword) {
      setEmailError(invalidEmail ? 'Enter a valid email address.' : '');
      setPasswordError(invalidPassword ? 'Enter at least 8 characters for this example.' : '');
      setAuthResult('invalid');
      (invalidEmail ? emailRef : passwordRef).current?.focus();
      return;
    }
    setAuthResult(isRegistration ? 'verification-preview' : 'sign-in-preview');
  }

  return (
    <>
      <Specimen title="Demo account picker">
        <div className={styles.demoCard} onKeyDown={event => {
          if (event.key === 'Escape' && pickerOpen) {
            setPickerOpen(false);
            pickerRef.current?.focus();
          }
        }}>
          <div className={styles.demoEyebrow}><span aria-hidden="true" /> Demo environment</div>
          <p className={styles.demoCopy}>Choose a fictional account to fill the sample fields.</p>
          <button
            type="button"
            aria-expanded={pickerOpen}
            aria-controls={`${id}-accounts`}
            ref={pickerRef}
            className={styles.demoPicker}
            onClick={() => setPickerOpen(open => !open)}>
            <span className={styles.avatar} data-color={selectedAccount.color} aria-hidden="true">{selectedAccount.initials}</span>
            <span className={styles.accountInfo}>
              <strong>{selectedAccount.name}</strong><span>{selectedAccount.role}</span>
            </span>
            <ChevronDownIcon />
          </button>
          <ul id={`${id}-accounts`} className={styles.accountList} hidden={!pickerOpen}>
            {sampleAccounts.map(account => (
              <li key={account.email}>
                <button
                  type="button"
                  className={styles.accountOption}
                  aria-pressed={selectedAccount === account}
                  onClick={() => selectAccount(account)}>
                  <span className={styles.avatar} data-color={account.color} aria-hidden="true">{account.initials}</span>
                  <span className={styles.accountInfo}>
                    <strong>{account.name}</strong><span>{account.role} · {account.email}</span>
                  </span>
                  {selectedAccount === account ? <CheckIcon /> : null}
                </button>
              </li>
            ))}
          </ul>
          <div className={styles.filled} role="status">
            {fillMessage ? <><CheckIcon />{fillMessage}</> : null}
          </div>
        </div>
      </Specimen>

      <Specimen title="Auth tabs">
        <Tabs
          aria-label="Account form"
          className={styles.authTabs}
          value={mode}
          selectionFollowsFocus
          onChange={(_, nextMode: AccountMode) => {
            setMode(nextMode);
            setShowPassword(false);
            resetResult();
          }}>
          <Tab label="Sign in" value="sign-in" id={`${id}-sign-in`} aria-controls={`${id}-form`} />
          <Tab label="Sign up" value="sign-up" id={`${id}-sign-up`} aria-controls={`${id}-form`} />
        </Tabs>
      </Specimen>

      <Specimen title="Password field and verification" className={styles.formFrame}>
        <div role="tabpanel" id={`${id}-form`} aria-labelledby={`${id}-${mode}`} className={styles.formPanel}>
          <form className={styles.authForm} noValidate onSubmit={submit}>
            <Field
              id={`${id}-email`}
              label="Email address"
              type="email"
              required
              autoComplete="off"
              inputRef={emailRef}
              value={email}
              error={Boolean(emailError)}
              helperText={emailError}
              onChange={event => {
                setEmail(event.target.value);
                setEmailError('');
                setAuthResult(null);
              }}
            />
            <Field
              id={`${id}-password`}
              label="Password"
              type={showPassword ? 'text' : 'password'}
              required
              autoComplete="new-password"
              inputRef={passwordRef}
              value={password}
              error={Boolean(passwordError)}
              helperText={passwordError}
              slotProps={{
                input: {
                  endAdornment: (
                    <InputAdornment position="end">
                      <IconButton edge="end" size="small" aria-label={showPassword ? 'Hide password' : 'Show password'}
                        className={styles.passwordToggle} onClick={() => setShowPassword(visible => !visible)}>
                        <SvgIcon fontSize="small" viewBox="0 0 24 24">
                          <g fill="none" stroke="currentColor" strokeLinecap="round" strokeLinejoin="round" strokeWidth="2">
                            <path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z" /><circle cx="12" cy="12" r="3" />
                            {showPassword ? <path d="M3 3l18 18" /> : null}
                          </g>
                        </SvgIcon>
                      </IconButton>
                    </InputAdornment>
                  )
                }
              }}
              onChange={event => {
                setPassword(event.target.value);
                setPasswordError('');
                setAuthResult(null);
              }}
            />
            <StrengthMeter strength={strength} />
            {authResult === 'invalid' ? <NoticeBanner severity="error">Review the sample email address and password.</NoticeBanner> : null}
            {authResult === 'sign-in-preview' ? <NoticeBanner severity="success" role="status">Sign-in preview complete.</NoticeBanner> : null}
            {authResult === 'verification-preview' ? (
              <NoticeBanner severity="info" role="status"><strong>Check your email.</strong> Sample verification message.</NoticeBanner>
            ) : null}
            <Button type="submit" variant="contained">{submitText}</Button>
          </form>
        </div>
        <div className={styles.strengthSamples} aria-label="Password strength examples">
          {sampleStrengths.map(sample => <StrengthMeter key={sample} strength={sample} />)}
        </div>
      </Specimen>

      <Specimen title="Inline error banner">
        <div className={styles.errorExample}>
          <NoticeBanner severity="error" role="status">Incorrect email or password.</NoticeBanner>
        </div>
      </Specimen>

      <Specimen title="Brand panel" layout="flush">
        <div className={styles.brandPanel}>
          <div className={styles.brandContent}>
            <h4>Everything your front desk needs, in one screen.</h4>
            <ul className={styles.brandBullets}>
              <li><span><CheckIcon /></span> Browse the catalog</li>
              <li><span><CheckIcon /></span> Ring up a sale</li>
            </ul>
            <figure className={styles.brandTestimonial}>
              <blockquote>“I can see the whole sale at a glance.”</blockquote>
              <figcaption className={styles.brandByline}>
                <span className={styles.avatar} aria-hidden="true">JR</span>
                <span><strong>Jordan Rivera</strong><small>Fictional salon owner</small></span>
              </figcaption>
            </figure>
          </div>
        </div>
      </Specimen>
    </>
  );
}

const marketingStats = [
  ['12,400+', 'Example store count'],
  ['$2.4B', 'Example sales volume'],
  ['99.98%', 'Example uptime']
] as const;

function MarketingSpecimen({ title, children, className = '' }: Readonly<{ title: string; children: ReactNode; className?: string }>) {
  return (
    <Specimen title={title} layout="column">
      <div className={`${landing.page} ${styles.marketing} ${className}`}>{children}</div>
    </Specimen>
  );
}

export function MarketingExamples() {
  const [preview, setPreview] = useState('');
  const actionClass = `${landing.btn} ${landing['btn-lg']}`;
  const trialAction = () => setPreview('Start free trial');

  return (
    <>
      <p className={styles.marketingIntro}>Fictional copy, prices and metrics for previewing the landing page components.</p>
      <MarketingSpecimen title="Eyebrow badge, kicker & gradient headline" className={styles.heroFrame}>
        <div className={landing.eyebrow}><span className={landing.pill}>New</span> Explore the counter demo <span className={landing.arw} aria-hidden="true">→</span></div>
        <span className={landing.kicker}>By the numbers</span>
        <p className={styles.heroTitle}>The point of sale your team<br /><span className={landing['grad-text']}>actually likes using.</span></p>
      </MarketingSpecimen>

      <MarketingSpecimen title="Buttons on light & on gradient">
        <div className={styles.actionRow}>
          <button type="button" className={`${actionClass} ${landing['btn-primary']}`} onClick={trialAction}>Start free trial</button>
          <button type="button" className={`${actionClass} ${landing['btn-ghost']}`} onClick={() => setPreview('Watch tour')}>Watch tour</button>
        </div>
        <div className={`${styles.actionRow} ${styles.inverseActions}`}>
          <button type="button" className={`${actionClass} ${landing['btn-white']}`} onClick={trialAction}>Start free trial</button>
          <button type="button" className={`${actionClass} ${landing['btn-outline-light']}`} onClick={() => setPreview('Book a demo')}>Book a demo</button>
        </div>
      </MarketingSpecimen>

      <MarketingSpecimen title="Stat cards" className={styles.statsFrame}>
        {marketingStats.map(([value, label]) => (
          <div className={landing.stat} key={label}><div className={landing.num}>{value}</div><div className={landing.lbl}>{label}</div></div>
        ))}
      </MarketingSpecimen>

      <MarketingSpecimen title="Feature cards" className={styles.cardFrame}>
        <article className={landing.feat}>
          <span className={`${landing['f-ico']} ${styles.featureIcon}`}><ShoppingBagIcon /></span>
          <h4>Products and services</h4>
          <p>A sample basket with different item types.</p>
        </article>
        <article className={landing.feat}>
          <span className={`${landing['f-ico']} ${styles.featureIcon}`}><CatalogIcon /></span>
          <h4>Catalog at a glance</h4>
          <p>Example cards for names, categories and prices.</p>
        </article>
      </MarketingSpecimen>

      <MarketingSpecimen title="Checklist & brandmark" className={styles.checkFrame}>
        <ul className={landing.checks}>
          <li className={landing.check}><span className={landing.ck}><CheckIcon /></span><span className={landing.txt}><b>Mixed baskets.</b> Products and services side by side.</span></li>
          <li className={landing.check}><span className={landing.ck}><CheckIcon /></span><span className={landing.txt}><b>Customer lookup.</b> Try a named sample customer.</span></li>
        </ul>
        <div className={styles.brandSet}>
          {['Lumen Studios', 'Fern & Field'].map(name => <div key={name} className={landing.brandmark}><span className={landing['bm-ico']} aria-hidden="true" />{name}</div>)}
        </div>
      </MarketingSpecimen>

      <MarketingSpecimen title="Testimonial & pricing card" className={`${styles.cardFrame} ${styles.priceFrame}`}>
        <figure className={landing.quote}>
          <div className={landing.stars} aria-label="Five out of five stars">★★★★★</div>
          <blockquote><p>“We tried the sample together. <strong>Everyone found the total.”</strong></p></blockquote>
          <figcaption className={landing['q-who']}>
            <span className={`${landing['q-av']} ${styles.quoteAvatar}`} aria-hidden="true">MT</span>
            <span><span className={landing['q-name']}>Maya Torres</span><br /><span className={landing['q-role']}>Fictional studio owner</span></span>
          </figcaption>
        </figure>
        <article className={`${landing.price} ${landing.pop}`}>
          <span className={landing['pop-tag']}>Most popular</span>
          <h4 className={landing['p-name']}>Studio</h4>
          <div className={landing['p-amt']}><span className={landing.cur}>$</span><span className={landing.val}>89</span><span className={landing.per}>/mo</span></div>
          <p className={landing['p-sub']}>Sample price per location</p>
          <button type="button" className={`${landing.btn} ${landing['btn-primary']}`} onClick={trialAction}>Start free trial</button>
        </article>
      </MarketingSpecimen>

      <MarketingSpecimen title="FAQ accordion & CTA band" className={styles.faqFrame}>
        <details className={landing.fq} open>
          <summary>How do I try the counter?<ChevronDownIcon className={landing.chev} /></summary>
          <div className={landing['fq-body']}>Choose a fictional account in the Auth examples and try the sample controls.</div>
        </details>
        <div className={`${landing['cta-band']} ${styles.cta}`}>
          <h4>Your next sale could be a lot smoother</h4>
          <p>Try an example checkout for a walk-in customer.</p>
          <button type="button" className={`${actionClass} ${landing['btn-white']}`} onClick={trialAction}>Start free trial</button>
        </div>
      </MarketingSpecimen>

      <DialogFrame
        title={preview || 'Marketing preview'}
        open={Boolean(preview)}
        onClose={() => setPreview('')}
        compact
        actions={<Button variant="contained" onClick={() => setPreview('')}>Done</Button>}>
        This button opens a local preview. You can return to the component catalogue.
      </DialogFrame>
    </>
  );
}
