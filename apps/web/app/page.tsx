import type { Metadata } from 'next';

import { ThemeModeToggle } from '../components/theme-mode-toggle';
import styles from './landing.module.css';

export const metadata: Metadata = {
  title: 'SaaS POS',
  description: 'A retail workspace for browsing a catalog and managing workspace access.'
};

const signInUrl = '/auth/login?returnTo=/dashboard';
const registerUrl = '/auth/register?returnTo=/dashboard';

export default function HomePage() {
  return (
    <div className={styles.page}>
      <header className={styles.header}>
        <a className={styles.brand} href="/">SaaS POS</a>
        <ThemeModeToggle />
      </header>

      <main className={styles.main} data-landing-page>
        <section className={styles.intro} aria-labelledby="landing-title">
          <h1 id="landing-title">Open your retail workspace</h1>
          <p>Sign in to browse your catalog, switch between businesses you can access, and manage your workspace.</p>
          <div className={styles.actions}>
            <a className={styles.primary} href={signInUrl}>Sign in</a>
            <a className={styles.secondary} href={registerUrl}>Create an account</a>
          </div>
        </section>

        <section className={styles.overview} aria-labelledby="overview-title">
          <h2 id="overview-title">In the workspace</h2>
          <dl>
            <div>
              <dt>Catalog</dt>
              <dd>Browse products and narrow the list by category or search.</dd>
            </div>
            <div>
              <dt>Businesses</dt>
              <dd>Switch between the businesses your account can access.</dd>
            </div>
            <div>
              <dt>Members</dt>
              <dd>Owners and administrators can manage workspace access.</dd>
            </div>
          </dl>
        </section>
      </main>
    </div>
  );
}
