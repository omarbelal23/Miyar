import React, { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { api } from './client';
import { useLanguage } from './i18n';
import { Card, ErrorNote, Field, Loading, PageHeader } from './ui';
import type { UserProfile as Profile } from './types';

export default function UserProfile() {
  const { id } = useParams<{ id: string }>();
  const { t, pick } = useLanguage();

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

  if (loading && !profile) return <Loading label={t('profile.loading')} />;
  if (error) return <ErrorNote error={error} onRetry={load} />;
  if (!profile) return null;

  const { user, complaints } = profile;
  const open = complaints.filter((complaint) => !complaint.isResolved);

  return (
    <div className="page page-profile">
      <Link to="/users" className="back-link">
        <span aria-hidden="true">←</span> {t('profile.back')}
      </Link>

      <PageHeader
        title={user.fullName}
        lead={user.username}
        actions={
          <button type="button" className="btn btn-primary" onClick={() => setAdding((value) => !value)}>
            {t('profile.complain')}
          </button>
        }
      />

      <div className="profile-grid">
        <Card title={t('profile.record')} className="profile-card">
          <dl className="profile-list">
            <div>
              <dt>{t('users.name')}</dt>
              <dd>{user.fullName}</dd>
            </div>
            <div>
              <dt>{t('users.username')}</dt>
              <dd dir="ltr">@{user.username}</dd>
            </div>
            <div>
              <dt>{t('users.department')}</dt>
              <dd>
                {user.departmentNameAr || user.departmentNameEn
                  ? pick(user.departmentNameAr, user.departmentNameEn)
                  : t('users.allDepartments')}
              </dd>
            </div>
            <div>
              <dt>{t('users.role')}</dt>
              <dd>{pick(user.roleAr, user.roleEn)}</dd>
            </div>
            <div>
              <dt>{t('users.address')}</dt>
              <dd>{user.address || t('profile.notRecorded')}</dd>
            </div>
            <div>
              <dt>{t('users.hireYear')}</dt>
              <dd>{user.hireYear ?? t('profile.notRecorded')}</dd>
            </div>
            <div>
              <dt>{t('profile.status')}</dt>
              <dd>
                <span className={`tag ${user.isActive ? 'tag-ok' : 'tag-off'}`}>
                  {user.isActive ? t('users.active') : t('users.disabled')}
                </span>
              </dd>
            </div>
            <div>
              <dt>{t('users.lastLogin')}</dt>
              <dd>
                {user.lastLoginAtUtc
                  ? new Date(user.lastLoginAtUtc).toLocaleString('en-GB', { dateStyle: 'short', timeStyle: 'short' })
                  : t('users.never')}
              </dd>
            </div>
          </dl>
        </Card>

        <Card
          title={t('profile.complaints')}
          className={`complaints-card ${user.hasComplaints ? 'has-complaints' : 'is-clear'}`}
        >
          <div className={`complaints-verdict ${user.hasComplaints ? 'is-warn' : 'is-ok'}`}>
            <span className="verdict-mark" aria-hidden="true">{user.hasComplaints ? '!' : '✓'}</span>
            <div>
              <b>
                {user.hasComplaints
                  ? t('profile.complaintsOn')
                  : t('profile.complaintsNone')}
              </b>
              <span>
                {user.hasComplaints
                  ? t('profile.complaintsSummary', { n: user.complaintCount, open: open.length })
                  : t('profile.complaintsEmpty')}
              </span>
            </div>
          </div>

          {adding ? (
            <form className="complaint-form" onSubmit={addComplaint}>
              {formError ? <ErrorNote error={formError} /> : null}
              <Field label={t('profile.subject')} required>
                <input className="input" value={title} onChange={(event) => setTitle(event.target.value)} required autoFocus />
              </Field>
              <Field label={t('profile.details')} required>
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
                  {t('action.cancel')}
                </button>
                <button type="submit" className="btn btn-primary" disabled={saving}>
                  {saving ? t('common.saving') : t('profile.saveComplaint')}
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
                    {complaint.isResolved ? t('profile.resolved') : t('profile.open')}
                  </span>
                </div>
                <p className="complaint-details">{complaint.details}</p>
                <span className="complaint-meta">
                  {new Date(complaint.reportedAtUtc).toLocaleDateString()}
                  {complaint.reportedBy ? ` · ${complaint.reportedBy}` : ''}
                </span>
                {complaint.resolution ? (
                  <p className="complaint-resolution">
                    <b>{t('profile.resolution')}</b> {complaint.resolution}
                  </p>
                ) : null}
                {!complaint.isResolved ? (
                  resolvingId === complaint.id ? (
                    <div className="resolve-row">
                      <input
                        className="input"
                        value={resolution}
                        onChange={(event) => setResolution(event.target.value)}
                        placeholder={t('profile.resolutionHint')}
                      />
                      <button type="button" className="btn btn-primary" disabled={saving || !resolution.trim()} onClick={() => resolve(complaint.id)}>
                        {t('action.close')}
                      </button>
                      <button type="button" className="btn btn-ghost" onClick={() => setResolvingId(null)}>
                        {t('action.cancel')}
                      </button>
                    </div>
                  ) : (
                    <button type="button" className="link-quiet" onClick={() => setResolvingId(complaint.id)}>
                      {t('profile.closeComplaint')}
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
