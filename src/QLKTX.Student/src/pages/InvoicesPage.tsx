import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useSearchParams } from 'react-router-dom';
import { getErrorMessage } from '../api/client';
import { downloadReceipt, getMyInvoices, payInvoice } from '../api/invoices';
import { StatusBadge, statusLabel } from '../components/StatusBadge';
import { InvoiceStatus, type Invoice } from '../types';

const PAYMENT_METHODS = [
  { value: 'VNPAY', label: 'VNPAY' },
  { value: 'MoMo', label: 'MoMo' },
  { value: 'BankTransfer', label: 'Chuyển khoản' },
  { value: 'QRCode', label: 'QR Code' },
];

const FILTERS = [
  { value: '', label: 'Tất cả' },
  { value: String(InvoiceStatus.Unpaid), label: 'Chưa thanh toán' },
  { value: String(InvoiceStatus.Overdue), label: 'Quá hạn' },
  { value: String(InvoiceStatus.Paid), label: 'Đã thanh toán' },
];

function formatMoney(value: number): string {
  return `${value.toLocaleString('vi-VN')} đ`;
}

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

function methodLabel(method?: string | null): string {
  return PAYMENT_METHODS.find((item) => item.value === method)?.label ?? method ?? '—';
}

function canPay(invoice: Invoice): boolean {
  const payableStatuses: readonly number[] = [
    InvoiceStatus.Unpaid,
    InvoiceStatus.Partial,
    InvoiceStatus.Overdue,
  ];
  return payableStatuses.includes(invoice.Status) && invoice.Amount > 0 && invoice.RemainingAmount > 0;
}

