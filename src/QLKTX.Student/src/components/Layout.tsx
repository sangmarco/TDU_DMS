import { NavLink, Outlet, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { NotificationBell } from './NotificationBell';

export function Layout() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  async function handleLogout() {
    await logout();
    navigate('/login', { replace: true });
  }

  const initials = (user?.FullName ?? 'SV')
    .split(' ')
    .filter(Boolean)
    .map((part) => part[0])
    .slice(-2)
    .join('')
    .toUpperCase();

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand">
          <span className="brand-logo">KTX</span>
          <span className="brand-name">Sinh viên</span>
        </div>

        <nav className="sidebar-nav">
          <NavLink to="/" end className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}>
            <span aria-hidden="true">📝</span> Đăng ký ở
          </NavLink>
          <NavLink to="/invoices" className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}>
            <span aria-hidden="true">🧾</span> Hóa đơn
          </NavLink>
          <NavLink to="/maintenance" className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}>
            <span aria-hidden="true">🔧</span> Sửa chữa
          </NavLink>
          <NavLink to="/profile" className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}>
            <span aria-hidden="true">👤</span> Hồ sơ cá nhân
          </NavLink>
        </nav>

        <div className="sidebar-footer">
          <span>Hệ thống quản lý KTX</span>
          <small>Phiên bản sinh viên</small>
        </div>
      </aside>

      <div className="main">
        <header className="topbar">
          <div className="topbar-title">
            <strong>Xin chào, {user?.FullName ?? 'Sinh viên'}</strong>
            <span className="muted small">
              {user?.StudentCode ? `MSSV: ${user.StudentCode}` : user?.Email}
            </span>
          </div>

          <div className="topbar-actions">
            <NotificationBell />
            <div className="user-chip">
              <span className="avatar">{initials}</span>
              <div className="user-chip-info">
                <span className="user-chip-name">{user?.FullName}</span>
                <span className="muted small">{user?.ClassName ?? user?.RoleName}</span>
              </div>
            </div>
            <button type="button" className="button ghost" onClick={handleLogout}>
              Đăng xuất
            </button>
          </div>
        </header>

        <main className="content">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
