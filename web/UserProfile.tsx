import React, { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { api } from './client';
import { useLanguage } from './i18n';
import { Card, ErrorNote, Field, Loading, PageHeader } from './ui';
import type { UserProfile as Profile } from './types';

export default function UserProfile() {
  const { id } = useParams<{ id: string }>();
  const { pick } = useLanguage();

  const [profile, setProfile] = useState<Profile | null>(null);
  const [error, setError] = useState<unknown>(null);
  const [loading, setLoading] = useState(true);
  const [adding, setAdding] = useState(false);
  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState<unknown>(null);
  const [title, setTitle] = useState('');
  const [details, setDetails] = useState('');
  const [resolvingId, setResolvingId] = useState<number | null>(null);
  const [resolution, setResolution] = useState('');

  const load = useCallback(async () => {
    if (!id) return;
    setLoading(true);
    try {
      setProfile(await api.getUserProfile(Number(id)));
      setError(null);
    } catch (caught) {
      setError(caught);
    } finally {
      setLoading(false);
    }
  }, [id]);

  useEffect(() => {
    load();
  }, [load]);

  const addComplaint = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!id) return;
    setSaving(true);
    setFormError(null);
    try {
      await api.addComplaint(Number(id), { title: title.trim(), details: details.trim() });
      setTitle('');
      setDetails('');
      setAdding(false);
      await load();
    } catch (caught) {
      setFormError(caught);
    } finally {
      setSaving(false);
    }
  };

  const resolve = async (complaintId: number) => {
    if (!id) return;
    setSaving(true);
    try {
      await api.resolveComplaint(Number(id), complaintId, { resolution: resolution.trim() });
      setResolvingId(null);
      setResolution('');
      await load();
    } catch (caught) {
      setFormError(caught);
    } finally {
      setSaving(false);
    }
  };

  if (loading && !profile) return <Loading label={pick('جارٍ تحميل الملف…', 'Loading the record…')} />;
  if (error) return <ErrorNote error={error} onRetry={load} />;
  if (!profile) return null;

  const { user, complaints } = profile;
  const open = complaints.filter((complaint) => !complaint.isResolved);

  return (
    <div className="page page-profile">
      <Link to="/users" className="back-link">
        <span aria-hidden="true">←</span> {pick('كل المستخدمين', 'All users')}
      </Link>

      <PageHeader
        title={user.fullName}
        lead={user.username}
        actions={
          <button type="button" className="btn btn-primary" onClick={() => setAdding((value) => !value)}>
            {pick('تسجيل شكوى', 'Record a complaint')}
          </button>
        }
      />

      <div className="profile-grid">
        <Card title={pick('الملف', 'The record')} className="profile-card">
          <dl className="profile-list">
            <div>
              <dt>{pick('الاسم الكامل', 'Full name')}</dt>
              <dd>{user.fullName}</dd>
            </div>
            <div>
              <dt>{pick('اسم المستخدم', 'Username')}</dt>
              <dd dir="ltr">@{user.username}</dd>
            </div>
            <div>
              <dt>{pick('القسم', 'Department')}</dt>
              <dd>
                {user.departmentNameAr || user.departmentNameEn
                  ? pick(user.departmentNameAr, user.departmentNameEn)
                  : pick('كل الأقسام', 'All departments')}
              </dd>
            </div>
            <div>
              <dt>{pick('الصلاحية', 'Role')}</dt>
              <dd>{pick(user.roleAr, user.roleEn)}</dd>
            </div>
            <div>
              <dt>{pick('العنوان', 'Address')}</dt>
              <dd>{user.address || pick('غير مسجل', 'Not recorded')}</dd>
            </div>
            <div>
              <dt>{pick('سنة التعيين', 'Year joined')}</dt>
              <dd>{user.hireYear ?? pick('غير مسجل', 'Not recorded')}</dd>
            </div>
            <div>
              <dt>{pick('الحالة', 'Status')}</dt>
              <dd>
                <span className={`tag ${user.isActive ? 'tag-ok' : 'tag-off'}`}>
                  {user.isActive ? pick('نشط', 'Active') : pick('موقوف', 'Disabled')}
                </span>
              </dd>
            </div>
            <div>
              <dt>{pick('آخر دخول', 'Last sign-in')}</dt>
              <dd>
                {user.lastLoginAtUtc
                  ? new Date(user.lastLoginAtUtc).toLocaleString('en-GB', { dateStyle: 'short', timeStyle: 'short' })
                  : pick('لم يدخل بعد', 'Never')}
              </dd>
            </div>
          </dl>
        </Card>

        <Card
          title={pick('الشكاوى', 'Complaints')}
          className={`complaints-card ${user.hasComplaints ? 'has-complaints' : 'is-clear'}`}
        >
          <div className={`complaints-verdict ${user.hasComplaints ? 'is-warn' : 'is-ok'}`}>
            <span className="verdict-mark" aria-hidden="true">{user.hasComplaints ? '!' : '✓'}</span>
            <div>
              <b>
                {user.hasComplaints
                  ? pick('نعم، سبق تسجيل شكاوى', 'Yes, there are complaints on record')
                  : pick('لا، لا توجد شكاوى', 'No complaints on record')}
              </b>
              <span>
                {user.hasComplaints
                  ? pick(
                      `${user.complaintCount} شكوى، منها ${open.length} مفتوحة.`,
                      `${user.complaintCount} recorded, ${open.length} still open.`
                    )
                  : pick('لم تُسجَّل أي شكوى ضد هذا المستخدم.', 'Nothing has been recorded against this user.')}
              </span>
            </div>
          </div>

          {adding ? (
            <form className="complaint-form" onSubmit={addComplaint}>
              {formError ? <ErrorNote error={formError} /> : null}
              <Field label={pick('الموضوع', 'Subject')} required>
                <input className="input" value={title} onChange={(event) => setTitle(event.target.value)} required autoFocus />
              </Field>
              <Field label={pick('التفاصيل', 'Details')} required>
                <textarea
                  className="input"
                  rows={3}
                  value={details}
                  onChange={(event) => setDetails(event.target.value)}
                  required
                />
              </Field>
              <div className="form-actions">
                <button type="button" className="btn btn-ghost" onClick={() => setAdding(false)}>
                  {pick('إلغاء', 'Cancel')}
                </button>
                <button type="submit" className="btn btn-primary" disabled={saving}>
                  {saving ? pick('جارٍ الحفظ…', 'Saving…') : pick('حفظ الشكوى', 'Save complaint')}
                </button>
              </div>
            </form>
          ) : null}

          <ol className="complaint-list">
            {complaints.map((complaint, index) => (
              <li
                key={complaint.id}
                className={`complaint ${complaint.isResolved ? 'is-resolved' : 'is-open'}`}
                style={{ animationDelay: `${Math.min(index, 10) * 30}ms` }}
              >
                <div className="complaint-head">
                  <b>{complaint.title}</b>
                  <span className={`tag ${complaint.isResolved ? 'tag-ok' : 'tag-warn'}`}>
                    {complaint.isResolved ? pick('مغلقة', 'Resolved') : pick('مفتوحة', 'Open')}
                  </span>
                </div>
                <p className="complaint-details">{complaint.details}</p>
                <span className="complaint-meta">
                  {new Date(complaint.reportedAtUtc).toLocaleDateString()}
                  {complaint.reportedBy ? ` · ${complaint.reportedBy}` : ''}
                </span>
                {complaint.resolution ? (
                  <p className="complaint-resolution">
                    <b>{pick('الإجراء:', 'Resolution:')}</b> {complaint.resolution}
                  </p>
                ) : null}
                {!complaint.isResolved ? (
                  resolvingId === complaint.id ? (
                    <div className="resolve-row">
                      <input
                        className="input"
                        value={resolution}
                        onChange={(event) => setResolution(event.target.value)}
                        placeholder={pick('ما الذي جرى لحلّها؟', 'What was done about it?')}
                      />
                      <button type="button" className="btn btn-primary" disabled={saving || !resolution.trim()} onClick={() => resolve(complaint.id)}>
                        {pick('إغلاق', 'Close')}
                      </button>
                      <button type="button" className="btn btn-ghost" onClick={() => setResolvingId(null)}>
                        {pick('إلغاء', 'Cancel')}
                      </button>
                    </div>
                  ) : (
                    <button type="button" className="link-quiet" onClick={() => setResolvingId(complaint.id)}>
                      {pick('إغلاق الشكوى', 'Close this complaint')}
                    </button>
                  )
                ) : null}
              </li>
            ))}
          </ol>
        </Card>
      </div>
    </div>
  );
}
