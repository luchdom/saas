import { BarcodeIcon, CheckIcon, RegisterIcon } from '../pos-icons';
import styles from './pos-route-loader.module.css';

export function PosRouteLoader({ label = 'Loading page…' }: Readonly<{ label?: string }>) {
  return (
    <div className={styles.loader} role="status">
      <div className={styles.scene} aria-hidden="true">
        <div className={styles.counter} />
        <div className={styles.receipt}><CheckIcon /><span /></div>
        <div className={styles.register}><RegisterIcon /></div>
        <div className={styles.item}><BarcodeIcon /></div>
        <div className={styles.beam} />
      </div>
      <span>{label}</span>
    </div>
  );
}
