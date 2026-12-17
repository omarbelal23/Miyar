import React, { useCallback, useEffect, useState } from 'react';
import { api } from './client';
import type { Department, Paged, Role, User } from './types';
import { useLanguage } from './i18n';
import { formatDateTime, formatNumber } from './format';
import {
  Card,
  EmptyState,
  ErrorNote,
  Field,
  Loading,
  Modal,
  Notice,
  PageHeader,
  Pager
} from './ui';

const PAGE_SIZE = 10;

interface Draft {
  id: number | null;
  fullName: string;
  email: string;
  password: string;
  role: Role;
  departmentId: string;
  isActive: boolean;
}

const EMPTY: Draft = {
  id: null,
  fullName: '',
  email: '',
  password: '',
  role: 'User',
  departmentId: '',
  isActive: true
};

export default function Users() {
  const { t, lang, pick } = useLanguage();

  const [data, setData] = useState<Paged<User> | null>(null);
  const [departments, setDepartments] = useState<Department[]>([]);
  const [search, setSearch] = useState('');
  const [department, setDepartment] = useState('');
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<unknown>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const [draft, setDraft] = useState<Draft | null>(null);
  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState<unknown>(null);

  const [resetting, setResetting] = useState<User | null>(null);
  const [newPassword, setNewPassword] = useState('');
  const [resetBusy, setResetBusy] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      setData(
        await api.listUsers({
          search: search || undefined,
          departmentId: department ? Number(department) : undefined,
          page,
          pageSize: PAGE_SIZE
        })
      );
    } catch (caught) {
      setError(caught);
    } finally {
      setLoading(false);
    }
  }, [search, department, page]);

  useEffect(() => {
    void load();
  }, [load]);

  useEffect(() => {
    api
      .listDepartments()
      .then(setDepartments)
      .catch(() => setDepartments([]));
  }, []);

  const openCreate = () => {
    setFormError(null);
    setDraft({ ...EMPTY });
  };

  const openEdit = (user: User) => {
    setFormError(null);
    setDraft({
      id: user.id,
      fullName: user.fullName,
      email: user.email,
      password: '',
      role: user.role,
      departmentId: user.departmentId ? String(user.departmentId) : '',
      isActive: user.isActive
    });
  };

  const save = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!draft) return;
    setSaving(true);
    setFormError(null);
    try {
      if (draft.id === null) {
        await api.createUser({
          fullName: draft.fullName.trim(),
          email: draft.email.trim(),
          password: draft.password,
          role: draft.role,
          departmentId: draft.departmentId ? Number(draft.departmentId) : null
        });
      } else {
        await api.updateUser(draft.id, {
          fullName: draft.fullName.trim(),
          email: draft.email.trim(),
          role: draft.role,
          departmentId: draft.departmentId ? Number(draft.departmentId) : null,
          isActive: draft.isActive
        });
      }
      setNotice(t('action.save'));
      setDraft(null);
      await load();
    } catch (caught) {
      setFormError(caught);
    } finally {
      setSaving(false);
    }
  };

  const resetPassword = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!resetting) return;
    setResetBusy(true);
    setFormError(null);
    try {
      await api.resetUserPassword(resetting.id, { newPassword });
      setResetting(null);
      setNewPassword('');
      setNotice(t('users.resetDone'));
    } catch (caught) {
      setFormError(caught);
    } finally {
      setResetBusy(false);
    }
  };

  const draftValid = draft
    ? draft.fullName.trim() &&
      draft.email.trim() &&
      (draft.id !== null || draft.password.length >= 8)
    : false;

  return (
    <>
      <PageHeader
        title={t('users.title')}
        lead={t('users.lead', { n: formatNumber(data?.totalCount ?? 0, lang) })}
        actions={
          <button type="button" className="btn btn-primary" onClick={openCreate}>
            {t('users.new')}
          </button>
        }
      />

      {notice ? <Notice tone="success">{notice}</Notice> : null}
      {error ? <ErrorNote error={error} onRetry={() => void load()} /> : null}

      <Card>
        <div className="filters">
          <div className="filter filter-grow">
            <input
              className="input"
              type="search"
              placeholder={t('users.search')}
              value={search}
              onChange={(event) => {
                setSearch(event.target.value);
                setPage(1);
              }}
              aria-label={t('users.name')}
            />
          </div>
          <div className="filter">
            <select
              className="input"
              value={department}
              onChange={(event) => {
                setDepartment(event.target.value);
                setPage(1);
              }}
              aria-label={t('users.department')}
            >
              <option value="">{t('equip.allDepartments')}</option>
              {departments.map((item) => (
                <option key={item.id} value={String(item.id)}>
                  {pick(item.nameAr, item.nameEn)}
                </option>
              ))}
            </select>
          </div>
        </div>

        {loading ? <Loading /> : null}

        {!loading && data ? (
          data.items.length === 0 ? (
            <EmptyState title={t('users.empty')} />
          ) : (
            <>
              <div className="table-wrap">
                <table className="table">
                  <thead>
                    <tr>
                      <th>{t('users.name')}</th>
                      <th>{t('users.role')}</th>
                      <th>{t('users.department')}</th>
                      <th>{t('users.lastLogin')}</th>
                      <th>{t('users.active')}</th>
                      <th aria-hidden="true" />
                    </tr>
                  </thead>
                  <tbody>
                    {data.items.map((user) => (
                      <tr key={user.id}>
                        <td data-label={t('users.name')}>
                          <span className="cell-strong">{user.fullName}</span>
                          <span className="tiny muted mono block" dir="ltr">
                            {user.email}
                          </span>
                        </td>
                        <td data-label={t('users.role')}>
                          <span className={`pill ${user.role === 'Admin' ? 'pill-admin' : 'pill-on'}`}>
                            {pick(user.roleAr, user.roleEn)}
                          </span>
                        </td>
                        <td data-label={t('users.department')}>
                          {user.departmentId ? pick(user.departmentNameAr, user.departmentNameEn) : '—'}
                        </td>
                        <td data-label={t('users.lastLogin')} className="tiny">
                          {user.lastLoginAtUtc ? formatDateTime(user.lastLoginAtUtc, lang) : t('users.never')}
                        </td>
                        <td data-label={t('users.active')}>
                          <span className={`pill ${user.isActive ? 'pill-on' : 'pill-off'}`}>
                            {user.isActive ? t('users.active') : t('dept.inactive')}
                          </span>
                        </td>
                        <td className="cell-actions">
                          <button type="button" className="btn btn-ghost btn-sm" onClick={() => openEdit(user)}>
                            {t('action.edit')}
                          </button>
                          <button
                            type="button"
                            className="btn btn-ghost btn-sm"
                            onClick={() => {
                              setFormError(null);
                              setNewPassword('');
                              setResetting(user);
                            }}
                          >
                            {t('action.resetPassword')}
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <Pager
                page={data.page}
                pageSize={data.pageSize}
                totalCount={data.totalCount}
                onPage={setPage}
              />
            </>
          )
        ) : null}
      </Card>

      <Modal
        open={draft !== null}
        title={draft?.id ? t('users.edit') : t('users.new')}
        onClose={() => setDraft(null)}
        footer={
          <>
            <button type="button" className="btn btn-ghost" onClick={() => setDraft(null)}>
              {t('action.cancel')}
            </button>
            <button type="submit" form="user-form" className="btn btn-primary" disabled={saving || !draftValid}>
              {saving ? t('common.saving') : t('action.save')}
            </button>
          </>
        }
      >
        {draft ? (
          <form id="user-form" onSubmit={save} className="form-grid">
            {formError ? (
              <div className="span-all">
                <ErrorNote error={formError} />
              </div>
            ) : null}

            <Field label={t('users.name')} required>
              <input
                className="input"
                value={draft.fullName}
                onChange={(event) => setDraft({ ...draft, fullName: event.target.value })}
                required
              />
            </Field>

            <Field label={t('users.email')} required>
              <input
                className="input"
                type="email"
                dir="ltr"
                value={draft.email}
                onChange={(event) => setDraft({ ...draft, email: event.target.value })}
                required
              />
            </Field>

            {draft.id === null ? (
              <Field label={t('users.password')} hint={t('users.passwordHint')} required>
                <input
                  className="input"
                  type="password"
                  dir="ltr"
                  value={draft.password}
                  onChange={(event) => setDraft({ ...draft, password: event.target.value })}
                  required
                />
              </Field>
            ) : null}

            <Field label={t('users.role')} required>
              <select
                className="input"
                value={draft.role}
                onChange={(event) => setDraft({ ...draft, role: event.target.value as Role })}
              >
                <option value="User">{t('common.user')}</option>
                <option value="Admin">{t('common.admin')}</option>
              </select>
            </Field>

            <Field label={t('users.department')}>
              <select
                className="input"
                value={draft.departmentId}
                onChange={(event) => setDraft({ ...draft, departmentId: event.target.value })}
              >
                <option value="">—</option>
                {departments.map((item) => (
                  <option key={item.id} value={String(item.id)}>
                    {pick(item.nameAr, item.nameEn)}
                  </option>
                ))}
              </select>
            </Field>

            {draft.id !== null ? (
              <label className="check-row">
                <input
                  type="checkbox"
                  checked={draft.isActive}
                  onChange={(event) => setDraft({ ...draft, isActive: event.target.checked })}
                />
                <span>{t('users.active')}</span>
              </label>
            ) : null}
          </form>
        ) : null}
      </Modal>

      <Modal
        open={resetting !== null}
        title={t('users.resetTitle')}
        onClose={() => setResetting(null)}
        footer={
          <>
            <button type="button" className="btn btn-ghost" onClick={() => setResetting(null)}>
              {t('action.cancel')}
            </button>
            <button
              type="submit"
              form="reset-form"
              className="btn btn-primary"
              disabled={resetBusy || newPassword.length < 8}
            >
              {resetBusy ? t('common.saving') : t('action.save')}
            </button>
          </>
        }
      >
        <form id="reset-form" onSubmit={resetPassword} className="form-grid">
          {formError ? (
            <div className="span-all">
              <ErrorNote error={formError} />
            </div>
          ) : null}
          <div className="span-all">
            <p className="cell-strong">{resetting?.fullName}</p>
            <p className="tiny muted mono" dir="ltr">
              {resetting?.email}
            </p>
          </div>
          <Field label={t('users.password')} hint={t('users.passwordHint')} required>
            <input
              className="input"
              type="password"
              dir="ltr"
              value={newPassword}
              onChange={(event) => setNewPassword(event.target.value)}
              required
            />
          </Field>
        </form>
      </Modal>
    </>
  );
}
