import { api } from './client';
import type { Invoice, InvoiceFilter, PagedResult, PaymentInit, Result } from '../types';

export async function getMyInvoices(filter: InvoiceFilter = {}): Promise<PagedResult<Invoice>> {
  const { data } = await api.get<PagedResult<Invoice>>('/api/invoices/my', {
    params: { Page: 1, PageSize: 50, ...filter },
  });
  return data;
}

export async function payInvoice(
  id: number,
  paymentMethod: string,
  returnUrl: string,
): Promise<PaymentInit> {
  const { data } = await api.post<Result<PaymentInit>>(`/api/invoices/${id}/pay`, {
    PaymentMethod: paymentMethod,
    ReturnUrl: returnUrl,
  });

  if (!data.IsSuccess || !data.Value) {
    throw new Error(data.Error ?? 'Không thể khởi tạo thanh toán');
  }

  return data.Value;
}

export async function downloadReceipt(id: number, invoiceCode: string): Promise<void> {
  const response = await api.get(`/api/invoices/${id}/receipt`, { responseType: 'blob' });
  const url = URL.createObjectURL(response.data as Blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = `${invoiceCode}.pdf`;
  document.body.appendChild(link);
  link.click();
  link.remove();
  URL.revokeObjectURL(url);
}