function InvoiceDetails({ invoice }: { invoice: Invoice }) {
  return (
    <div className="invoice-details">
      <div className="invoice-meta-grid">
        <div>
          <span className="muted small">Hợp đồng</span>
          <strong>{invoice.ContractCode ?? '—'}</strong>
        </div>
        <div>
          <span className="muted small">Phòng</span>
          <strong>{invoice.RoomNumber ? `${invoice.RoomNumber} - ${invoice.AreaName ?? ''}` : '—'}</strong>
        </div>
        <div>
          <span className="muted small">Kỳ thu</span>
          <strong>{invoice.BillingMonth}</strong>
        </div>
        <div>
          <span className="muted small">Hạn thanh toán</span>
          <strong className={invoice.IsOverdue ? 'text-danger' : ''}>{formatDate(invoice.DueDate)}</strong>
        </div>
        <div>
          <span className="muted small">Đã thanh toán</span>
          <strong>{formatMoney(invoice.PaidAmount)}</strong>
        </div>
        <div>
          <span className="muted small">Còn lại</span>
          <strong>{formatMoney(invoice.RemainingAmount)}</strong>
        </div>
        {invoice.PaidAt && (
          <div>
            <span className="muted small">Thanh toán lúc</span>
            <strong>
              {formatDateTime(invoice.PaidAt)} · {methodLabel(invoice.PaymentMethod)}
            </strong>
          </div>
        )}
        {invoice.TransactionId && (
          <div>
            <span className="muted small">Mã giao dịch</span>
            <strong>{invoice.TransactionId}</strong>
          </div>
        )}
      </div>

      {invoice.Details.length > 0 && (
        <div className="invoice-detail-table">
          <table>
            <thead>
              <tr>
                <th>Nội dung</th>
                <th>Số lượng</th>
                <th>Đơn giá</th>
                <th>Thành tiền</th>
              </tr>
            </thead>
            <tbody>
              {invoice.Details.map((detail) => (
                <tr key={detail.Id}>
                  <td>{detail.Description}</td>
                  <td>{detail.Quantity.toLocaleString('vi-VN')}</td>
                  <td>{formatMoney(detail.UnitPrice)}</td>
                  <td>{formatMoney(detail.Amount)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {invoice.Transactions.length > 0 && (
        <div className="invoice-transactions">
          <span className="muted small">Lịch sử giao dịch</span>
          <ul>
            {invoice.Transactions.map((tx) => (
              <li key={tx.Id}>
                <span className="chip">{tx.TransactionCode}</span>
                <span>{methodLabel(tx.PaymentMethod)}</span>
                <span>{formatMoney(tx.Amount)}</span>
                <span className="muted small">{formatDateTime(tx.CreatedAt)}</span>
              </li>
            ))}
          </ul>
        </div>
      )}

      {invoice.Notes && <p className="muted small">Ghi chú: {invoice.Notes}</p>}
    </div>
  );
}

export function InvoicesPage() {
  const queryClient = useQueryClient();
  const [searchParams, setSearchParams] = useSearchParams();
  const [statusFilter, setStatusFilter] = useState('');
  const [expandedId, setExpandedId] = useState<number | null>(null);
  const [methodById, setMethodById] = useState<Record<number, string>>({});
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const invoicesQuery = useQuery({
    queryKey: ['invoices', 'my', statusFilter],
    queryFn: () =>
      getMyInvoices({
        Status: statusFilter ? Number(statusFilter) : null,
      }),
  });

  useEffect(() => {
    if (searchParams.get('paid') === '1') {
      setMessage('Đã quay lại từ cổng thanh toán. Danh sách hóa đơn được làm mới.');
      void queryClient.invalidateQueries({ queryKey: ['invoices', 'my'] });
      const next = new URLSearchParams(searchParams);
      next.delete('paid');
      setSearchParams(next, { replace: true });
    }
  }, [queryClient, searchParams, setSearchParams]);

  const payMutation = useMutation({
    mutationFn: ({ invoice, method }: { invoice: Invoice; method: string }) =>
      payInvoice(invoice.Id, method, `${window.location.origin}/invoices?paid=1`),
    onSuccess: (init) => {
      setError(null);
      setMessage(`Đang mở cổng thanh toán cho hóa đơn ${init.InvoiceCode}...`);
      const popup = window.open(init.PaymentUrl, '_blank', 'noopener');
      if (!popup) {
        window.location.href = init.PaymentUrl;
      }
    },
    onError: (err) => {
      setMessage(null);
      setError(getErrorMessage(err));
    },
  });

  const receiptMutation = useMutation({
    mutationFn: (invoice: Invoice) => downloadReceipt(invoice.Id, invoice.InvoiceCode),
    onError: (err) => {
      setMessage(null);
      setError(getErrorMessage(err));
    },
  });

  const invoices = invoicesQuery.data?.Items ?? [];

  const summary = useMemo(() => {
    const payable = invoices.filter((invoice) => canPay(invoice));
    return {
      outstanding: payable.reduce((sum, invoice) => sum + invoice.RemainingAmount, 0),
      unpaidCount: payable.length,
      overdueCount: invoices.filter((invoice) => invoice.IsOverdue).length,
    };
  }, [invoices]);

  function handlePay(invoice: Invoice) {
    const method = methodById[invoice.Id] ?? 'VNPAY';
    setMessage(null);
    setError(null);
    payMutation.mutate({ invoice, method });
  }

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>Hóa đơn của tôi</h1>
          <p className="muted">Theo dõi các khoản phí ký túc xá và thanh toán trực tuyến</p>
        </div>
      </header>

      {message && <div className="alert success">{message}</div>}
      {error && <div className="alert danger">{error}</div>}

      <section className="invoice-summary">
        <div className="card">
          <span className="muted small">Còn phải thanh toán</span>
          <strong className="invoice-summary-value">{formatMoney(summary.outstanding)}</strong>
          <span className="muted small">{summary.unpaidCount} hóa đơn</span>
        </div>
        <div className="card">
          <span className="muted small">Hóa đơn quá hạn</span>
          <strong className="invoice-summary-value text-danger">{summary.overdueCount}</strong>
          <span className="muted small">Cần thanh toán sớm</span>
        </div>
      </section>

      <section className="card">
        <div className="card-title-row">
          <h2>Danh sách hóa đơn</h2>
          <select
            className="invoice-filter"
            value={statusFilter}
            onChange={(event) => setStatusFilter(event.target.value)}
          >
            {FILTERS.map((filter) => (
              <option key={filter.value} value={filter.value}>
                {filter.label}
              </option>
            ))}
          </select>
        </div>

        {invoicesQuery.isLoading && <p className="muted">Đang tải hóa đơn...</p>}
        {invoicesQuery.isError && <div className="alert danger">{getErrorMessage(invoicesQuery.error)}</div>}

        {!invoicesQuery.isLoading && invoices.length === 0 && (
          <div className="empty-state small">Không có hóa đơn nào</div>
        )}

        <ul className="invoice-list">
          {invoices.map((invoice) => {
            const expanded = expandedId === invoice.Id;
            const overdueLabel =
              invoice.IsOverdue && invoice.Status !== InvoiceStatus.Overdue
                ? `${statusLabel(invoice.Status)} · Quá hạn`
                : undefined;

            return (
              <li key={invoice.Id} className="invoice-item">
                <div className="invoice-head">
                  <div>
                    <h3>
                      {invoice.InvoiceTypeName} · {invoice.BillingMonth}
                    </h3>
                    <span className="muted small">
                      {invoice.InvoiceCode}
                      {invoice.RoomNumber ? ` · P.${invoice.RoomNumber}` : ''}
                    </span>
                  </div>
                  <div className="invoice-head-right">
                    <StatusBadge status={invoice.Status} label={overdueLabel} />
                    <div className="invoice-amount">
                      <strong>{formatMoney(invoice.RemainingAmount)}</strong>
                      <span className="muted small">còn lại / {formatMoney(invoice.Amount)}</span>
                    </div>
                  </div>
                </div>

                <div className="invoice-foot">
                  <span className={invoice.IsOverdue ? 'text-danger small' : 'muted small'}>
                    Hạn thanh toán: {formatDate(invoice.DueDate)}
                  </span>
                  <div className="invoice-actions">
                    <button
                      type="button"
                      className="button ghost"
                      onClick={() => setExpandedId(expanded ? null : invoice.Id)}
                    >
                      {expanded ? 'Thu gọn' : 'Chi tiết'}
                    </button>
                    <button
                      type="button"
                      className="button ghost"
                      onClick={() => receiptMutation.mutate(invoice)}
                      disabled={receiptMutation.isPending}
                    >
                      Phiếu thu
                    </button>
                    {canPay(invoice) && (
                      <div className="invoice-pay">
                        <select
                          value={methodById[invoice.Id] ?? 'VNPAY'}
                          onChange={(event) =>
                            setMethodById((current) => ({ ...current, [invoice.Id]: event.target.value }))
                          }
                        >
                          {PAYMENT_METHODS.map((method) => (
                            <option key={method.value} value={method.value}>
                              {method.label}
                            </option>
                          ))}
                        </select>
                        <button
                          type="button"
                          className="button primary"
                          onClick={() => handlePay(invoice)}
                          disabled={payMutation.isPending}
                        >
                          Thanh toán
                        </button>
                      </div>
                    )}
                  </div>
                </div>

                {expanded && <InvoiceDetails invoice={invoice} />}
              </li>
            );
          })}
        </ul>
      </section>

      <p className="muted small">
        Thanh toán được xử lý qua cổng mô phỏng (sandbox) trong môi trường phát triển. Giao dịch không phát sinh
        chi phí thật.
      </p>
    </div>
  );
}
