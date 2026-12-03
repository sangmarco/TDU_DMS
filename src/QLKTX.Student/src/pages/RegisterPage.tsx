import { useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { getErrorMessage } from '../api/client';
import { register } from '../api/auth';

export function RegisterPage() {
  const navigate = useNavigate();

  const [form, setForm] = useState({
    Email: '',
    FullName: '',
    Password: '',
    ConfirmPassword: '',
    PhoneNumber: '',
    StudentCode: '',
    ClassName: '',
    Department: '',
  });
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  function update<K extends keyof typeof form>(key: K, value: string) {
    setForm((current) => ({ ...current, [key]: value }));
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);

    if (form.Password.length < 6) {
      setError('Mật khẩu phải có ít nhất 6 ký tự');
      return;
    }
    if (form.Password !== form.ConfirmPassword) {
      setError('Mật khẩu nhập lại không khớp');
      return;
    }

    setSubmitting(true);
    try {
      await register({
        Email: form.Email.trim(),
        Password: form.Password,
        FullName: form.FullName.trim(),
        PhoneNumber: form.PhoneNumber.trim() || undefined,
        StudentCode: form.StudentCode.trim() || undefined,
        ClassName: form.ClassName.trim() || undefined,
        Department: form.Department.trim() || undefined,
      });
      navigate('/login', { replace: true, state: { registered: true } });
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="auth-shell">
      <div className="auth-card wide">
        <div className="auth-brand">
          <span className="brand-logo large">KTX</span>
          <h1>Tạo tài khoản sinh viên</h1>
          <p className="muted">Đăng ký để sử dụng dịch vụ ký túc xá</p>
        </div>

        {error && <div className="alert danger">{error}</div>}

        <form className="form" onSubmit={handleSubmit}>
          <div className="form-grid">
            <label className="field">
              <span>Họ và tên</span>
              <input value={form.FullName} onChange={(event) => update('FullName', event.target.value)} required />
            </label>

            <label className="field">
              <span>Email</span>
              <input type="email" value={form.Email} onChange={(event) => update('Email', event.target.value)} required />
            </label>

            <label className="field">
              <span>Mã sinh viên</span>
              <input value={form.StudentCode} onChange={(event) => update('StudentCode', event.target.value)} />
            </label>

            <label className="field">
              <span>Lớp</span>
              <input value={form.ClassName} onChange={(event) => update('ClassName', event.target.value)} />
            </label>

            <label className="field">
              <span>Khoa</span>
              <input value={form.Department} onChange={(event) => update('Department', event.target.value)} />
            </label>

            <label className="field">
              <span>Số điện thoại</span>
              <input value={form.PhoneNumber} onChange={(event) => update('PhoneNumber', event.target.value)} />
            </label>

            <label className="field">
              <span>Mật khẩu</span>
              <input
                type="password"
                value={form.Password}
                onChange={(event) => update('Password', event.target.value)}
                autoComplete="new-password"
                required
              />
            </label>

            <label className="field">
              <span>Nhập lại mật khẩu</span>
              <input
                type="password"
                value={form.ConfirmPassword}
                onChange={(event) => update('ConfirmPassword', event.target.value)}
                autoComplete="new-password"
                required
              />
            </label>
          </div>

          <button type="submit" className="button primary block" disabled={submitting}>
            {submitting ? 'Đang tạo tài khoản...' : 'Đăng ký'}
          </button>
        </form>

        <div className="auth-links">
          <Link to="/login">Đã có tài khoản? Đăng nhập</Link>
        </div>
      </div>
    </div>
  );
}
