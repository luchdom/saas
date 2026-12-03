import { businessColorToken, businessMark } from '../lib/identity-presentation';

export function BusinessMark({
  businessId,
  className,
  name
}: Readonly<{
  businessId: string;
  className: string;
  name: string;
}>) {
  return (
    <span
      aria-hidden="true"
      className={className}
      data-business-color={businessColorToken(businessId)}
      data-business-mark>
      {businessMark(name)}
    </span>
  );
}
