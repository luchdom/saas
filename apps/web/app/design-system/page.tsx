import { Box, Typography } from '@mui/material';
import type { Metadata } from 'next';
import { notFound } from 'next/navigation';
import { ThemeModeToggle } from '../../components/theme-mode-toggle';
import { PosRouteLoader } from '../../components/ui/pos-route-loader';
import { ActionExamples, FieldExamples, SwitchExamples } from './_components/controls';
import { AuthExamples, MarketingExamples } from './_components/auth-marketing';
import { ColorExamples, ElevationExamples, RadiusExamples, TypeExamples } from './_components/foundations';
import { FeedbackExamples, MotionExamples } from './_components/feedback';
import { CardExamples, SaleExamples as SaleComponentExamples, ShellExamples } from './_components/workspace';
import { AccountExamples } from './account-examples';
import { CatalogExamples } from './catalog-examples';
import { PeopleExamples } from './people-examples';
import { SaleExamples as CurrentSaleExamples } from './sale-examples';
import styles from './catalogue.module.css';

export const metadata: Metadata = { title: 'Aura POS Design System' };

function PageLoadingExamples() {
  return (
    <Box sx={{ display: 'grid', placeItems: 'center', minHeight: 224, bgcolor: 'var(--aura-bg)' }}>
      <PosRouteLoader />
    </Box>
  );
}

const sections = [
  { id: 'colors', nav: 'Colors', title: 'Color', example: ColorExamples },
  { id: 'radius', nav: 'Radius', title: 'Radius', example: RadiusExamples },
  { id: 'shadows', nav: 'Elevation', title: 'Elevation', example: ElevationExamples },
  { id: 'type', nav: 'Type', title: 'Typography', example: TypeExamples },
  { id: 'buttons', nav: 'Controls', title: 'Buttons & controls', example: ActionExamples },
  { id: 'inputs', nav: 'Fields', title: 'Form fields', example: FieldExamples },
  { id: 'toggles', nav: 'Toggles', title: 'Toggles', example: SwitchExamples },
  { id: 'surfaces', nav: 'Cards', title: 'Cards & rows', example: CardExamples },
  { id: 'shell', nav: 'App shell', title: 'App shell', example: ShellExamples },
  { id: 'loading', nav: 'Loading', title: 'Page loading', example: PageLoadingExamples },
  { id: 'account', nav: 'Account', title: 'Account and preferences', example: AccountExamples },
  { id: 'feedback', nav: 'Feedback', title: 'Feedback & states', example: FeedbackExamples },
  { id: 'motion', nav: 'Motion', title: 'Motion', example: MotionExamples },
  { id: 'auth', nav: 'Auth', title: 'Auth', example: AuthExamples },
  { id: 'marketing', nav: 'Marketing', title: 'Marketing components', example: MarketingExamples },
  { id: 'catalog', nav: 'Catalog', title: 'Catalog', example: CatalogExamples },
  { id: 'people', nav: 'People', title: 'Clients and staff', example: PeopleExamples },
  { id: 'sale', nav: 'Sale', title: 'Sale components', example: SaleComponentExamples },
  { id: 'current-sale', nav: 'Current Sale', title: 'Current Sale', example: CurrentSaleExamples }
];

export default function DesignSystemPage() {
  if (process.env.NODE_ENV !== 'development') notFound();

  return (
    <div className={styles.layout}>
      <a className={styles.skipLink} href="#catalogue">Skip to catalogue</a>
      <header className={styles.header}>
        <div className={styles.brand}>
          <span className={styles.mark} aria-hidden="true">A</span>
          <div>
            <div className={styles.brandName}>Aura POS</div>
            <div className={styles.brandSubtitle}>Design system</div>
          </div>
        </div>
        <nav className={styles.sectionNav} aria-label="Design system sections">
          {sections.map(({ id, nav }) => <a key={id} href={`#${id}`}>{nav}</a>)}
        </nav>
        <ThemeModeToggle className={styles.themeButton} />
      </header>
      <main id="catalogue" className={styles.main}>
        <div className={styles.intro}>
          <Typography variant="h1">The Aura system</Typography>
          <p>Explore the POS tokens, components and states in light or dark. These examples use fictional data and work locally.</p>
        </div>
        {sections.map(({ id, title, example: Example }) => (
          <section id={id} key={id} className={styles.section} aria-labelledby={`${id}-heading`}>
            <Typography variant="h2" id={`${id}-heading`} className={styles.sectionHeading}>{title}</Typography>
            <Example />
          </section>
        ))}
      </main>
    </div>
  );
}
