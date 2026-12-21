import React, { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api } from './client';
import { useLanguage } from './i18n';
import { Card, ErrorNote, Field, Loading, Modal, Notice, PageHeader } from './ui';
import type { Department, Paged, Role, User } from './types';

const EMPTY_FORM = {
  fullName: '',
  username: '',
  password: '',
  role: 'User' as Role,
  departmentId: '',
  address: '',
  hireYear: ''
};

export default function Users() {
  const { t, pick } = useLanguage();
  const navigate = useNavigate();

  const [data, setData] = useState<Paged<User> | null>(null);
  const [departments, setDepartments] = useState<Department[]>([]);
  const [search, setSearch] = useState('');
  const [departmentId, setDepartmentId] = useState('');
  const [error, setError] = useState<unknown>(null);
  const [loading, setLoading] = useState(true);
  const [creating, setCreating] = useState(false);
  const [saving, setSaving] = useState(false);
  const [form, setForm] = useState(EMPTY_FORM);
  const [formError, setFormError] = useState<unknown>(null);
  const [created, setCreated] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const page = await api.listUsers({
        search: search.trim() || undefined,
        departmentId: departmentId ? Number(departmentId) : undefined,
        page: 1,
        pageSize: 200
      });
      setData(page);
      setError(null);
    } catch (caught) {
      setError(caught);
    } finally {
      setLoading(false);
    }
  }, [search, departmentId]);

  useEffect(() => {
    api.listDepartments().then(setDepartments).catch(() => setDepartments([]));
  }, []);

  useEffect(() => {
    const timer = window.setTimeout(load, search ? 220 : 0);
    return () => window.clearTimeout(timer);
  }, [load, search]);

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setSaving(true);
    setFormError(null);
    try {
      const user = await api.createUser({
        fullName: form.fullName.trim(),
        username: form.username.trim(),
        password: form.password,
        role: form.role,
        departmentId: form.role === 'Admin' ? null : form.departmentId ? Number(form.departmentId) : null,
        address: form.address.trim() || null,
        hireYear: form.hireYear ? Number(form.hireYear) : null
      });
      setCreating(false);
      setForm(EMPTY_FORM);
      setCreated(user.username);
      await load();
      window.setTimeout(() => setCreated(null), 6000);
    } catch (caught) {
      setFormError(caught);
    } finally {
      setSaving(false);
    }
  };

  const users = data?.items ?? [];

  return (
    <div className="page page-users">
      <PageHeader
        title={t('users.title')}
        lead={t('users.leadDetail')}
        actions={
          <button type="button" className="btn btn-primary btn-lg" onClick={() => setCreating(true)}>
            <span aria-hidden="true" className="btn-plus">+</span>
            {t('users.new')}
          </button>
        }
      />

      {created ? (
        <div className="toast toast-success" role="status">
          {t('users.created')}
          <b>{created}</b>
        </div>
      ) : null}

      <Card className="filters-card">
        <div className="filters">
          <input
            type="search"
            className="input"
            value={search}
            onChange={(event) => setSearch(event.target.value)}
            placeholder={t('users.search')}
            aria-label={t('action.search')}
          />
          <select
            className="input"
            value={departmentId}
            onChange={(event) => setDepartmentId(event.target.value)}
            aria-label={t('users.department')}
          >
            <option value="">{t('users.allDepartments')}</option>
            {departments.map((department) => (
              <option key={department.id} value={department.id}>
                {pick(department.nameAr, department.nameEn)}
              </option>
            ))}
          </select>
          <span className="filters-count">
            {data ? t('users.count', { n: data.totalCount }) : '—'}
          </span>
        </div>
      </Card>

      {error ? <ErrorNote error={error} onRetry={load} /> : null}

      {loading && !data ? (
        <Loading label={t('users.loading')} />
      ) : (
        <div className="user-grid">
          {users.map((user, index) => (
            <button
              type="button"
              key={user.id}
              className="user-card"
              style={{ animationDelay: `${Math.min(index, 12) * 28}ms` }}
              onClick={() => navigate(`/users/${user.id}`)}
            >
              <span className="user-avatar" aria-hidden="true">
                {user.fullName.trim().charAt(0)}
              </span>
              <span className="user-body">
                <span className="user-name">{user.fullName}</span>
                <span className="user-sub">@{user.username}</span>
                <span className="user-dept">
                  {user.departmentNameAr || user.departmentNameEn
                    ? pick(user.departmentNameAr, user.departmentNameEn)
                    : t('users.allDepartments')}
                </span>
              </span>
              <span className="user-tags">
                <span className={`tag ${user.role === 'Admin' ? 'tag-admin' : ''}`}>
                  {pick(user.roleAr, user.roleEn)}
                </span>
                {!user.isActive ? <span className="tag tag-off">{t('users.disabled')}</span> : null}
                <span className={`tag ${user.hasComplaints ? 'tag-warn' : 'tag-ok'}`}>
                  {user.hasComplaints
                    ? t('users.complaintCount', { n: user.complaintCount })
                    : t('users.noComplaints')}
                </span>
              </span>
            </button>
          ))}
          {users.length === 0 && !loading ? (
            <p className="empty">{t('users.noMatch')}</p>
          ) : null}
        </div>
      )}

      {creating ? (
        <Modal open title={t('users.new')} onClose={() => setCreating(false)}>
          <form className="form-grid" onSubmit={submit}>
            {formError ? <ErrorNote error={formError} /> : null}
            <Field label={t('users.name')} required>
              <input
                className="input"
                value={form.fullName}
                onChange={(event) => setForm({ ...form, fullName: event.target.value })}
                required
                autoFocus
              />
            </Field>
            <Field label={t('users.username')} hint={t('users.usernameHint')} required>
              <input
                className="input"
                value={form.username}
                onChange={(event) => setForm({ ...form, username: event.target.value })}
                required
                autoComplete="off"
                dir="ltr"
              />
            </Field>
            <Field label={t('users.password')} hint={t('users.passwordHint')} required>
              <input
                className="input"
                type="password"
                value={form.password}
                onChange={(event) => setForm({ ...form, password: event.target.value })}
                required
                autoComplete="new-password"
                dir="ltr"
              />
            </Field>
            <Field label={t('users.role')} required>
              <select
                className="input"
                value={form.role}
                onChange={(event) => setForm({ ...form, role: event.target.value as Role })}
              >
                <option value="User">{t('users.roleTech')}</option>
                <option value="Admin">{t('users.roleAdmin')}</option>
              </select>
            </Field>
            {form.role === 'User' ? (
              <Field label={t('users.department')} required>
                <select
                  className="input"
                  value={form.departmentId}
                  onChange={(event) => setForm({ ...form, departmentId: event.target.value })}
                  required
                >
                  <option value="">{t('users.chooseDepartment')}</option>
                  {departments.map((department) => (
                    <option key={department.id} value={department.id}>
                      {pick(department.nameAr, department.nameEn)}
                    </option>
                  ))}
                </select>
              </Field>
            ) : null}
            <Field label={t('users.address')}>
              <input
                className="input"
                value={form.address}
                onChange={(event) => setForm({ ...form, address: event.target.value })}
                placeholder={t('users.addressHint')}
              />
            </Field>
            <Field label={t('users.hireYear')}>
              <input
                className="input"
                type="number"
                min={1950}
                max={2100}
                value={form.hireYear}
                onChange={(event) => setForm({ ...form, hireYear: event.target.value })}
                placeholder="2019"
              />
            </Field>
            <div className="form-actions">
              <button type="button" className="btn btn-ghost" onClick={() => setCreating(false)}>
                {t('action.cancel')}
              </button>
              <button type="submit" className="btn btn-primary" disabled={saving}>
                {saving ? t('common.saving') : t('users.create')}
              </button>
            </div>
          </form>
        </Modal>
      ) : null}
    </div>
  );
}
