'use client';

import {
  Alert,
  Button,
  Chip,
  FormControl,
  InputLabel,
  Menu,
  MenuItem,
  Select,
  Stack
} from '@mui/material';
import { useEffect, useRef, useState } from 'react';
import { DialogCancelButton, DialogFrame } from '../../../components/ui/dialog-frame';
import { EmptyState } from '../../../components/ui/empty-state';
import { Field } from '../../../components/ui/field';
import { LoadingState } from '../../../components/ui/loading-state';
import { Toast } from '../../../components/ui/toast';
import { Panel } from '../../../components/ui/panel';
import { SearchField } from '../../../components/ui/search-field';
import {
  isMemberEmail,
  type MemberAdministrationItem,
  type MemberAdministrationPage,
  type MemberAdministrationQuery,
  type MemberRole,
  type MemberStatus
} from '../../../lib/member-administration-contracts';
import {
  addMemberAction,
  changeMemberRoleAction,
  deactivateMemberAction,
  loadMembersAction
} from './actions';
import styles from './members.module.css';

type Confirmation =
  | { kind: 'role'; member: MemberAdministrationItem; role: MemberRole }
  | { kind: 'remove'; member: MemberAdministrationItem };

const roleLabels: Record<MemberRole, string> = {
  Owner: 'Proprietário',
  Admin: 'Administrador',
  Member: 'Membro'
};

const statusLabels: Record<MemberStatus, string> = {
  Active: 'Ativo',
  Inactive: 'Inativo'
};

function dateLabel(value: string): { short: string; full: string } {
  const date = new Date(value);
  return {
    short: new Intl.DateTimeFormat('pt-BR', { dateStyle: 'medium' }).format(date),
    full: new Intl.DateTimeFormat('pt-BR', { dateStyle: 'full', timeStyle: 'short' }).format(date)
  };
}

function MemberIdentity({ member }: Readonly<{ member: MemberAdministrationItem }>) {
  return (
    <div className={styles.memberIdentity}>
      <strong title={member.displayName}>{member.displayName}</strong>
      <span title={member.email ?? undefined}>{member.email ?? 'E-mail indisponível'}</span>
    </div>
  );
}

function RoleChip({ role }: Readonly<{ role: MemberRole }>) {
  return <Chip className={styles.roleChip} label={roleLabels[role]} size="small" />;
}

function StatusChip({ status }: Readonly<{ status: MemberStatus }>) {
  return (
    <Chip
      className={`${styles.statusChip} ${status === 'Active' ? styles.activeChip : styles.inactiveChip}`}
      label={statusLabels[status]}
      size="small"
    />
  );
}

