import type { SavedInvoice, SystemSettingsState } from './offlineStore';
import { formatNumEn, toEnglishDigits } from './formatters';

function esc(str: unknown): string {
  return String(str ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

function escEn(str: unknown): string {
  return esc(toEnglishDigits(str));
}

function escNum(val: number): string {
  return esc(Number.isFinite(val) ? toEnglishDigits(val) : '0');
}

function buildCopyHtml(inv: SavedInvoice, settings: SystemSettingsState, copyLabel: string): string {
  const is58 = settings.paperWidth === '58mm';
  const rows = inv.items
    .map(
      (it) => `
      <tr>
        <td style="text-align:right;font-weight:700">${esc(it.name)}</td>
        <td style="text-align:center">${escNum(it.qty)}</td>
        <td style="text-align:center">${escNum(it.price)}</td>
        <td style="text-align:left;font-weight:800">${escNum(it.qty * it.price - it.discount)}</td>
      </tr>`
    )
    .join('');

  return `
  <div class="slip ${is58 ? 'slip-58' : 'slip-80'}">
    <div class="badge">${esc(copyLabel)}</div>
    <div class="rname">${esc(settings.restaurantName || 'مطعم السعيد')}</div>
    <div class="sub">فاتورة مبيعات</div>
    <div class="dash"></div>
    <div class="meta">
      <div><b>رقم الفاتورة:</b> <span dir="ltr">${escEn(inv.no)}</span></div>
      <div><b>التاريخ:</b> <span dir="ltr">${escEn(inv.date)}</span></div>
      <div><b>الوقت:</b> <span dir="ltr">${escEn(inv.time)}</span></div>
      <div><b>الكاشير:</b> ${esc(inv.cashier)}</div>
      <div><b>الزبون:</b> ${esc(inv.customer)}</div>
      <div><b>نوع الطلب:</b> ${esc(inv.orderType ?? 'محلي')}</div>
    </div>
    <div class="dash"></div>
    <table>
      <thead>
        <tr>
          <th style="text-align:right">الوجبة</th>
          <th style="text-align:center">الكمية</th>
          <th style="text-align:center">السعر</th>
          <th style="text-align:left">الإجمالي</th>
        </tr>
      </thead>
      <tbody>${rows}</tbody>
    </table>
    <div class="dash"></div>
    <div class="totals">
      ${inv.discount > 0 ? `<div class="row"><span>الخصم:</span><span dir="ltr">${esc(formatNumEn(inv.discount))}</span></div>` : ''}
      ${inv.tax > 0 ? `<div class="row"><span>الضريبة:</span><span dir="ltr">${esc(formatNumEn(inv.tax))}</span></div>` : ''}
      ${inv.deliveryFee > 0 ? `<div class="row"><span>التوصيل:</span><span dir="ltr">${esc(formatNumEn(inv.deliveryFee))}</span></div>` : ''}
      <div class="row total"><span>الإجمالي:</span><span dir="ltr">${esc(formatNumEn(inv.total))}</span></div>
      <div class="row"><span>المدفوع:</span><span dir="ltr">${esc(formatNumEn(inv.paid))}</span></div>
      ${inv.remaining > 0 ? `<div class="row"><span>المتبقي:</span><span dir="ltr">${esc(formatNumEn(inv.remaining))}</span></div>` : ''}
      <div class="row"><span>الباقي:</span><span dir="ltr">${esc(formatNumEn(inv.change))}</span></div>
    </div>
    <div class="dash"></div>
    <div class="pay">طريقة الدفع: ${esc(inv.method)}</div>
    <div class="dash"></div>
    <div class="footer">${esc(settings.receiptFooter || 'شكرًا لزيارتكم')}</div>
  </div>`;
}

export function printDualThermalReceipt(
  inv: SavedInvoice,
  settings: SystemSettingsState
): { ok: boolean; message: string } {
  try {
    if (typeof window === 'undefined' || typeof document === 'undefined' || typeof window.print !== 'function') {
      return {
        ok: false,
        message: 'لم يتم العثور على طابعة. يرجى توصيل الطابعة أو اختيار طابعة من الإعدادات.',
      };
    }

    const is58 = settings.paperWidth === '58mm';
    const widthMm = is58 ? '58mm' : '80mm';

    const html = `<!doctype html>
<html lang="ar" dir="rtl">
<head>
<meta charset="utf-8" />
<style>
  @page { size: ${widthMm} auto; margin: 2mm; }
  body { font-family: Tahoma, Arial, sans-serif; color: #000; margin: 0; padding: 0; background: #fff; }
  .slip { width: 100%; max-width: ${is58 ? '54mm' : '74mm'}; margin: 0 auto 8mm auto; }
  .slip-58 { font-size: 10px; }
  .slip-80 { font-size: 11px; }
  .badge { border: 1px solid #000; border-radius: 4px; text-align: center; font-weight: 800; padding: 2px 6px; width: fit-content; margin: 0 auto 4px auto; }
  .rname { text-align: center; font-weight: 900; font-size: ${is58 ? '14px' : '16px'}; }
  .sub { text-align: center; font-weight: 700; margin-bottom: 4px; }
  .dash { border-top: 1px dashed #333; margin: 5px 0; }
  .meta div { margin: 1px 0; }
  table { width: 100%; border-collapse: collapse; font-size: inherit; }
  th { border-bottom: 1px solid #555; padding: 2px 1px; font-weight: 800; }
  td { padding: 2px 1px; }
  .totals .row { display: flex; justify-content: space-between; margin: 1px 0; }
  .totals .total { font-weight: 900; font-size: 12.5px; }
  .pay, .footer { text-align: center; font-weight: 700; margin-top: 3px; }
  .cut { text-align: center; font-size: 10px; color: #444; margin: 6px 0; page-break-after: always; }
</style>
</head>
<body>
  ${buildCopyHtml(inv, settings, 'نسخة العميل')}
  <div class="cut">✂ -------------------------------- ✂</div>
  ${buildCopyHtml(inv, settings, 'نسخة المطعم')}
</body>
</html>`;

    const iframe = document.createElement('iframe');
    iframe.style.position = 'fixed';
    iframe.style.right = '0';
    iframe.style.bottom = '0';
    iframe.style.width = '0';
    iframe.style.height = '0';
    iframe.style.border = '0';
    document.body.appendChild(iframe);

    iframe.onload = () => {
      try {
        iframe.contentWindow?.focus();
        iframe.contentWindow?.print();
      } catch {
        // Ignore restricted print contexts without crashing UI
      } finally {
        setTimeout(() => {
          if (iframe.parentNode) iframe.parentNode.removeChild(iframe);
        }, 1800);
      }
    };
    iframe.srcdoc = html;

    return {
      ok: true,
      message: `تم إرسال نسختي الفاتورة ${inv.no} (نسخة العميل + نسخة المطعم) للطباعة`,
    };
  } catch {
    return {
      ok: false,
      message: 'لم يتم العثور على طابعة. يرجى توصيل الطابعة أو اختيار طابعة من الإعدادات.',
    };
  }
}
