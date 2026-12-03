import { useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { getErrorMessage } from '../api/client';
import { forgotPassword } from '../api/auth';

export function ForgotPasswordPage() {
  const [email, setEmail] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [sent, setSent] = useState(false);
  const [submitting, setSubmitting] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    setSubmitting(true);
    try {
      await forgotPassword(email.trim());
      setSent(true);
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="auth-shell">
      <div className="auth-card">
        <div className="auth-brand">
          <span className="brand-logo large">KTX</span>
          <h1>Quên mật khẩu</h1>
          <p className="muted">Nhập email để nhận hướng dẫn đặt lại mật khẩu</p>
        </div>

        {sent ? (
          <div className="alert success">
            Nếu email tồn tại trong hệ thống, hướng dẫn đặt lại mật khẩu đã được gửi. Vui lòng kiểm tra hộp thư.
          </div>
        ) : (
          <>
            {error && <div className="alert danger">{error}</div>}
            <form className="form" onSubmit={handleSubmit}>
              <label className="field">
                <span>Email</span>
                <input type="email" value={email} onChange={(event) => setEmail(event.target.value)} required />
              </label>
              <button type="submit" className="button primary block" disabled={submitting}>
                {submitting ? 'Đang gửi...' : 'Gửi yêu cầu'}
              </button>
            </form>
          </>
        )}

        <div className="auth-links">
          <Link to="/login">Quay lại đăng nhập</Link>
          <Link to="/reset-password">Đã có mã đặt lại?</Link>
        </div>
      </div>
    </div>
  );
}
