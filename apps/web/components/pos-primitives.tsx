import type { ReactNode } from "react";
import Link from "next/link";
import { Avatar, Box, Card, CardContent, Chip, IconButton, Paper, Stack, ToggleButton, ToggleButtonGroup, Tooltip, Typography } from "@mui/material";
import { AddIcon, RemoveIcon } from "./pos-icons";

type Availability = "available" | "coming-soon";
type StaticState = { selected?: boolean; unavailable?: boolean; unavailableLabel?: string };
type SelectOption = { value: string; label: string; detail?: string; disabled?: boolean };
const selectedSx = { borderColor: "primary.main", backgroundColor: "brandTint" };
const unavailableSx = { opacity: 0.7 };
const disabledSlotSx = { pointerEvents: "none", opacity: 0.55 };
const staticCardSx = (selected: boolean, unavailable: boolean) => ({ minWidth: 0, ...(selected ? selectedSx : {}), ...(unavailable ? unavailableSx : {}) });

function ActionSlot({ children, unavailable = false }: Readonly<{ children?: ReactNode; unavailable?: boolean }>) {
  return <Box inert={unavailable || undefined} aria-disabled={unavailable || undefined} sx={unavailable ? disabledSlotSx : undefined}>{children}</Box>;
}

function SurfaceState({ selected, unavailable, unavailableLabel = "Unavailable" }: Readonly<{ selected?: boolean; unavailable?: boolean; unavailableLabel?: string }>) {
  const label = unavailable ? unavailableLabel : selected ? "Selected" : null;
  return label ? <Typography component="span" variant="caption" data-pos-state={unavailable ? "unavailable" : "selected"}>{label}</Typography> : null;
}

export function PosRailDestination({
  label,
  icon,
  href,
  current = false,
  availability = "available",
  mobile = false,
  className,
  onClick,
}: Readonly<{
  label: string;
  icon: ReactNode;
  href?: string;
  current?: boolean;
  availability?: Availability;
  mobile?: boolean;
  className?: string;
  onClick?: () => void;
}>) {
  const unavailable = availability === "coming-soon";
  const content = (
    <>
      <span aria-hidden="true">{icon}</span>
      {mobile ? <span>{label}</span> : null}
      {mobile && unavailable ? <span>Coming soon</span> : null}
    </>
  );
  const common = {
    'aria-current': current ? 'page' as const : undefined,
    'aria-label': unavailable ? `${label} — Coming soon` : label,
    'data-current': current ? 'true' : 'false',
    'data-destination': label,
    'data-availability': availability,
    className,
    onClick
  };
  const control = href && !unavailable
    ? <Link {...common} href={href}>{content}</Link>
    : <button {...common} disabled={unavailable} type="button">{content}</button>;
  return unavailable && !mobile ? (
    <Tooltip title={`${label} — Coming soon`} placement="right">
      <span>{control}</span>
    </Tooltip>
  ) : (
    control
  );
}

export function PosBadge({
  children,
  tone = "neutral",
  label,
}: Readonly<{
  children: ReactNode;
  tone?: "neutral" | "success" | "warning" | "danger";
  label?: string;
}>) {
  const colors = {
    neutral: "text.secondary",
    success: "success.main",
    warning: "warning.main",
    danger: "error.main",
  } as const;
  return (
    <Typography
      component="span"
      aria-label={label}
      sx={{
        display: "inline-flex",
        maxWidth: "100%",
        px: 0.75,
        py: 0.25,
        border: "1px solid",
        borderColor: colors[tone],
        borderRadius: 1,
        color: colors[tone],
        fontSize: 10,
        fontWeight: 700,
        lineHeight: 1.2,
        overflowWrap: "anywhere",
      }}
    >
      {children}
    </Typography>
  );
}

