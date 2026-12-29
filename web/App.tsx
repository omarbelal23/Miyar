import React from 'react';
import { Link, Navigate, Route, Routes, useLocation } from 'react-router-dom';
import { useAuth } from './auth';
import { useLanguage } from './i18n';
import { useMeta } from './demo';
import Layout from './Layout';
import { Loading } from './ui';
import Skeleton from './Skeleton';
import Login from './Login';
import Dashboard from './Dashboard';
import EquipmentList from './EquipmentList';
import EquipmentDetail from './EquipmentDetail';
import EquipmentForm from './EquipmentForm';
import Inspections from './Inspections';
import Faults from './Faults';
import Alerts from './Alerts';
import Reports from './Reports';
import Forms from './Forms';
import Data from './Data';
import LabSettings from './LabSettings';
import Departments from './Departments';
import DeviceTypes from './DeviceTypes';
import Standards from './Standards';
import Users from './Users';
import UserProfile from './UserProfile';
import Account from './Account';
import Audit from './Audit';

function RequireAuth({ children }: { children: React.ReactNode }) {
  const { user, ready } = useAuth();
  const location = useLocation();
  const meta = useMeta();

  if (!ready) {
    return (
      <div className="center-screen">
        {/* The first moment of any visit: the session is still being checked. Even here the mark
            and the product's name are real and the page below is the shape of what is coming, so
            the screen is never an empty field with a spinner in the middle of it. */}
        <div className="sk-shell">
          <header className="public-bar">
            <span className="brand">
              {meta.logo ? <img className="brand-logo" src="/app/aoi-logo.png" alt="" /> : null}
              <span className="brand-ar">معيار</span>
              <span className="brand-en">Miyar</span>
            </span>
          </header>
          <main className="app-main">
            <Skeleton kind="cards" />
          </main>
        </div>
      </div>
    );
  }

  if (!user) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />;
  }

  return <>{children}</>;
}

function AdminOnly({ children }: { children: React.ReactNode }) {
  const { isAdmin } = useAuth();
  if (!isAdmin) return <Navigate to="/" replace />;
  return <>{children}</>;
}

function NotFound() {
  const { t } = useLanguage();
  return (
    <div className="card narrow center-text">
      <h1>{t('common.notFound')}</h1>
      <p className="page-lead">{t('common.notFoundHint')}</p>
      <Link className="btn btn-primary" to="/">
        {t('common.goHome')}
      </Link>
    </div>
  );
}

export default function App() {
  return (
    <Routes>
      <Route path="/login" element={<Login />} />
      <Route
        element={
          <RequireAuth>
            <Layout />
          </RequireAuth>
        }
      >
        <Route index element={<Dashboard />} />
        <Route path="equipment" element={<EquipmentList />} />
        <Route path="equipment/new" element={<EquipmentForm mode="create" />} />
        <Route path="equipment/:id" element={<EquipmentDetail />} />
        <Route path="equipment/:id/edit" element={<EquipmentForm mode="edit" />} />
        <Route path="inspections" element={<Inspections />} />
        <Route path="faults" element={<Faults />} />
        <Route path="alerts" element={<Alerts />} />
        <Route path="reports" element={<Reports />} />
        <Route path="forms" element={<Forms />} />
        <Route path="settings/lab" element={<LabSettings />} />
        <Route
          path="data"
          element={
            <AdminOnly>
              <Data />
            </AdminOnly>
          }
        />
        <Route
          path="device-types"
          element={
            <AdminOnly>
              <DeviceTypes />
            </AdminOnly>
          }
        />
        <Route
          path="standards"
          element={
            <AdminOnly>
              <Standards />
            </AdminOnly>
          }
        />
        <Route
          path="departments"
          element={
            <AdminOnly>
              <Departments />
            </AdminOnly>
          }
        />
        <Route
          path="users"
          element={
            <AdminOnly>
              <Users />
            </AdminOnly>
          }
        />
        <Route
          path="users/:id"
          element={
            <AdminOnly>
              <UserProfile />
            </AdminOnly>
          }
        />
        <Route
          path="audit"
          element={
            <AdminOnly>
              <Audit />
            </AdminOnly>
          }
        />
        <Route path="account" element={<Account />} />
        <Route path="*" element={<NotFound />} />
      </Route>
    </Routes>
  );
}