export function MemberAdministrationClient({
  initialLoadFailed,
  initialPage,
  viewerRole
}: Readonly<{
  initialLoadFailed: boolean;
  initialPage: MemberAdministrationPage | null;
  viewerRole: Extract<MemberRole, 'Owner' | 'Admin'>;
}>) {
  const [pageData, setPageData] = useState(initialPage);
  const [loading, setLoading] = useState(false);
  const [loadError, setLoadError] = useState(initialLoadFailed);
  const [scopeDenied, setScopeDenied] = useState(false);
  const [searchInput, setSearchInput] = useState('');
  const [searchError, setSearchError] = useState('');
  const [query, setQuery] = useState<MemberAdministrationQuery>({ page: 1, search: '', status: 'Active' });
  const [announcement, setAnnouncement] = useState('');
  const [successMessage, setSuccessMessage] = useState('');
  const [blockingMessage, setBlockingMessage] = useState('');
  const [addOpen, setAddOpen] = useState(false);
  const [addEmail, setAddEmail] = useState('');
  const [addError, setAddError] = useState('');
  const [addPending, setAddPending] = useState(false);
  const [menuAnchor, setMenuAnchor] = useState<HTMLElement | null>(null);
  const [menuMember, setMenuMember] = useState<MemberAdministrationItem | null>(null);
  const [confirmation, setConfirmation] = useState<Confirmation | null>(null);
  const [confirmationError, setConfirmationError] = useState('');
  const [confirmationPending, setConfirmationPending] = useState(false);
  const loadSequence = useRef(0);
  const addButton = useRef<HTMLButtonElement>(null);
  const addEmailField = useRef<HTMLInputElement>(null);
  const addAlert = useRef<HTMLDivElement>(null);
  const actionTrigger = useRef<HTMLElement | null>(null);
  const rosterAlert = useRef<HTMLDivElement>(null);
  const rosterHeading = useRef<HTMLHeadingElement>(null);

  const focusRosterAlert = () => window.requestAnimationFrame(() => rosterAlert.current?.focus());

  async function refresh(next: MemberAdministrationQuery, keepBlockingMessage = false) {
    const sequence = ++loadSequence.current;
    setLoading(true);
    setLoadError(false);
    setScopeDenied(false);
    setSuccessMessage('');
    setPageData(null);
    if (!keepBlockingMessage) setBlockingMessage('');
    const result = await loadMembersAction(next);
    if (sequence !== loadSequence.current) return;
    setLoading(false);
    if (result.outcome === 'accepted') {
      setPageData(result.data);
      setQuery(next);
      setAnnouncement(`${result.data.totalCount} ${result.data.totalCount === 1 ? 'membro encontrado' : 'membros encontrados'}.`);
      if (keepBlockingMessage) focusRosterAlert();
      return;
    }
    if (result.outcome === 'forbidden') {
      setScopeDenied(true);
      setBlockingMessage('');
      focusRosterAlert();
      return;
    }
    setLoadError(true);
    focusRosterAlert();
  }

  function submitSearch(event: React.FormEvent) {
    event.preventDefault();
    const search = searchInput.trim();
    if (search.length === 1) {
      setSearchError('Digite pelo menos 2 caracteres.');
      return;
    }
    setSearchError('');
    void refresh({ ...query, page: 1, search });
  }

  function clearSearch() {
    setSearchInput('');
    setSearchError('');
    void refresh({ page: 1, search: '', status: 'Active' });
  }

  function changeStatus(status: MemberStatus) {
    void refresh({ ...query, page: 1, status });
  }

  function openAddDialog() {
    setSuccessMessage('');
    setAddEmail('');
    setAddError('');
    setAddOpen(true);
    window.setTimeout(() => addEmailField.current?.focus(), 0);
  }

  function closeAddDialog() {
    if (addPending) return;
    setAddOpen(false);
    setAddError('');
    window.requestAnimationFrame(() => addButton.current?.focus());
  }

  async function submitAdd(event: React.FormEvent) {
    event.preventDefault();
    const email = addEmail.trim();
    if (!isMemberEmail(email)) {
      setAddError('Digite um e-mail válido.');
      window.requestAnimationFrame(() => addEmailField.current?.focus());
      return;
    }
    setAddPending(true);
    setAddError('');
    const result = await addMemberAction(email);
    setAddPending(false);
    if (result.outcome === 'accepted') {
      setAddOpen(false);
      setSearchInput('');
      await refresh({ page: 1, search: '', status: 'Active' });
      setSuccessMessage('Member added.');
      window.requestAnimationFrame(() => addButton.current?.focus());
      return;
    }
    if (result.outcome === 'forbidden') {
      setAddOpen(false);
      setPageData(null);
      setScopeDenied(true);
      setAnnouncement('');
      focusRosterAlert();
      return;
    }
    setAddError(result.outcome === 'unavailable'
      ? 'Esta conta não pode ser adicionada a este negócio. Ela pode já ser membro ou estar indisponível.'
      : 'Não foi possível adicionar o membro. Tente novamente.');
    window.requestAnimationFrame(() => addAlert.current?.focus());
  }

  function openActions(event: React.MouseEvent<HTMLElement>, member: MemberAdministrationItem) {
    actionTrigger.current = event.currentTarget;
    setMenuAnchor(event.currentTarget);
    setMenuMember(member);
  }

  function closeActions(restoreFocus = true) {
    setMenuAnchor(null);
    setMenuMember(null);
    if (restoreFocus) window.requestAnimationFrame(() => actionTrigger.current?.focus());
  }

  function requestRole(role: MemberRole) {
    if (!menuMember) return;
    setConfirmation({ kind: 'role', member: menuMember, role });
    setConfirmationError('');
    closeActions(false);
  }

  function requestRemoval() {
    if (!menuMember) return;
    setConfirmation({ kind: 'remove', member: menuMember });
    setConfirmationError('');
    closeActions(false);
  }

  function closeConfirmation(focus = true) {
    if (confirmationPending) return;
    setConfirmation(null);
    setConfirmationError('');
    if (focus) window.requestAnimationFrame(() => actionTrigger.current?.focus());
  }

  async function submitConfirmation() {
    if (!confirmation) return;
    setConfirmationPending(true);
    setConfirmationError('');
    const result = confirmation.kind === 'role'
      ? await changeMemberRoleAction({
          membershipId: confirmation.member.membershipId,
          expectedVersion: confirmation.member.version,
          role: confirmation.role
        })
       : await deactivateMemberAction({
           membershipId: confirmation.member.membershipId,
           expectedVersion: confirmation.member.version
         });
    setConfirmationPending(false);
    if (result.outcome === 'accepted') {
      setConfirmation(null);
      await refresh(query);
      const success = confirmation.kind === 'role' ? 'Função atualizada.' : 'Membro removido.';
      setSuccessMessage(success);
      const trigger = actionTrigger.current;
      window.requestAnimationFrame(() => {
        if (trigger?.isConnected) trigger.focus();
        else rosterHeading.current?.focus();
      });
      return;
    }
    if (result.outcome === 'forbidden') {
      setConfirmation(null);
      setPageData(null);
      setScopeDenied(true);
      setAnnouncement('');
      focusRosterAlert();
      return;
    }
    if (result.outcome === 'conflict' || result.outcome === 'final-owner') {
      setConfirmation(null);
      setPageData(null);
      const base = 'Os membros foram alterados em outro lugar. A lista foi atualizada; revise antes de tentar novamente.';
      setBlockingMessage(result.outcome === 'final-owner'
        ? `${base} Todo negócio ativo deve manter pelo menos um Proprietário.`
        : base);
      await refresh({ ...query, page: 1 }, true);
      return;
    }
    setConfirmationError('Não foi possível concluir a alteração. Tente novamente ou cancele.');
  }

  const canAct = (member: MemberAdministrationItem) => member.status === 'Active' &&
    (viewerRole === 'Owner' || viewerRole === 'Admin' && member.role === 'Member');
  const totalPages = pageData ? Math.max(1, Math.ceil(pageData.totalCount / pageData.pageSize)) : 1;
  const noMatches = Boolean(pageData && pageData.items.length === 0 && query.search);
  const confirmationWarnsOwner = confirmation?.member.role === 'Owner' ||
    confirmation?.kind === 'role' && confirmation.role === 'Owner';

  return (
    <section className={styles.root} aria-labelledby="member-roster-title">
      <Panel sx={{ p: { xs: 2, md: 3 } }}>
        <div className={styles.panelHeader}>
          <div>
            <h2 id="member-roster-title" ref={rosterHeading} tabIndex={-1}>Membros do negócio</h2>
            <p>{pageData ? `${pageData.totalCount} ${pageData.totalCount === 1 ? 'resultado' : 'resultados'}` : 'Lista autorizada e atualizada pelo servidor'}</p>
          </div>
          <Button
            className={styles.addButton}
            disabled={scopeDenied}
            onClick={openAddDialog}
            ref={addButton}
            variant="contained">
            Adicionar membro
          </Button>
        </div>

        <form className={styles.toolbar} onSubmit={submitSearch}>
          <div className={styles.searchField}>
            <SearchField
              autoComplete="off"
              aria-invalid={searchError ? true : undefined}
              aria-describedby={searchError ? 'member-search-error' : undefined}
              label="Pesquisar membros"
              placeholder="Pesquise por nome ou e-mail…"
              maxLength={100}
              onChange={event => setSearchInput(event.target.value)}
              value={searchInput}
            />
            {searchError ? <p id="member-search-error" className={styles.searchError} role="alert">{searchError}</p> : null}
          </div>
          <Button className={styles.searchButton} disabled={loading || scopeDenied} type="submit" variant="outlined">
            Pesquisar
          </Button>
          <FormControl className={styles.statusField} size="small">
            <InputLabel id="member-status-label">Status</InputLabel>
            <Select
              disabled={loading || scopeDenied}
              label="Status"
              labelId="member-status-label"
              onChange={event => changeStatus(event.target.value as MemberStatus)}
              value={query.status}>
              <MenuItem value="Active">Ativos</MenuItem>
              <MenuItem value="Inactive">Inativos</MenuItem>
            </Select>
          </FormControl>
        </form>

        <div className={styles.liveRegion} aria-live="polite" aria-atomic="true">{announcement}</div>

        <Toast message={successMessage} onClose={() => setSuccessMessage('')} />

        {blockingMessage ? (
          <Alert ref={rosterAlert} severity="warning" role="alert" tabIndex={-1}>{blockingMessage}</Alert>
        ) : null}
        {scopeDenied ? (
          <Alert ref={rosterAlert} severity="error" role="alert" tabIndex={-1}>
            Não foi possível confirmar seu acesso. Volte ao painel e entre novamente nesta área.
          </Alert>
        ) : null}
        {loadError ? (
          <Stack spacing={1.5}>
            <Alert ref={rosterAlert} severity="error" role="alert" tabIndex={-1}>
              Não foi possível carregar os membros. Tente novamente.
            </Alert>
            <Button onClick={() => void refresh(query)} variant="outlined">Tentar novamente</Button>
          </Stack>
        ) : null}

        <div className={styles.rosterRegion} aria-busy={loading || undefined}>
          {loading ? <LoadingState label="Carregando membros…" /> : null}
          {!loading && pageData && pageData.items.length > 0 ? (
            <>
              <div className={styles.desktopTable}>
                <table>
                  <caption>Lista de membros autorizados do negócio atual</caption>
                  <thead>
                    <tr>
                      <th scope="col">Membro</th>
                      <th scope="col">Função</th>
                      <th scope="col">Status</th>
                      <th scope="col">Adicionado</th>
                      <th scope="col">Ações</th>
                    </tr>
                  </thead>
                  <tbody>
                    {pageData.items.map(member => {
                      const added = dateLabel(member.createdAtUtc);
                      return (
                        <tr key={member.membershipId}>
                          <th scope="row"><MemberIdentity member={member} /></th>
                          <td><RoleChip role={member.role} /></td>
                          <td><StatusChip status={member.status} /></td>
                          <td><time dateTime={member.createdAtUtc} title={added.full}>{added.short}</time></td>
                          <td>
                            {canAct(member) ? (
                              <Button
                                aria-label={`Ações para ${member.displayName}`}
                                className={styles.actionButton}
                                onClick={event => openActions(event, member)}
                                variant="text">
                                Ações
                              </Button>
                            ) : <span className={styles.noAction}>Sem ações</span>}
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>

              <ul className={styles.mobileList} aria-label="Membros autorizados">
                {pageData.items.map(member => {
                  const added = dateLabel(member.createdAtUtc);
                  return (
                    <li key={member.membershipId}>
                      <article>
                        <MemberIdentity member={member} />
                        <div className={styles.cardMeta}>
                          <RoleChip role={member.role} />
                          <StatusChip status={member.status} />
                        </div>
                        <time dateTime={member.createdAtUtc} title={added.full}>Adicionado em {added.short}</time>
                        {canAct(member) ? (
                          <Button
                            aria-label={`Ações para ${member.displayName}`}
                            className={styles.mobileActionButton}
                            onClick={event => openActions(event, member)}
                            variant="outlined">
                            Ações
                          </Button>
                        ) : null}
                      </article>
                    </li>
                  );
                })}
              </ul>
            </>
          ) : null}

          {!loading && pageData && pageData.items.length === 0 ? (
            <div className={styles.emptyState}>
              <EmptyState
                title={noMatches ? 'Nenhum membro encontrado' : query.status === 'Active' ? 'Nenhum membro ativo' : 'Nenhum membro inativo'}
                description={noMatches
                  ? 'A pesquisa e o filtro atuais não retornaram resultados.'
                  : query.status === 'Active'
                    ? 'Ainda não há membros ativos nesta lista autorizada.'
                    : 'Não há membros inativos nesta lista autorizada.'}
              />
              {noMatches ? <Button onClick={clearSearch} variant="outlined">Limpar pesquisa</Button> : null}
            </div>
          ) : null}
        </div>

        {pageData ? (
          <nav className={styles.pagination} aria-label="Paginação de membros">
            <Button
              disabled={loading || pageData.page <= 1}
              onClick={() => void refresh({ ...query, page: pageData.page - 1 })}
              variant="outlined">
              Anterior
            </Button>
            <span>Página {pageData.page} de {totalPages}</span>
            <Button
              disabled={loading || pageData.page >= totalPages}
              onClick={() => void refresh({ ...query, page: pageData.page + 1 })}
              variant="outlined">
              Próxima
            </Button>
          </nav>
        ) : null}
      </Panel>

      <Menu
        anchorEl={menuAnchor}
        open={Boolean(menuAnchor)}
        onClose={() => closeActions()}
        MenuListProps={{ 'aria-label': menuMember ? `Ações para ${menuMember.displayName}` : 'Ações do membro' }}>
        {viewerRole === 'Owner' && menuMember ? (['Owner', 'Admin', 'Member'] as const)
          .filter(role => role !== menuMember.role)
          .map(role => <MenuItem key={role} onClick={() => requestRole(role)}>Tornar {roleLabels[role]}</MenuItem>) : null}
        {menuMember && (viewerRole === 'Owner' || menuMember.role === 'Member') ? (
          <MenuItem className={styles.removeMenuItem} onClick={requestRemoval}>Remover membro</MenuItem>
        ) : null}
      </Menu>

      <DialogFrame
        actions={<>
          <DialogCancelButton disabled={addPending} onClick={closeAddDialog}>Cancelar</DialogCancelButton>
          <Button disabled={addPending || !isMemberEmail(addEmail.trim())} type="submit" variant="contained" form="add-member-form">
            {addPending ? 'Adicionando…' : 'Adicionar membro'}
          </Button>
        </>}
        closeDisabled={addPending}
        closeLabel="Fechar diálogo de adicionar membro"
        compact
        narrowActionOrder="source"
        onClose={closeAddDialog}
        open={addOpen}
        stackActions
        title="Adicionar membro">
        <form id="add-member-form" onSubmit={submitAdd}>
          <Stack spacing={2}>
            <p className={styles.dialogCopy}>Conceda acesso de Membro a uma conta ativa já existente neste negócio.</p>
            <Field stacked
              autoComplete="email"
              disabled={addPending}
              inputRef={addEmailField}
              label="E-mail"
              onChange={event => setAddEmail(event.target.value)}
              required
              slotProps={{ htmlInput: { maxLength: 320 } }}
              type="email"
              value={addEmail}
            />
            <div className={styles.lockedRole}>
              <span>Função</span>
              <RoleChip role="Member" />
            </div>
            <div aria-live="polite">{addPending ? 'Adicionando membro…' : null}</div>
            {addError ? <Alert ref={addAlert} severity="error" role="alert" tabIndex={-1}>{addError}</Alert> : null}
          </Stack>
        </form>
      </DialogFrame>

      <DialogFrame
        actions={<>
          <DialogCancelButton disabled={confirmationPending} onClick={() => closeConfirmation()}>Cancelar</DialogCancelButton>
          <Button
            className={confirmation?.kind === 'remove' ? styles.dangerButton : undefined}
            disabled={confirmationPending}
            onClick={() => void submitConfirmation()}
            variant="contained">
            {confirmationPending ? 'Salvando…' : confirmation?.kind === 'remove' ? 'Remover membro' : 'Alterar função'}
          </Button>
        </>}
        closeDisabled={confirmationPending}
        closeLabel="Fechar confirmação"
        compact
        narrowActionOrder="source"
        onClose={() => closeConfirmation()}
        open={Boolean(confirmation)}
        stackActions
        title={confirmation
          ? confirmation.kind === 'remove'
            ? `Remover ${confirmation.member.displayName}?`
            : `Tornar ${confirmation.member.displayName} ${roleLabels[confirmation.role]}?`
          : 'Confirmar alteração'}>
        {confirmation ? (
          <Stack spacing={2}>
            <p className={styles.dialogCopy}>
              {confirmation.kind === 'remove'
                ? 'O acesso desta pessoa será desativado somente neste negócio. Um administrador autorizado poderá restaurá-lo depois.'
                : `A função neste negócio será alterada de ${roleLabels[confirmation.member.role]} para ${roleLabels[confirmation.role]}.`}
            </p>
            {confirmationWarnsOwner ? (
              <Alert severity="warning">
                Todo negócio ativo deve manter um Proprietário. O servidor impedirá uma alteração que deixe o negócio sem Proprietário ativo.
              </Alert>
            ) : null}
            {confirmationError ? <Alert severity="error" role="alert">{confirmationError}</Alert> : null}
          </Stack>
        ) : null}
      </DialogFrame>
    </section>
  );
}