export function CatalogItem({
  variant,
  image,
  title,
  metadata,
  price,
  badge,
  action,
  selected = false,
  unavailable = false,
  unavailableLabel,
}: Readonly<StaticState & {
  variant: "card" | "row";
  image?: ReactNode;
  title: string;
  metadata?: ReactNode;
  price: ReactNode;
  badge?: ReactNode;
  action?: ReactNode;
}>) {
  const content = (
    <Stack
      direction={variant === "row" ? "row" : "column"}
      spacing={1.25}
      minWidth={0}
    >
      <Box
        sx={{
          width: variant === "row" ? 42 : 44,
          height: variant === "row" ? 42 : 44,
          flex: "0 0 auto",
          overflow: "hidden",
          borderRadius: 1,
          backgroundColor: "background.surface3",
        }}
      >
        {image}
      </Box>
      <Stack minWidth={0} flex={1} spacing={0.25}>
        <Typography fontWeight={700} noWrap>
          {title}
        </Typography>
        {metadata ? (
          <Typography variant="body2" color="text.secondary" noWrap>
            {metadata}
          </Typography>
        ) : null}
        {badge}
        <SurfaceState selected={selected} unavailable={unavailable} unavailableLabel={unavailableLabel} />
      </Stack>
      <Stack
        direction="row"
        alignItems="center"
        gap={1}
        sx={{ flex: "0 0 auto" }}
      >
        <Typography fontWeight={700}>{price}</Typography>
        {action ? <ActionSlot unavailable={unavailable}>{action}</ActionSlot> : null}
      </Stack>
    </Stack>
  );
  const sx = {
    minWidth: 0,
    p: variant === "row" ? 1.5 : 1.75,
    ...(selected ? selectedSx : {}),
    ...(unavailable ? unavailableSx : {}),
  };
  return variant === "card" ? (
    <Card role="group" aria-label={title} aria-disabled={unavailable || undefined} sx={sx}>
      {content}
    </Card>
  ) : (
    <Paper role="group" aria-label={title} aria-disabled={unavailable || undefined} sx={sx}>
      {content}
    </Paper>
  );
}

export const ticketControlSize = {
  width: 28, height: 28, minWidth: 28, minHeight: 28,
  "@media (pointer: coarse), (max-width: 600px)": {
    width: 44, height: 44, minWidth: 44, minHeight: 44,
  },
};

export function QuantityStepper({
  value,
  decrementLabel,
  incrementLabel,
  onDecrement,
  onIncrement,
  decrementDisabled = false,
  incrementDisabled = false,
}: Readonly<{
  value: ReactNode;
  decrementLabel: string;
  incrementLabel: string;
  onDecrement: () => void;
  onIncrement: () => void;
  decrementDisabled?: boolean;
  incrementDisabled?: boolean;
}>) {
  return (
    <Stack
      direction="row"
      alignItems="center"
      aria-label="Quantity"
      sx={{
        border: "1px solid",
        borderColor: "divider",
        borderRadius: 1,
        width: "fit-content",
      }}
    >
      <IconButton
        aria-label={decrementLabel}
        disabled={decrementDisabled}
        onClick={onDecrement}
        size="small"
        sx={ticketControlSize}
      >
        <RemoveIcon />
      </IconButton>
      <Typography
        component="output"
        aria-live="polite"
        sx={{ minWidth: 28, textAlign: "center" }}
      >
        {value}
      </Typography>
      <IconButton
        aria-label={incrementLabel}
        disabled={incrementDisabled}
        onClick={onIncrement}
        size="small"
        sx={ticketControlSize}
      >
        <AddIcon />
      </IconButton>
    </Stack>
  );
}

export function ProviderChip({
  label,
  avatar,
  icon,
  selected,
  disabled = false,
  onChange,
  ariaLabel,
  dialog = false,
}: Readonly<{
  label: string;
  avatar?: ReactNode;
  icon?: ReactNode;
  selected: boolean;
  disabled?: boolean;
  onChange: () => void;
  ariaLabel?: string;
  dialog?: boolean;
}>) {
  return (
    <Chip
      component="button"
      label={label}
      avatar={avatar ? <Avatar aria-hidden="true">{avatar}</Avatar> : undefined}
      icon={
        icon ? (
          <Box component="span" aria-hidden="true">
            {icon}
          </Box>
        ) : undefined
      }
      disabled={disabled}
      onClick={onChange}
      aria-label={ariaLabel ?? label}
      aria-pressed={dialog ? undefined : selected}
      aria-haspopup={dialog ? "dialog" : undefined}
      color={selected && !dialog ? "primary" : "default"}
      sx={{
        minHeight: 44,
        maxWidth: "100%",
        ...(dialog ? { height: "auto", "& .MuiChip-label": {
          whiteSpace: "normal", overflowWrap: "anywhere", py: 0.5, lineHeight: 1.15
        } } : { "& .MuiChip-label": { overflow: "hidden", textOverflow: "ellipsis" } }),
      }}
    />
  );
}

