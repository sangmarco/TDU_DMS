import { useMemo, useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { getErrorMessage } from '../api/client';
import { cancelMaintenance, getMyMaintenance, rateMaintenance, submitMaintenance } from '../api/maintenance';
import {
  MaintenancePriority,
  MaintenanceStatus,
  type MaintenanceRequest,
  type MaintenanceStatusValue,
} from '../types';

const CATEGORIES = ['Điện', 'Nước', 'Điều hòa', 'Cơ sở vật chất', 'Internet', 'Khác'];

const PRIORITIES = [
  { value: MaintenancePriority.Low, label: 'Thấp' },
  { value: MaintenancePriority.Normal, label: 'Bình thường' },
  { value: MaintenancePriority.High, label: 'Cao' },
  { value: MaintenancePriority.Urgent, label: 'Khẩn cấp' },
];

const FILTERS = [
  { value: '', label: 'Tất cả' },
  { value: String(MaintenanceStatus.Submitted), label: 'Đã gửi' },
  { value: String(MaintenanceStatus.Assigned), label: 'Đã phân công' },
  { value: String(MaintenanceStatus.InProgress), label: 'Đang xử lý' },
  { value: String(MaintenanceStatus.WaitingParts), label: 'Chờ vật tư' },
  { value: String(MaintenanceStatus.Completed), label: 'Hoàn thành' },
  { value: String(MaintenanceStatus.Rejected), label: 'Từ chối' },
  { value: String(MaintenanceStatus.Cancelled), label: 'Đã hủy' },
];

const STATUS_CLASS: Record<number, string> = {
  [MaintenanceStatus.Submitted]: 'info',
  [MaintenanceStatus.Assigned]: 'info',
  [MaintenanceStatus.InProgress]: 'warning',
  [MaintenanceStatus.WaitingParts]: 'warning',
  [MaintenanceStatus.Completed]: 'success',
  [MaintenanceStatus.Cancelled]: 'muted',
  [MaintenanceStatus.Rejected]: 'danger',
};

const PRIORITY_CLASS: Record<number, string> = {
  [MaintenancePriority.Low]: 'muted',
  [MaintenancePriority.Normal]: 'info',
  [MaintenancePriority.High]: 'warning',
  [MaintenancePriority.Urgent]: 'danger',
};

function formatDateTime(value: string): string {
  return new Date(value).toLocaleString('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });
}

function formatMoney(value?: number | null): string {
  return value != null ? `${value.toLocaleString('vi-VN')} đ` : '—';
}

function canCancel(request: MaintenanceRequest): boolean {
  return request.Status === MaintenanceStatus.Submitted || request.Status === MaintenanceStatus.Assigned;
}

function StatusChip({ status, label }: { status: MaintenanceStatusValue; label: string }) {
  return <span className={`chip chip-${STATUS_CLASS[status] ?? 'muted'}`}>{label}</span>;
}

function RatingForm({ request, onDone }: { request: MaintenanceRequest; onDone: () => void }) {
  const [rating, setRating] = useState(5);
  const [feedback, setFeedback] = useState('');
  const mutation = useMutation({
    mutationFn: () => rateMaintenance(request.Id, { Rating: rating, Feedback: feedback || null }),
    onSuccess: onDone,
  });

  return (
    <div className="maintenance-rate">
      <span className="muted small">Đánh giá chất lượng xử lý</span>
      <div className="maintenance-stars" role="radiogroup" aria-label="Đánh giá">
        {[1, 2, 3, 4, 5].map((value) => (
          <button
            key={value}
            type="button"
            className={value <= rating ? 'star active' : 'star'}
            aria-label={`${value} sao`}
            onClick={() => setRating(value)}
          >
            ★
          </button>
        ))}
      </div>
      <input
        className="maintenance-feedback"
        placeholder="Nhận xét (không bắt buộc)"
        maxLength={500}
        value={feedback}
        onChange={(event) => setFeedback(event.target.value)}
      />
      <button type="button" className="button primary" onClick={() => mutation.mutate()} disabled={mutation.isPending}>
        Gửi đánh giá
      </button>
      {mutation.isError && <span className="text-danger small">{getErrorMessage(mutation.error)}</span>}
    </div>
  );
}

function RequestDetails({
  request,
  onChanged,
  cancelling,
  onCancel,
}: {
  request: MaintenanceRequest;
  onChanged: () => void;
  cancelling: boolean;
  onCancel: () => void;
}) {
  return (
    <div className="maintenance-details">
      {request.Description && <p>{request.Description}</p>}

      <div className="maintenance-meta-grid">
        <div>
          <span className="muted small">Phòng</span>
          <strong>
            {request.RoomNumber} · {request.AreaName}
          </strong>
        </div>
        <div>
          <span className="muted small">Người phụ trách</span>
          <strong>{request.AssigneeName ?? 'Chưa phân công'}</strong>
        </div>
        <div>
          <span className="muted small">Chi phí dự kiến</span>
          <strong>{formatMoney(request.EstimatedCost)}</strong>
        </div>
        <div>
          <span className="muted small">Chi phí thực tế</span>
          <strong>{formatMoney(request.ActualCost)}</strong>
        </div>
        {request.CompletedAt && (
          <div>
            <span className="muted small">Hoàn thành lúc</span>
            <strong>{formatDateTime(request.CompletedAt)}</strong>
          </div>
        )}
      </div>

      {request.RejectionReason && (
        <div className="alert danger">Lý do từ chối: {request.RejectionReason}</div>
      )}

      {request.Updates.length > 0 && (
        <div className="maintenance-timeline">
          <span className="muted small">Diễn biến xử lý</span>
          <ul>
            {request.Updates.map((update) => (
              <li key={update.Id}>
                <span className={`dot dot-${STATUS_CLASS[update.Status] ?? 'muted'}`} />
                <div>
                  <div>
                    <strong>{update.StatusName}</strong>
                    <span className="muted small"> · {formatDateTime(update.CreatedAt)}</span>
                  </div>
                  {update.Description && <div className="small">{update.Description}</div>}
                  {update.UpdaterName && <div className="muted small">{update.UpdaterName}</div>}
                </div>
              </li>
            ))}
          </ul>
        </div>
      )}

      {request.StudentRating != null && (
        <div className="maintenance-my-rating">
          <span className="muted small">Đánh giá của bạn</span>
          <span className="maintenance-stars readonly">
            {[1, 2, 3, 4, 5].map((value) => (
              <span key={value} className={value <= (request.StudentRating ?? 0) ? 'star active' : 'star'}>
                ★
              </span>
            ))}
          </span>
          {request.StudentFeedback && <span className="small">{request.StudentFeedback}</span>}
        </div>
      )}

      {request.CanRate && <RatingForm request={request} onDone={onChanged} />}

      {canCancel(request) && (
        <button type="button" className="button ghost" onClick={onCancel} disabled={cancelling}>
          Hủy yêu cầu
        </button>
      )}
    </div>
  );
}

export function MaintenancePage() {
  const queryClient = useQueryClient();
  const [statusFilter, setStatusFilter] = useState('');
  const [expandedId, setExpandedId] = useState<number | null>(null);
  const [title, setTitle] = useState('');
  const [category, setCategory] = useState(CATEGORIES[0]);
  const [priority, setPriority] = useState<number>(MaintenancePriority.Normal);
  const [description, setDescription] = useState('');
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const requestsQuery = useQuery({
    queryKey: ['maintenance', 'my', statusFilter],
    queryFn: () => getMyMaintenance({ Status: statusFilter ? Number(statusFilter) : null }),
  });

  const createMutation = useMutation({
    mutationFn: submitMaintenance,
    onSuccess: (created) => {
      setMessage(`Đã gửi yêu cầu ${created.RequestCode}. Ban quản lý sẽ xử lý sớm nhất.`);
      setError(null);
      setTitle('');
      setDescription('');
      setPriority(MaintenancePriority.Normal);
      setCategory(CATEGORIES[0]);
      void queryClient.invalidateQueries({ queryKey: ['maintenance', 'my'] });
    },
    onError: (err) => {
      setMessage(null);
      setError(getErrorMessage(err));
    },
  });

  const cancelMutation = useMutation({
    mutationFn: cancelMaintenance,
    onSuccess: (cancelled) => {
      setMessage(`Đã hủy yêu cầu ${cancelled.RequestCode}`);
      setError(null);
      void queryClient.invalidateQueries({ queryKey: ['maintenance', 'my'] });
    },
    onError: (err) => {
      setMessage(null);
      setError(getErrorMessage(err));
    },
  });

  function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setMessage(null);
    setError(null);
    createMutation.mutate({ Title: title.trim(), Description: description.trim(), Category: category, Priority: priority });
  }

  const requests = requestsQuery.data?.Items ?? [];

  const summary = useMemo(() => {
    const openStatuses: readonly number[] = [
      MaintenanceStatus.Submitted,
      MaintenanceStatus.Assigned,
      MaintenanceStatus.InProgress,
      MaintenanceStatus.WaitingParts,
    ];
    return {
      open: requests.filter((request) => openStatuses.includes(request.Status)).length,
      completed: requests.filter((request) => request.Status === MaintenanceStatus.Completed).length,
    };
  }, [requests]);

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>Yêu cầu sửa chữa</h1>
          <p className="muted">Gửi yêu cầu hỗ trợ và theo dõi tiến độ xử lý từ ban quản lý</p>
        </div>
      </header>

      {message && <div className="alert success">{message}</div>}
      {error && <div className="alert danger">{error}</div>}

      <section className="invoice-summary">
        <div className="card">
          <span className="muted small">Đang xử lý</span>
          <strong className="invoice-summary-value">{summary.open}</strong>
          <span className="muted small">yêu cầu</span>
        </div>
        <div className="card">
          <span className="muted small">Đã hoàn thành</span>
          <strong className="invoice-summary-value">{summary.completed}</strong>
          <span className="muted small">yêu cầu</span>
        </div>
      </section>

      <section className="card">
        <div className="card-title-row">
          <h2>Gửi yêu cầu mới</h2>
        </div>
        <form className="maintenance-form" onSubmit={handleSubmit}>
          <label>
            <span className="muted small">Tiêu đề sự cố</span>
            <input
              value={title}
              maxLength={200}
              required
              placeholder="VD: Bóng đèn phòng bị hỏng"
              onChange={(event) => setTitle(event.target.value)}
            />
          </label>
          <label>
            <span className="muted small">Danh mục</span>
            <select value={category} onChange={(event) => setCategory(event.target.value)}>
              {CATEGORIES.map((item) => (
                <option key={item} value={item}>
                  {item}
                </option>
              ))}
            </select>
          </label>
          <label>
            <span className="muted small">Mức ưu tiên</span>
            <select value={priority} onChange={(event) => setPriority(Number(event.target.value))}>
              {PRIORITIES.map((item) => (
                <option key={item.value} value={item.value}>
                  {item.label}
                </option>
              ))}
            </select>
          </label>
          <label className="full">
            <span className="muted small">Mô tả chi tiết</span>
            <textarea
              value={description}
              maxLength={1000}
              rows={3}
              placeholder="Mô tả tình trạng sự cố để ban quản lý xử lý nhanh hơn"
              onChange={(event) => setDescription(event.target.value)}
            />
          </label>
          <div className="full maintenance-form-actions">
            <button type="submit" className="button primary" disabled={createMutation.isPending}>
              {createMutation.isPending ? 'Đang gửi...' : 'Gửi yêu cầu'}
            </button>
          </div>
        </form>
      </section>

      <section className="card">
        <div className="card-title-row">
          <h2>Yêu cầu của tôi</h2>
          <select className="invoice-filter" value={statusFilter} onChange={(event) => setStatusFilter(event.target.value)}>
            {FILTERS.map((filter) => (
              <option key={filter.value} value={filter.value}>
                {filter.label}
              </option>
            ))}
          </select>
        </div>

        {requestsQuery.isLoading && <p className="muted">Đang tải yêu cầu...</p>}
        {requestsQuery.isError && <div className="alert danger">{getErrorMessage(requestsQuery.error)}</div>}

        {!requestsQuery.isLoading && requests.length === 0 && (
          <div className="empty-state small">Chưa có yêu cầu sửa chữa nào</div>
        )}

        <ul className="maintenance-list">
          {requests.map((request) => {
            const expanded = expandedId === request.Id;
            return (
              <li key={request.Id} className="maintenance-item">
                <div className="maintenance-head">
                  <div>
                    <h3>{request.Title}</h3>
                    <span className="muted small">
                      {request.RequestCode} · {request.Category} · {formatDateTime(request.CreatedAt)}
                    </span>
                  </div>
                  <div className="maintenance-head-right">
                    <span className={`chip chip-${PRIORITY_CLASS[request.Priority] ?? 'muted'}`}>
                      {request.PriorityName}
                    </span>
                    <StatusChip status={request.Status} label={request.StatusName} />
                  </div>
                </div>

                <div className="maintenance-foot">
                  <span className="muted small">
                    {request.RoomNumber} · {request.AreaName}
                    {request.AssigneeName ? ` · Phụ trách: ${request.AssigneeName}` : ''}
                  </span>
                  <button
                    type="button"
                    className="button ghost"
                    onClick={() => setExpandedId(expanded ? null : request.Id)}
                  >
                    {expanded ? 'Thu gọn' : 'Chi tiết'}
                  </button>
                </div>

                {expanded && (
                  <RequestDetails
                    request={request}
                    cancelling={cancelMutation.isPending}
                    onChanged={() => void queryClient.invalidateQueries({ queryKey: ['maintenance', 'my'] })}
                    onCancel={() => cancelMutation.mutate(request.Id)}
                  />
                )}
              </li>
            );
          })}
        </ul>
      </section>
    </div>
  );
}
