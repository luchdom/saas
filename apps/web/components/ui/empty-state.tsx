import styles from './empty-state.module.css';

export function EmptyState({
  title,
  description,
  icon,
  variant = 'card'
}: Readonly<{
  title: string;
  description: string;
  icon?: React.ReactNode;
  variant?: 'card' | 'workspace';
}>) {
  return (
    <section className={`${styles.root} ${variant === 'workspace' ? styles.workspace : ''}`} aria-label={title}>
      {icon ? <div className={styles.icon} aria-hidden="true">{icon}</div> : null}
      <div className={styles.title}>{title}</div>
      <div className={styles.description}>{description}</div>
    </section>
  );
}
