import {
  formatDateDMY,
  formatDateISO,
  formatNumEn,
  formatTime24,
  formatTimeHM,
  toEnglishDigits,
} from './formatters';

export interface PdfBackupPayload {
  restaurantName: string;
  subtitle: string;
  address: string;
  phone: string;
  currency: string;
  products: Array<{
    code: string;
    name: string;
    category: string;
    price: number;
    stock: number;
  }>;
  invoices: Array<{
    no: string;
    date: string;
    customer: string;
    cashier: string;
    total: number;
    method: string;
  }>;
  expenses: Array<{
    date: string;
    cat: string;
    amount: number;
    desc: string;
  }>;
}

function fmtCur(value: number | string, currency?: string): string {
  const cur = (currency ?? '').trim();
  const formatted = typeof value === 'number' ? formatNumEn(value) : toEnglishDigits(value);
  return cur ? `${formatted} ${cur}` : formatted;
}

function encodeAscii(str: string): Uint8Array {
  const arr = new Uint8Array(str.length);
  for (let i = 0; i < str.length; i++) {
    arr[i] = str.charCodeAt(i) & 0xff;
  }
  return arr;
}

function buildSinglePageJpegPdf(jpegBytes: Uint8Array, imgWidth: number, imgHeight: number): Blob {
  const pageWidth = 595;
  const pageHeight = 842;
  const contentStream = `q\n${pageWidth} 0 0 ${pageHeight} 0 0 cm\n/Im1 Do\nQ\n`;
  const contentBytes = encodeAscii(contentStream);

  const chunks: Uint8Array[] = [];
  const offsets: number[] = [0];
  let cursor = 0;

  const pushBytes = (bytes: Uint8Array) => {
    chunks.push(bytes);
    cursor += bytes.length;
  };
  const pushStr = (text: string) => pushBytes(encodeAscii(text));

  pushStr('%PDF-1.4\n');

  // 1: Catalog
  offsets.push(cursor);
  pushStr('1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n');

  // 2: Pages
  offsets.push(cursor);
  pushStr('2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n');

  // 3: Page
  offsets.push(cursor);
  pushStr(
    `3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 ${pageWidth} ${pageHeight}] /Resources << /XObject << /Im1 4 0 R >> >> /Contents 5 0 R >>\nendobj\n`
  );

  // 4: Image XObject
  offsets.push(cursor);
  pushStr(
    `4 0 obj\n<< /Type /XObject /Subtype /Image /Width ${imgWidth} /Height ${imgHeight} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length ${jpegBytes.length} >>\nstream\n`
  );
  pushBytes(jpegBytes);
  pushStr('\nendstream\nendobj\n');

  // 5: Content stream
  offsets.push(cursor);
  pushStr(`5 0 obj\n<< /Length ${contentBytes.length} >>\nstream\n`);
  pushBytes(contentBytes);
  pushStr('endstream\nendobj\n');

  const xrefStart = cursor;
  pushStr(`xref\n0 ${offsets.length}\n`);
  pushStr('0000000000 65535 f \n');
  for (let i = 1; i < offsets.length; i++) {
    pushStr(`${String(offsets[i]).padStart(10, '0')} 00000 n \n`);
  }
  pushStr(`trailer\n<< /Size ${offsets.length} /Root 1 0 R >>\nstartxref\n${xrefStart}\n%%EOF`);

  return new Blob(chunks as unknown as BlobPart[], { type: 'application/pdf' });
}