export function TicketLine({
  title,
  thumbnail,
  metadata,
  amount,
  badge,
  provider,
  quantityControl,
  actions,
  correction,
  allowQuantityCorrection = false,
  selected = false,
  unavailable = false,
  unavailableLabel,
}: Readonly<StaticState & {
  title: string;
  thumbnail?: ReactNode;
  metadata?: ReactNode;
  amount: ReactNode;
  badge?: ReactNode;
  provider?: ReactNode;
  quantityControl?: ReactNode;
  actions?: ReactNode;
  correction?: ReactNode;
  allowQuantityCorrection?: boolean;
}>) {
  return (
    <Stack
      direction="row"
      gap={1.5}
      minWidth={0}
      aria-label={title}
      sx={{
        px: 1.25,
        py: 1,
        flexWrap: "wrap",
        borderBottom: "1px solid",
        borderColor: "divider",
        ...(selected ? selectedSx : {}),
        ...(unavailable && !correction ? unavailableSx : {}),
      }}
    >
      {thumbnail ? (
        <Box aria-hidden="true" sx={{ flex: "0 0 auto" }}>
          {thumbnail}
        </Box>
      ) : null}
      <Stack minWidth={0} flex={1} spacing={0.25}>
        <Typography fontWeight={700} sx={{ overflowWrap: "anywhere" }}>
          {title}
        </Typography>
        {metadata ? (
          <Typography
            variant="body2"
            color="text.secondary"
            sx={{ overflowWrap: "anywhere" }}
          >
            {metadata}
          </Typography>
        ) : null}
        {badge ? <Box sx={{ alignSelf: "flex-start" }}>{badge}</Box> : null}
        {provider}
        <SurfaceState selected={selected} unavailable={unavailable} unavailableLabel={unavailableLabel} />
      </Stack>
      <Stack
        alignItems="flex-end"
        sx={{ flex: "0 0 auto", minWidth: 0 }}
        gap={0.5}
      >
        <Stack direction="row" alignItems="center" gap={0.5}>
          <Typography fontWeight={700}>{amount}</Typography>
          {correction}
        </Stack>
        <ActionSlot unavailable={unavailable && !allowQuantityCorrection}>{quantityControl}</ActionSlot>
        {actions ? <ActionSlot unavailable={unavailable}>{actions}</ActionSlot> : null}
      </Stack>
    </Stack>
  );
}

export function TipSelector({
  label,
  options,
  value,
  onChange,
  disabled = false,
  sale = false,
}: Readonly<{
  label: string;
  options: SelectOption[];
  value: string | null;
  onChange: (value: string | null) => void;
  disabled?: boolean;
  sale?: boolean;
}>) {
  return (
    <ToggleButtonGroup
      exclusive
      value={value}
      onChange={(_event, next: string | null) => onChange(next)}
      aria-label={label}
      disabled={disabled}
      sx={{
        display: "grid",
        gridTemplateColumns: sale ? "repeat(4, minmax(0, 1fr))" : "repeat(auto-fit, minmax(88px, 1fr))",
        ...(sale ? { "@container (max-width: 319px)": { gridTemplateColumns: "repeat(2, minmax(0, 1fr))" } } : {}),
        gap: 1,
      }}
    >
      {options.map((option) => (
          <ToggleButton
            key={option.value}
            value={option.value}
            disabled={option.disabled}
            aria-label={
              option.detail ? `${option.label}, ${option.detail}` : option.label
            }
            sx={{
              minHeight: 44,
              border: "1px solid",
              borderColor: "divider",
              borderRadius: "10px !important",
              px: 1,
              ...(sale ? { minHeight: 50, py: 0.5, lineHeight: 1.3 } : {}),
              "&.Mui-selected": sale ? {
                borderColor: "success.main", backgroundColor: "successTint", color: "success.main",
                "&:hover": { backgroundColor: "successTint" },
              } : selectedSx,
            }}
          >
            <Stack>
              <span>{option.label}</span>
              {option.detail ? (
                <Typography variant="caption">{option.detail}</Typography>
              ) : null}
            </Stack>
          </ToggleButton>
      ))}
    </ToggleButtonGroup>
  );
}

