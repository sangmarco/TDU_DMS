import { RegistrationStatus } from '../types';

const STATUS_LABEL: Record<number, string> = {
  [RegistrationStatus.Pending]: 'Chờ duyệt',
  [RegistrationStatus.Submitted]: 'Đã gửi',
  [RegistrationStatus.Approved]: 'Đã duyệt',
  [RegistrationStatus.Rejected]: 'Từ chối',
  [RegistrationStatus.Cancelled]: 'Đã hủy',
  [RegistrationStatus.Expired]: 'Hết hạn',
};

const STATUS_CLASS: Record<number, string> = {
  [RegistrationStatus.Pending]: 'badge warning',
  [RegistrationStatus.Submitted]: 'badge info',
  [RegistrationStatus.Approved]: 'badge success',
  [RegistrationStatus.Rejected]: 'badge danger',
  [RegistrationStatus.Cancelled]: 'badge neutral',
  [RegistrationStatus.Expired]: 'badge neutral',
};

export function StatusBadge({ status, label }: { status: number; label?: string }) {
  return <span className={STATUS_CLASS[status] ?? 'badge neutral'}>{label ?? STATUS_LABEL[status] ?? 'Không rõ'}</span>;
}

export function statusLabel(status: number): string {
  return STATUS_LABEL[status] ?? 'Không rõ';
}