export function downloadSystemBackupPdf(payload: PdfBackupPayload): string {
  const width = 1240;
  const height = 1754;
  const canvas = document.createElement('canvas');
  canvas.width = width;
  canvas.height = height;

  const ctx = canvas.getContext('2d');
  if (!ctx) {
    throw new Error('Canvas 2D context unavailable');
  }

  // White A4 background
  ctx.fillStyle = '#FFFFFF';
  ctx.fillRect(0, 0, width, height);

  // Purple top header banner
  const grad = ctx.createLinearGradient(0, 0, width, 0);
  grad.addColorStop(0, '#451C68');
  grad.addColorStop(0.5, '#5B2C83');
  grad.addColorStop(1, '#7339A3');
  ctx.fillStyle = grad;
  ctx.fillRect(0, 0, width, 155);

  ctx.fillStyle = '#F2C94C';
  ctx.fillRect(0, 155, width, 6);

  const now = new Date();
  const stamp = `${formatDateDMY(now)} ${formatTimeHM(now)}`;

  ctx.direction = 'rtl';
  ctx.textAlign = 'right';
  ctx.fillStyle = '#FFFFFF';
  ctx.font = 'bold 38px Cairo, Tahoma, sans-serif';
  ctx.fillText(toEnglishDigits(`${payload.restaurantName} — نسخة احتياطية شاملة (PDF)`), width - 56, 68);

  ctx.font = '22px Cairo, Tahoma, sans-serif';
  ctx.fillStyle = '#F3EAFA';
  ctx.fillText(toEnglishDigits(`${payload.subtitle} | العنوان: ${payload.address} | الهاتف: ${payload.phone}`), width - 56, 108);

  ctx.textAlign = 'left';
  ctx.font = 'bold 20px Cairo, Tahoma, sans-serif';
  ctx.fillStyle = '#F2C94C';
  ctx.fillText(`تاريخ النسخة: ${stamp}`, 56, 108);

  // Summary cards strip
  const totalSales = payload.invoices.reduce((acc, i) => acc + i.total, 0);
  const totalExpenses = payload.expenses.reduce((acc, e) => acc + e.amount, 0);

  ctx.direction = 'rtl';
  ctx.fillStyle = '#F6F0FC';
  ctx.strokeStyle = '#C7B9DC';
  ctx.lineWidth = 2;
  ctx.fillRect(56, 190, width - 112, 92);
  ctx.strokeRect(56, 190, width - 112, 92);

  ctx.fillStyle = '#461D6B';
  ctx.textAlign = 'right';
  ctx.font = 'bold 24px Cairo, Tahoma, sans-serif';
  ctx.fillText(
    toEnglishDigits(
      `ملخص النظام: الأصناف (${payload.products.length})  |  الفواتير (${payload.invoices.length})  |  إجمالي المبيعات (${fmtCur(totalSales, payload.currency)})  |  المصروفات (${fmtCur(totalExpenses, payload.currency)})`
    ),
    width - 80,
    245
  );

  // Section 1: Products Table
  let y = 330;
  ctx.fillStyle = '#461D6B';
  ctx.font = 'bold 26px Cairo, Tahoma, sans-serif';
  ctx.fillText('1. قائمة الأصناف والمخزون:', width - 56, y);
  y += 22;

  const drawTableHeader = (cols: Array<{ label: string; x: number; w: number; align: CanvasTextAlign }>, topY: number) => {
    ctx.fillStyle = '#5B2C83';
    ctx.fillRect(56, topY, width - 112, 46);
    ctx.fillStyle = '#FFFFFF';
    ctx.font = 'bold 20px Cairo, Tahoma, sans-serif';
    cols.forEach((c) => {
      ctx.textAlign = c.align;
      const textX = c.align === 'center' ? c.x + c.w / 2 : c.align === 'right' ? c.x + c.w - 14 : c.x + 14;
      ctx.fillText(c.label, textX, topY + 30);
    });
  };

  const prodCols = [
    { label: 'المخزون', x: 56, w: 180, align: 'center' as CanvasTextAlign },
    { label: 'السعر', x: 236, w: 190, align: 'center' as CanvasTextAlign },
    { label: 'التصنيف', x: 426, w: 230, align: 'center' as CanvasTextAlign },
    { label: 'اسم الوجبة', x: 656, w: 348, align: 'right' as CanvasTextAlign },
    { label: 'الكود', x: 1004, w: 180, align: 'center' as CanvasTextAlign },
  ];
  drawTableHeader(prodCols, y);
  y += 46;

  payload.products.slice(0, 12).forEach((p, idx) => {
    ctx.fillStyle = idx % 2 === 0 ? '#FFFFFF' : '#FAF7FE';
    ctx.fillRect(56, y, width - 112, 42);
    ctx.strokeStyle = '#E5DCF2';
    ctx.lineWidth = 1;
    ctx.strokeRect(56, y, width - 112, 42);

    ctx.fillStyle = '#241438';
    ctx.font = '19px Cairo, Tahoma, sans-serif';
    const values = [formatNumEn(p.stock), fmtCur(p.price, payload.currency), p.category, p.name, toEnglishDigits(p.code)];
    prodCols.forEach((c, i) => {
      ctx.textAlign = c.align;
      const textX = c.align === 'center' ? c.x + c.w / 2 : c.align === 'right' ? c.x + c.w - 14 : c.x + 14;
      ctx.fillText(toEnglishDigits(values[i]), textX, y + 28);
    });
    y += 42;
  });

  // Section 2: Invoices Table
  y += 46;
  ctx.fillStyle = '#461D6B';
  ctx.textAlign = 'right';
  ctx.font = 'bold 26px Cairo, Tahoma, sans-serif';
  ctx.fillText('2. سجل الفواتير المحفوظة:', width - 56, y);
  y += 22;

  const invCols = [
    { label: 'طريقة الدفع', x: 56, w: 190, align: 'center' as CanvasTextAlign },
    { label: 'الإجمالي', x: 246, w: 200, align: 'center' as CanvasTextAlign },
    { label: 'الكاشير', x: 446, w: 190, align: 'center' as CanvasTextAlign },
    { label: 'اسم الزبون', x: 636, w: 230, align: 'right' as CanvasTextAlign },
    { label: 'التاريخ', x: 866, w: 168, align: 'center' as CanvasTextAlign },
    { label: 'رقم الفاتورة', x: 1034, w: 150, align: 'center' as CanvasTextAlign },
  ];
  drawTableHeader(invCols, y);
  y += 46;

  payload.invoices.slice(0, 8).forEach((inv, idx) => {
    ctx.fillStyle = idx % 2 === 0 ? '#FFFFFF' : '#FAF7FE';
    ctx.fillRect(56, y, width - 112, 42);
    ctx.strokeStyle = '#E5DCF2';
    ctx.strokeRect(56, y, width - 112, 42);

    ctx.fillStyle = '#241438';
    ctx.font = '19px Cairo, Tahoma, sans-serif';
    const values = [inv.method, fmtCur(inv.total, payload.currency), inv.cashier, inv.customer, toEnglishDigits(inv.date), toEnglishDigits(inv.no)];
    invCols.forEach((c, i) => {
      ctx.textAlign = c.align;
      const textX = c.align === 'center' ? c.x + c.w / 2 : c.align === 'right' ? c.x + c.w - 14 : c.x + 14;
      ctx.fillText(toEnglishDigits(values[i]), textX, y + 28);
    });
    y += 42;
  });

  // Section 3: Expenses Table
  y += 46;
  ctx.fillStyle = '#461D6B';
  ctx.textAlign = 'right';
  ctx.font = 'bold 26px Cairo, Tahoma, sans-serif';
  ctx.fillText('3. سجل المصروفات:', width - 56, y);
  y += 22;

  const expCols = [
    { label: 'المبلغ', x: 56, w: 220, align: 'center' as CanvasTextAlign },
    { label: 'البيان', x: 276, w: 488, align: 'right' as CanvasTextAlign },
    { label: 'البند', x: 764, w: 210, align: 'center' as CanvasTextAlign },
    { label: 'التاريخ', x: 974, w: 210, align: 'center' as CanvasTextAlign },
  ];
  drawTableHeader(expCols, y);
  y += 46;

  payload.expenses.slice(0, 5).forEach((ex, idx) => {
    ctx.fillStyle = idx % 2 === 0 ? '#FFFFFF' : '#FAF7FE';
    ctx.fillRect(56, y, width - 112, 42);
    ctx.strokeStyle = '#E5DCF2';
    ctx.strokeRect(56, y, width - 112, 42);

    ctx.fillStyle = '#241438';
    ctx.font = '19px Cairo, Tahoma, sans-serif';
    const values = [fmtCur(ex.amount, payload.currency), ex.desc, ex.cat, toEnglishDigits(ex.date)];
    expCols.forEach((c, i) => {
      ctx.textAlign = c.align;
      const textX = c.align === 'center' ? c.x + c.w / 2 : c.align === 'right' ? c.x + c.w - 14 : c.x + 14;
      ctx.fillText(toEnglishDigits(values[i]), textX, y + 28);
    });
    y += 42;
  });

  // Footer
  ctx.fillStyle = '#65577A';
  ctx.textAlign = 'center';
  ctx.font = 'bold 18px Cairo, Tahoma, sans-serif';
  ctx.fillText(`${payload.restaurantName} — نظام الكاشير المحلي Offline 100% | صفحة 1 من 1`, width / 2, height - 46);

  const dataUrl = canvas.toDataURL('image/jpeg', 0.92);
  const base64 = dataUrl.split(',')[1];
  const binStr = atob(base64);
  const jpegBytes = new Uint8Array(binStr.length);
  for (let i = 0; i < binStr.length; i++) {
    jpegBytes[i] = binStr.charCodeAt(i);
  }

  const pdfBlob = buildSinglePageJpegPdf(jpegBytes, width, height);
  const fileName = `AlSaeedPOS_Backup_${formatDateISO(now)}.pdf`;

  const url = URL.createObjectURL(pdfBlob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);
  setTimeout(() => URL.revokeObjectURL(url), 4000);

  return fileName;
}

