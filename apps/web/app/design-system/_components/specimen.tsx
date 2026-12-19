import type { ReactNode } from 'react';
import styles from '../catalogue.module.css';

export function Specimen({ children, title, layout = 'row', className }: Readonly<{
  children: ReactNode;
  title?: string;
  layout?: 'row' | 'column' | 'flush';
  className?: string;
}>) {
  return (
    <div>
      {title ? <h3 className={styles.subheading}>{title}</h3> : null}
      <div className={className ? `${styles.specimen} ${className}` : styles.specimen} data-layout={layout}>{children}</div>
    </div>
  );
}
