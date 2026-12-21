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
        title={pick('حسابات المعمل', 'Lab accounts')}
        lead={pick(
          'كل حساب في المعمل، بأي قسم. افتح أي اسم لترى ملفه وشكاويه.',
          'Every account across every department. Open a user to see their record and complaints.'
        )}
        actions={
          <button type="button" className="btn btn-primary btn-lg" onClick={() => setCreating(true)}>
            <span aria-hidden="true" className="btn-plus">+</span>
            {pick('مستخدم جديد', 'New user')}
          </button>
        }
      />

      {created ? (
        <div className="toast toast-success" role="status">
          {pick('تم إنشاء الحساب ', 'Account created: ')}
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
            placeholder={pick('ابحث بالاسم أو اسم المستخدم', 'Search by name or username')}
            aria-label={pick('بحث', 'Search')}
          />
          <select
            className="input"
            value={departmentId}
            onChange={(event) => setDepartmentId(event.target.value)}
            aria-label={pick('القسم', 'Department')}
          >
            <option value="">{pick('كل الأقسام', 'All departments')}</option>
            {departments.map((department) => (
              <option key={department.id} value={department.id}>
                {pick(department.nameAr, department.nameEn)}
              </option>
            ))}
          </select>
          <span className="filters-count">
            {data ? pick(`${data.totalCount} مستخدم`, `${data.totalCount} users`) : '—'}
          </span>
        </div>
      </Card>

      {error ? <ErrorNote error={error} onRetry={load} /> : null}

      {loading && !data ? (
        <Loading label={pick('جارٍ تحميل المستخدمين…', 'Loading users…')} />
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
                    : pick('كل الأقسام', 'All departments')}
                </span>
              </span>
              <span className="user-tags">
                <span className={`tag ${user.role === 'Admin' ? 'tag-admin' : ''}`}>
                  {pick(user.roleAr, user.roleEn)}
                </span>
                {!user.isActive ? <span className="tag tag-off">{pick('موقوف', 'Disabled')}</span> : null}
                <span className={`tag ${user.hasComplaints ? 'tag-warn' : 'tag-ok'}`}>
                  {user.hasComplaints
                    ? pick(`${user.complaintCount} شكوى`, `${user.complaintCount} complaints`)
                    : pick('بلا شكاوى', 'No complaints')}
                </span>
              </span>
            </button>
          ))}
          {users.length === 0 && !loading ? (
            <p className="empty">{pick('لا يوجد حساب بهذا الوصف. جرّب جزءًا من الاسم أو اسم المستخدم.', 'No account matches that. Try part of the name or the username.')}</p>
          ) : null}
        </div>
      )}

      {creating ? (
        <Modal open title={pick('مستخدم جديد', 'New user')} onClose={() => setCreating(false)}>
          <form className="form-grid" onSubmit={submit}>
            {formError ? <ErrorNote error={formError} /> : null}
            <Field label={pick('الاسم الكامل', 'Full name')} required>
              <input
                className="input"
                value={form.fullName}
                onChange={(event) => setForm({ ...form, fullName: event.target.value })}
                required
                autoFocus
              />
            </Field>
            <Field label={pick('اسم المستخدم', 'Username')} hint={pick('٣ أحرف على الأقل، بلا مسافات.', 'At least 3 characters, no spaces.')} required>
              <input
                className="input"
                value={form.username}
                onChange={(event) => setForm({ ...form, username: event.target.value })}
                required
                autoComplete="off"
                dir="ltr"
              />
            </Field>
            <Field label={pick('كلمة المرور', 'Password')} hint={pick('٨ أحرف على الأقل.', 'At least 8 characters.')} required>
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
            <Field label={pick('الصلاحية', 'Role')} required>
              <select
                className="input"
                value={form.role}
                onChange={(event) => setForm({ ...form, role: event.target.value as Role })}
              >
                <option value="User">{pick('فني', 'Technician')}</option>
                <option value="Admin">{pick('مسؤول', 'Administrator')}</option>
              </select>
            </Field>
            {form.role === 'User' ? (
              <Field label={pick('القسم', 'Department')} required>
                <select
                  className="input"
                  value={form.departmentId}
                  onChange={(event) => setForm({ ...form, departmentId: event.target.value })}
                  required
                >
                  <option value="">{pick('اختر القسم', 'Choose a department')}</option>
                  {departments.map((department) => (
                    <option key={department.id} value={department.id}>
                      {pick(department.nameAr, department.nameEn)}
                    </option>
                  ))}
                </select>
              </Field>
            ) : null}
            <Field label={pick('العنوان', 'Address')}>
              <input
                className="input"
                value={form.address}
                onChange={(event) => setForm({ ...form, address: event.target.value })}
                placeholder={pick('المدينة، الشارع', 'City, street')}
              />
            </Field>
            <Field label={pick('سنة التعيين', 'Year joined')}>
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
                {pick('إلغاء', 'Cancel')}
              </button>
              <button type="submit" className="btn btn-primary" disabled={saving}>
                {saving ? pick('جارٍ الحفظ…', 'Saving…') : pick('إنشاء الحساب', 'Create account')}
              </button>
            </div>
          </form>
        </Modal>
      ) : null}
    </div>
  );
}
