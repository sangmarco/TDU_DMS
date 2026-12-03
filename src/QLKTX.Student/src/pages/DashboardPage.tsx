import { useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { getErrorMessage } from '../api/client';
import { getAreas, getRoomTypes } from '../api/catalog';
import { getMyRegistrations, getOpenPeriod, submitRegistration } from '../api/registrations';
import { RegistrationStatus, type Registration } from '../types';
import { StatusBadge } from '../components/StatusBadge';

const ACTIVE_STATUSES: readonly number[] = [
  RegistrationStatus.Pending,
  RegistrationStatus.Submitted,
  RegistrationStatus.Approved,
];

function formatDate(value: string): string {
  return new Date(value).toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit', year: 'numeric' });
}

function formatDateTime(value: string): string {
  return new Date(value).toLocaleString('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });
}

function Preferences({ registration }: { registration: Registration }) {
  return (
    <div className="preferences">
      <span className="chip">KV1: {registration.PreferredAreaName ?? 'Không chọn'}</span>
      {registration.PreferredArea2Name && <span className="chip">KV2: {registration.PreferredArea2Name}</span>}
      <span className="chip">{registration.PreferredRoomTypeName ?? 'Mọi loại phòng'}</span>
      {registration.PreferredFloor != null && <span className="chip">Tầng {registration.PreferredFloor}</span>}
    </div>
  );
}

export function DashboardPage() {
  const queryClient = useQueryClient();

  const openPeriodQuery = useQuery({ queryKey: ['period', 'open'], queryFn: getOpenPeriod });
  const myRegistrationsQuery = useQuery({ queryKey: ['registrations', 'my'], queryFn: getMyRegistrations });
  const areasQuery = useQuery({ queryKey: ['areas'], queryFn: getAreas });
  const roomTypesQuery = useQuery({ queryKey: ['room-types'], queryFn: getRoomTypes });

  const [areaId, setAreaId] = useState('');
  const [area2Id, setArea2Id] = useState('');
  const [roomTypeId, setRoomTypeId] = useState('');
  const [floor, setFloor] = useState('');
  const [notes, setNotes] = useState('');
  const [formError, setFormError] = useState<string | null>(null);
  const [formSuccess, setFormSuccess] = useState<string | null>(null);

  const submitMutation = useMutation({
    mutationFn: submitRegistration,
    onSuccess: (registration) => {
      setFormSuccess(`Đã gửi đăng ký kỳ "${registration.PeriodName}". Vui lòng chờ ban quản lý duyệt.`);
      setFormError(null);
      setAreaId('');
      setArea2Id('');
      setRoomTypeId('');
      setFloor('');
      setNotes('');
      void queryClient.invalidateQueries({ queryKey: ['registrations', 'my'] });
      void queryClient.invalidateQueries({ queryKey: ['period', 'open'] });
    },
    onError: (error) => {
      setFormSuccess(null);
      setFormError(getErrorMessage(error));
    },
  });

  const openPeriod = openPeriodQuery.data ?? null;
  const registrations = myRegistrationsQuery.data ?? [];
  const areas = areasQuery.data ?? [];
  const roomTypes = roomTypesQuery.data ?? [];

  const hasActiveRegistration =
    openPeriod != null &&
    registrations.some(
      (registration) =>
        registration.RegistrationPeriodId === openPeriod.Id && ACTIVE_STATUSES.includes(registration.Status),
    );

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFormError(null);
    setFormSuccess(null);

    if (!areaId) {
      setFormError('Vui lòng chọn khu nhà mong muốn');
      return;
    }
    if (area2Id && area2Id === areaId) {
      setFormError('Nguyện vọng 2 phải khác nguyện vọng 1');
      return;
    }

    let floorValue: number | null = null;
    if (floor.trim()) {
      const parsed = Number(floor);
      if (!Number.isInteger(parsed) || parsed < 1 || parsed > 50) {
        setFormError('Tầng mong muốn phải là số từ 1 đến 50');
        return;
      }
      floorValue = parsed;
    }

    submitMutation.mutate({
      PreferredAreaId: Number(areaId),
      PreferredAreaId2: area2Id ? Number(area2Id) : null,
      PreferredRoomTypeId: roomTypeId ? Number(roomTypeId) : null,
      PreferredFloor: floorValue,
      Notes: notes.trim() ? notes.trim() : null,
    });
  }

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>Đăng ký ký túc xá</h1>
          <p className="muted">Xem kỳ đăng ký đang mở và gửi nguyện vọng phòng ở của bạn</p>
        </div>
      </header>

      <section className="card period-card">
        <div className="card-title-row">
          <h2>Kỳ đăng ký đang mở</h2>
        </div>

        {openPeriodQuery.isLoading ? (
          <p className="muted">Đang tải...</p>
        ) : openPeriod ? (
          <div className="period-info">
            <div>
              <h3>{openPeriod.Name}</h3>
              <p className="muted small">Mã kỳ: {openPeriod.Code}</p>
            </div>
            <dl className="period-meta">
              <div>
                <dt>Nhận đăng ký</dt>
                <dd>
                  {formatDateTime(openPeriod.RegistrationOpen)} — {formatDateTime(openPeriod.RegistrationClose)}
                </dd>
              </div>
              <div>
                <dt>Thời gian ở</dt>
                <dd>
                  {formatDate(openPeriod.StartDate)} — {formatDate(openPeriod.EndDate)}
                </dd>
              </div>
              <div>
                <dt>Đã đăng ký</dt>
                <dd>{openPeriod.RegistrationCount} sinh viên</dd>
              </div>
            </dl>
          </div>
        ) : (
          <p className="empty-state">Hiện chưa có kỳ đăng ký nào đang mở. Vui lòng quay lại sau.</p>
        )}
      </section>

      {openPeriod && hasActiveRegistration && (
        <div className="alert info">
          Bạn đã gửi đăng ký cho kỳ này. Theo dõi trạng thái ở danh sách bên dưới và thông báo khi được duyệt/phân phòng.
        </div>
      )}

      {openPeriod && !hasActiveRegistration && (
        <section className="card">
          <div className="card-title-row">
            <h2>Gửi đăng ký</h2>
          </div>

          {formSuccess && <div className="alert success">{formSuccess}</div>}
          {formError && <div className="alert danger">{formError}</div>}

          <form className="form" onSubmit={handleSubmit}>
            <div className="form-grid">
              <label className="field">
                <span>Khu nhà mong muốn (nguyện vọng 1) *</span>
                <select value={areaId} onChange={(event) => setAreaId(event.target.value)} required>
                  <option value="">-- Chọn khu nhà --</option>
                  {areas.map((area) => (
                    <option key={area.Id} value={area.Id}>
                      {area.Name} ({area.Code})
                    </option>
                  ))}
                </select>
              </label>

              <label className="field">
                <span>Nguyện vọng 2 (không bắt buộc)</span>
                <select value={area2Id} onChange={(event) => setArea2Id(event.target.value)}>
                  <option value="">-- Không chọn --</option>
                  {areas
                    .filter((area) => String(area.Id) !== areaId)
                    .map((area) => (
                      <option key={area.Id} value={area.Id}>
                        {area.Name} ({area.Code})
                      </option>
                    ))}
                </select>
              </label>

              <label className="field">
                <span>Loại phòng mong muốn</span>
                <select value={roomTypeId} onChange={(event) => setRoomTypeId(event.target.value)}>
                  <option value="">-- Mọi loại phòng --</option>
                  {roomTypes.map((roomType) => (
                    <option key={roomType.Id} value={roomType.Id}>
                      {roomType.Name} ({roomType.Capacity} người/phòng)
                    </option>
                  ))}
                </select>
              </label>

              <label className="field">
                <span>Tầng mong muốn</span>
                <input
                  type="number"
                  min={1}
                  max={50}
                  value={floor}
                  onChange={(event) => setFloor(event.target.value)}
                  placeholder="Không bắt buộc"
                />
              </label>
            </div>

            <label className="field">
              <span>Ghi chú</span>
              <textarea
                rows={3}
                maxLength={500}
                value={notes}
                onChange={(event) => setNotes(event.target.value)}
                placeholder="Nhu cầu đặc biệt (nếu có)"
              />
            </label>

            <button type="submit" className="button primary" disabled={submitMutation.isPending}>
              {submitMutation.isPending ? 'Đang gửi...' : 'Gửi đăng ký'}
            </button>
          </form>
        </section>
      )}

      <section className="card">
        <div className="card-title-row">
          <h2>Đăng ký của tôi</h2>
        </div>

        {myRegistrationsQuery.isLoading ? (
          <p className="muted">Đang tải...</p>
        ) : registrations.length === 0 ? (
          <p className="empty-state">Bạn chưa có đăng ký nào.</p>
        ) : (
          <ul className="registration-list">
            {registrations.map((registration) => (
              <li key={registration.Id} className="registration-item">
                <div className="registration-head">
                  <div>
                    <h3>{registration.PeriodName}</h3>
                    <span className="muted small">
                      Gửi lúc {formatDateTime(registration.CreatedAt)} • Mã kỳ {registration.PeriodCode}
                    </span>
                  </div>
                  <StatusBadge status={registration.Status} label={registration.StatusName} />
                </div>

                <Preferences registration={registration} />

                {registration.AssignedRoomNumber && (
                  <div className="alert success small">
                    Bạn được phân vào phòng <strong>{registration.AssignedRoomNumber}</strong>
                    {registration.AssignedRoomAreaName ? ` — ${registration.AssignedRoomAreaName}` : ''}
                  </div>
                )}

                {registration.Status === RegistrationStatus.Rejected && registration.RejectionReason && (
                  <div className="alert danger small">Lý do từ chối: {registration.RejectionReason}</div>
                )}

                {registration.Notes && <p className="muted small">Ghi chú: {registration.Notes}</p>}
              </li>
            ))}
          </ul>
        )}
      </section>
    </div>
  );
}