export function EntityCard({
  title,
  avatar,
  subtitle,
  metadata,
  status,
  actions,
  selected = false,
  unavailable = false,
  unavailableLabel,
}: Readonly<StaticState & {
  title: string;
  avatar?: ReactNode;
  subtitle?: ReactNode;
  metadata: ReactNode;
  status?: ReactNode;
  actions?: ReactNode;
}>) {
  return (
    <Card
      aria-label={title}
      role="group"
      aria-disabled={unavailable || undefined}
      sx={staticCardSx(selected, unavailable)}
    >
      <CardContent>
        <Stack spacing={1.25}>
          <Stack direction="row" gap={1.25} minWidth={0}>
            {avatar ? <Avatar aria-hidden="true">{avatar}</Avatar> : null}
            <Stack minWidth={0} flex={1}>
              <Typography
                component="h3"
                fontWeight={700}
                sx={{ overflowWrap: "anywhere" }}
              >
                {title}
              </Typography>
              {subtitle ? (
                <Typography color="text.secondary">{subtitle}</Typography>
              ) : null}
            </Stack>
            {status}
          </Stack>
          <SurfaceState selected={selected} unavailable={unavailable} unavailableLabel={unavailableLabel} />
          <Box sx={{ overflowWrap: "anywhere" }}>{metadata}</Box>
          <ActionSlot unavailable={unavailable}>{actions}</ActionSlot>
        </Stack>
      </CardContent>
    </Card>
  );
}

export function PaymentMethodTile({
  value,
  label,
  detail,
  icon,
  selected,
  disabled = false,
  onChange,
}: Readonly<{
  value: string;
  label: string;
  detail?: string;
  icon?: ReactNode;
  selected: boolean;
  disabled?: boolean;
  onChange: (value: string) => void;
}>) {
  return (
    <ToggleButton
      value={value}
      selected={selected}
      disabled={disabled}
      onChange={() => onChange(value)}
      aria-label={detail ? `${label}, ${detail}` : label}
      sx={{
        minHeight: 96,
        minWidth: 0,
        borderRadius: "13px !important",
        border: "1px solid !important",
        ...(selected ? selectedSx : {}),
      }}
    >
      <Stack alignItems="flex-start" width="100%" gap={0.5}>
        {icon ? (
          <Box aria-hidden="true" sx={{ fontSize: 22 }}>
            {icon}
          </Box>
        ) : null}
        <Typography fontWeight={700}>{label}</Typography>
        {detail ? (
          <Typography variant="body2" color="text.secondary">
            {detail}
          </Typography>
        ) : null}
      </Stack>
    </ToggleButton>
  );
}

export function ParkedTicketCard({
  identifier,
  ageOrStatus,
  amount,
  metadata,
  actions,
  selected = false,
  unavailable = false,
  unavailableLabel,
}: Readonly<StaticState & {
  identifier: string;
  ageOrStatus: ReactNode;
  amount: ReactNode;
  metadata: ReactNode;
  actions?: ReactNode;
}>) {
  return (
    <Card
      aria-label={identifier}
      role="group"
      aria-disabled={unavailable || undefined}
      sx={staticCardSx(selected, unavailable)}
    >
      <CardContent>
        <Stack spacing={1}>
          <Stack direction="row" justifyContent="space-between" gap={1}>
            <Typography
              component="h3"
              fontWeight={700}
              sx={{ overflowWrap: "anywhere" }}
            >
              {identifier}
            </Typography>
            <Typography fontWeight={700} sx={{ flex: "0 0 auto" }}>
              {amount}
            </Typography>
          </Stack>
          <Typography color="text.secondary">{ageOrStatus}</Typography>
          <SurfaceState selected={selected} unavailable={unavailable} unavailableLabel={unavailableLabel} />
          <Box sx={{ overflowWrap: "anywhere" }}>{metadata}</Box>
          <ActionSlot unavailable={unavailable}>{actions}</ActionSlot>
        </Stack>
      </CardContent>
    </Card>
  );
}
