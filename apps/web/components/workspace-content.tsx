import { PosRouteLoader } from './ui/pos-route-loader';
import styles from './app-shell.module.css';

export interface WorkspaceContentProps {
  children: React.ReactNode;
  heading: string;
  subheading?: string;
  layout?: 'page' | 'sell' | 'catalog' | 'directory';
}

export function WorkspaceContent({ children, heading, subheading, layout = 'page' }: WorkspaceContentProps) {
  const standardPage = layout === 'page';
  return (
    <div className={styles.page}>
      {standardPage ? (
        <div className={styles.pageHead}>
          <h1>{heading}</h1>
          {subheading ? <div className={styles.pageSubheading}>{subheading}</div> : null}
        </div>
      ) : null}
      <div className={standardPage ? styles.pageBody : styles.sellBody}>
        <div className={standardPage ? styles.contentStack : styles.sellContent}>
          {children}
        </div>
      </div>
    </div>
  );
}

export function WorkspacePending({ label }: Readonly<{ label?: string }>) {
  return (
    <div className={styles.routePending}>
      <PosRouteLoader label={label} />
    </div>
  );
}
