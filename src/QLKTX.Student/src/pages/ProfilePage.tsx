import { useState, type FormEvent } from 'react';
import { useMutation, useQuery } from '@tanstack/react-query';
import { changePassword, getMe } from '../api/auth';
import { getErrorMessage } from '../api/client';
import { useAuth } from '../auth/AuthContext';

export function ProfilePage() {
  const { user } = useAuth();
  const meQuery = useQuery({ queryKey: ['me'], queryFn: getMe, initialData: user ?? undefined });
  const me = meQuery.data ?? user;

  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const changePasswordMutation = useMutation({
    mutationFn: () => changePassword(currentPassword, newPassword),
    onSuccess: () => {
      setMessage('Đổi mật khẩu thành công');
      setError(null);
      setCurrentPassword('');
      setNewPassword('');
      setConfirmPassword('');
    },
    onError: (err) => {
      setMessage(null);
      setError(getErrorMessage(err));
    },
  });

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage(null);
    setError(null);

    if (newPassword.length < 6) {
      setError('Mật khẩu mới phải có ít nhất 6 ký tự');
      return;
    }
    if (newPassword !== confirmPassword) {
      setError('Mật khẩu nhập lại không khớp');
      return;
    }

    changePasswordMutation.mutate();
  }

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>Hồ sơ cá nhân</h1>
          <p className="muted">Thông tin tài khoản và đổi mật khẩu</p>
        </div>
      </header>

      <section className="card">
        <div className="card-title-row">
          <h2>Thông tin cá nhân</h2>
        </div>

        {me ? (
          <dl className="profile-grid">
            <div>
              <dt>Họ và tên</dt>
              <dd>{me.FullName}</dd>
            </div>
            <div>
              <dt>Email</dt>
              <dd>{me.Email}</dd>
            </div>
            <div>
              <dt>Mã sinh viên</dt>
              <dd>{me.StudentCode ?? '—'}</dd>
            </div>
            <div>
              <dt>Lớp</dt>
              <dd>{me.ClassName ?? '—'}</dd>
            </div>
            <div>
              <dt>Khoa</dt>
              <dd>{me.Department ?? '—'}</dd>
            </div>
            <div>
              <dt>Số điện thoại</dt>
              <dd>{me.PhoneNumber ?? '—'}</dd>
            </div>
            <div>
              <dt>Vai trò</dt>
              <dd>{me.RoleName}</dd>
            </div>
            <div>
              <dt>Trạng thái</dt>
              <dd>{me.IsActive ? 'Đang hoạt động' : 'Đã khóa'}</dd>
            </div>
          </dl>
        ) : (
          <p className="muted">Đang tải thông tin...</p>
        )}
      </section>

      <section className="card">
        <div className="card-title-row">
          <h2>Đổi mật khẩu</h2>
        </div>

        {message && <div className="alert success">{message}</div>}
        {error && <div className="alert danger">{error}</div>}

        <form className="form narrow" onSubmit={handleSubmit}>
          <label className="field">
            <span>Mật khẩu hiện tại</span>
            <input
              type="password"
              value={currentPassword}
              onChange={(event) => setCurrentPassword(event.target.value)}
              autoComplete="current-password"
              required
            />
          </label>

          <label className="field">
            <span>Mật khẩu mới</span>
            <input
              type="password"
              value={newPassword}
              onChange={(event) => setNewPassword(event.target.value)}
              autoComplete="new-password"
              required
            />
          </label>

          <label className="field">
            <span>Nhập lại mật khẩu mới</span>
            <input
              type="password"
              value={confirmPassword}
              onChange={(event) => setConfirmPassword(event.target.value)}
              autoComplete="new-password"
              required
            />
          </label>

          <button type="submit" className="button primary" disabled={changePasswordMutation.isPending}>
            {changePasswordMutation.isPending ? 'Đang lưu...' : 'Đổi mật khẩu'}
          </button>
        </form>
      </section>
    </div>
  );
}