export interface LargeProductsPdfPayload {
  restaurantName: string;
  address: string;
  phone: string;
  currency: string;
  receiptFooter: string;
  products: Array<{
    code: string;
    name: string;
    category: string;
    unit: string;
    price: number;
    active: boolean;
  }>;
}

export function downloadProductsLargeA4Pdf(payload: LargeProductsPdfPayload): string {
  const width = 1240;
  const height = 1754;
  const canvas = document.createElement('canvas');
  canvas.width = width;
  canvas.height = height;

  const ctx = canvas.getContext('2d');
  if (!ctx) {
    throw new Error('Canvas 2D context unavailable');
  }

  ctx.fillStyle = '#FFFFFF';
  ctx.fillRect(0, 0, width, height);

  const grad = ctx.createLinearGradient(0, 0, width, 0);
  grad.addColorStop(0, '#451C68');
  grad.addColorStop(0.5, '#5B2C83');
  grad.addColorStop(1, '#7339A3');
  ctx.fillStyle = grad;
  ctx.fillRect(0, 0, width, 165);

  ctx.fillStyle = '#F2C94C';
  ctx.fillRect(0, 165, width, 6);

  const now = new Date();
  const dateStr = formatDateDMY(now);
  const timeStr = formatTime24(now);

  ctx.direction = 'rtl';
  ctx.textAlign = 'center';
  ctx.fillStyle = '#FFFFFF';
  ctx.font = 'bold 42px Cairo, Tahoma, sans-serif';
  ctx.fillText(toEnglishDigits(payload.restaurantName), width / 2, 68);

  ctx.font = 'bold 25px Cairo, Tahoma, sans-serif';
  ctx.fillStyle = '#F2C94C';
  ctx.fillText('قائمة الأصناف والأسعار', width / 2, 110);

  ctx.font = '19px Cairo, Tahoma, sans-serif';
  ctx.fillStyle = '#F3EAFA';
  ctx.fillText(
    toEnglishDigits(`العنوان: ${payload.address}  |  الهاتف: ${payload.phone}  |  التاريخ: ${dateStr}  |  الوقت: ${timeStr}`),
    width / 2,
    146
  );

  let y = 215;
  const cols = [
    { label: 'الحالة', x: 56, w: 120, align: 'center' as CanvasTextAlign },
    { label: 'السعر', x: 176, w: 175, align: 'center' as CanvasTextAlign },
    { label: 'الوحدة', x: 351, w: 140, align: 'center' as CanvasTextAlign },
    { label: 'التصنيف', x: 491, w: 190, align: 'center' as CanvasTextAlign },
    { label: 'اسم الوجبة', x: 681, w: 315, align: 'right' as CanvasTextAlign },
    { label: 'الكود', x: 996, w: 118, align: 'center' as CanvasTextAlign },
    { label: 'م', x: 1114, w: 70, align: 'center' as CanvasTextAlign },
  ];

  ctx.fillStyle = '#5B2C83';
  ctx.fillRect(56, y, width - 112, 50);
  ctx.fillStyle = '#FFFFFF';
  ctx.font = 'bold 21px Cairo, Tahoma, sans-serif';
  cols.forEach((c) => {
    ctx.textAlign = c.align;
    const textX = c.align === 'center' ? c.x + c.w / 2 : c.x + c.w - 14;
    ctx.fillText(c.label, textX, y + 32);
  });
  y += 50;

  payload.products.slice(0, 24).forEach((p, idx) => {
    ctx.fillStyle = idx % 2 === 0 ? '#FFFFFF' : '#FAF7FE';
    ctx.fillRect(56, y, width - 112, 46);
    ctx.strokeStyle = '#D5C8E6';
    ctx.lineWidth = 1;
    ctx.strokeRect(56, y, width - 112, 46);

    ctx.fillStyle = '#241438';
    ctx.font = '20px Cairo, Tahoma, sans-serif';
    const values = [
      p.active ? 'فعال' : 'موقوف',
      fmtCur(p.price, payload.currency),
      p.unit,
      p.category,
      p.name,
      p.code,
      String(idx + 1),
    ];
    cols.forEach((c, i) => {
      ctx.textAlign = c.align;
      const textX = c.align === 'center' ? c.x + c.w / 2 : c.x + c.w - 14;
      ctx.fillText(toEnglishDigits(values[i]), textX, y + 30);
    });
    y += 46;
  });

  y += 30;
  const activeCount = payload.products.filter((p) => p.active).length;
  const totalPrices = payload.products.reduce((acc, p) => acc + p.price, 0);

  ctx.fillStyle = '#F3ECF9';
  ctx.strokeStyle = '#632C91';
  ctx.lineWidth = 2;
  ctx.fillRect(56, y, width - 112, 74);
  ctx.strokeRect(56, y, width - 112, 74);

  ctx.fillStyle = '#461D6B';
  ctx.textAlign = 'center';
  ctx.font = 'bold 24px Cairo, Tahoma, sans-serif';
  ctx.fillText(
    toEnglishDigits(
      `إجمالي عدد الأصناف: ${payload.products.length}   |   الأصناف الفعالة: ${activeCount}   |   مجموع الأسعار: ${fmtCur(totalPrices, payload.currency)}`
    ),
    width / 2,
    y + 46
  );

  ctx.fillStyle = '#65577A';
  ctx.font = 'bold 20px Cairo, Tahoma, sans-serif';
  ctx.fillText(toEnglishDigits(`${payload.restaurantName} — ${payload.receiptFooter || 'شكرًا لزيارتكم'}`), width / 2, height - 48);

  const dataUrl = canvas.toDataURL('image/jpeg', 0.92);
  const base64 = dataUrl.split(',')[1];
  const binStr = atob(base64);
  const jpegBytes = new Uint8Array(binStr.length);
  for (let i = 0; i < binStr.length; i++) {
    jpegBytes[i] = binStr.charCodeAt(i);
  }

  const pdfBlob = buildSinglePageJpegPdf(jpegBytes, width, height);
  const fileName = `AlSaeedPOS_Products_${formatDateISO(now)}.pdf`;

  const url = URL.createObjectURL(pdfBlob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);
  setTimeout(() => URL.revokeObjectURL(url), 4000);

  return fileName;
}

