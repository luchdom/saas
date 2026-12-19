import type { ReactNode } from 'react';
import styles from './segmented-control.module.css';

export function SegmentedControl<Value extends string>({
  label, value, options, onChange
}: Readonly<{
  label: string;
  value: Value;
  options: ReadonlyArray<{ value: Value; label: ReactNode }>;
  onChange: (value: Value) => void;
}>) {
  return (
    <div className={styles.group} role="group" aria-label={label}>
      {options.map(option => (
        <button
          className={styles.segment}
          type="button"
          key={option.value}
          aria-pressed={option.value === value}
          onClick={() => onChange(option.value)}>
          {option.label}
        </button>
      ))}
    </div>
  );
}