export interface LargeDocPdfPayload {
  filePrefix: string;
  restaurantName: string;
  address: string;
  phone: string;
  title: string;
  meta: string;
  periodLabel?: string;
  infoRows?: Array<{ label: string; value: string }>;
  columns: string[];
  rows: string[][];
  summaryLine: string;
  footerNote: string;
  showSignatures?: boolean;
}

export function downloadLargeDocumentA4Pdf(payload: LargeDocPdfPayload): string {
  const width = 1240;
  const height = 1754;
  const canvas = document.createElement('canvas');
  canvas.width = width;
  canvas.height = height;

  const ctx = canvas.getContext('2d');
  if (!ctx) {
    throw new Error('Canvas 2D context unavailable');
  }

  const now = new Date();
  const printStamp = `${formatDateDMY(now)} ${formatTime24(now)}`;

  ctx.fillStyle = '#FFFFFF';
  ctx.fillRect(0, 0, width, height);

  const grad = ctx.createLinearGradient(0, 0, width, 0);
  grad.addColorStop(0, '#451C68');
  grad.addColorStop(0.5, '#5B2C83');
  grad.addColorStop(1, '#7339A3');
  ctx.fillStyle = grad;
  ctx.fillRect(0, 0, width, 178);

  ctx.fillStyle = '#F2C94C';
  ctx.fillRect(0, 178, width, 7);

  ctx.direction = 'rtl';
  ctx.textAlign = 'center';
  ctx.fillStyle = '#FFFFFF';
  ctx.font = 'bold 40px Cairo, Tahoma, sans-serif';
  ctx.fillText(toEnglishDigits(payload.restaurantName), width / 2, 60);

  ctx.font = 'bold 26px Cairo, Tahoma, sans-serif';
  ctx.fillStyle = '#F2C94C';
  ctx.fillText(toEnglishDigits(payload.title), width / 2, 102);

  ctx.font = '18px Cairo, Tahoma, sans-serif';
  ctx.fillStyle = '#F3EAFA';
  const headerMeta = [
    payload.periodLabel ? toEnglishDigits(payload.periodLabel) : '',
    toEnglishDigits(payload.meta),
    `تاريخ الطباعة: ${printStamp}`,
  ]
    .filter(Boolean)
    .join('  |  ');
  ctx.fillText(headerMeta, width / 2, 146);

  let y = 215;

  if (payload.infoRows && payload.infoRows.length > 0) {
    payload.infoRows.forEach((info, idx) => {
      ctx.fillStyle = idx % 2 === 0 ? '#FAF7FE' : '#FFFFFF';
      ctx.fillRect(56, y, width - 112, 46);
      ctx.strokeStyle = '#C7B9DC';
      ctx.lineWidth = 1;
      ctx.strokeRect(56, y, width - 112, 46);

      ctx.fillStyle = '#E3D8F3';
      ctx.fillRect(width - 376, y, 320, 46);
      ctx.strokeRect(width - 376, y, 320, 46);

      ctx.fillStyle = '#461D6B';
      ctx.textAlign = 'right';
      ctx.font = 'bold 20px Cairo, Tahoma, sans-serif';
      ctx.fillText(toEnglishDigits(info.label), width - 72, y + 30);

      ctx.fillStyle = '#1A1325';
      ctx.font = 'bold 20px Cairo, Tahoma, sans-serif';
      ctx.fillText(toEnglishDigits(info.value), width - 394, y + 30);
      y += 46;
    });
    y += 22;
  }

  if (payload.columns.length > 0) {
    const colCount = payload.columns.length;
    const totalTableW = width - 112;
    const colW = totalTableW / colCount;

    ctx.fillStyle = '#5B2C83';
    ctx.fillRect(56, y, totalTableW, 48);
    ctx.fillStyle = '#FFFFFF';
    ctx.font = 'bold 19px Cairo, Tahoma, sans-serif';
    ctx.textAlign = 'center';

    payload.columns.forEach((colLabel, i) => {
      const boxX = width - 56 - (i + 1) * colW;
      ctx.fillText(toEnglishDigits(colLabel), boxX + colW / 2, y + 31);
    });
    y += 48;

    payload.rows.slice(0, 20).forEach((rowVals, rIdx) => {
      ctx.fillStyle = rIdx % 2 === 0 ? '#FFFFFF' : '#FAF7FE';
      ctx.fillRect(56, y, totalTableW, 44);
      ctx.strokeStyle = '#D5C8E6';
      ctx.lineWidth = 1;
      ctx.strokeRect(56, y, totalTableW, 44);

      ctx.fillStyle = '#241438';
      ctx.font = '18px Cairo, Tahoma, sans-serif';
      ctx.textAlign = 'center';
      rowVals.forEach((val, cIdx) => {
        if (cIdx < colCount) {
          const boxX = width - 56 - (cIdx + 1) * colW;
          const enVal = toEnglishDigits(val);
          const clipped = enVal.length > 26 ? enVal.slice(0, 25) + '…' : enVal;
          ctx.fillText(clipped, boxX + colW / 2, y + 29);
        }
      });
      y += 44;
    });
    y += 24;
  }

  ctx.fillStyle = '#F3ECF9';
  ctx.strokeStyle = '#632C91';
  ctx.lineWidth = 2;
  ctx.fillRect(56, y, width - 112, 74);
  ctx.strokeRect(56, y, width - 112, 74);

  ctx.fillStyle = '#461D6B';
  ctx.textAlign = 'center';
  ctx.font = 'bold 22px Cairo, Tahoma, sans-serif';
  ctx.fillText(toEnglishDigits(payload.summaryLine), width / 2, y + 45);
  y += 108;

  if (payload.showSignatures !== false && y < height - 120) {
    ctx.fillStyle = '#3B2A52';
    ctx.font = 'bold 20px Cairo, Tahoma, sans-serif';
    ctx.textAlign = 'right';
    ctx.fillText('توقيع المستلم / المسؤول: ________________________', width - 80, y + 20);
    ctx.textAlign = 'left';
    ctx.fillText('توقيع الإدارة / المحاسب: ________________________', 80, y + 20);
  }

  ctx.fillStyle = '#65577A';
  ctx.textAlign = 'center';
  ctx.font = 'bold 19px Cairo, Tahoma, sans-serif';
  ctx.fillText(toEnglishDigits(`${payload.restaurantName} — ${payload.footerNote}`), width / 2, height - 46);

  const dataUrl = canvas.toDataURL('image/jpeg', 0.92);
  const base64 = dataUrl.split(',')[1];
  const binStr = atob(base64);
  const jpegBytes = new Uint8Array(binStr.length);
  for (let i = 0; i < binStr.length; i++) {
    jpegBytes[i] = binStr.charCodeAt(i);
  }

  const pdfBlob = buildSinglePageJpegPdf(jpegBytes, width, height);
  const fileName = `${payload.filePrefix}_${formatDateISO(now)}.pdf`;

  const url = URL.createObjectURL(pdfBlob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);
  setTimeout(() => URL.revokeObjectURL(url), 4000);

  return fileName;
}
