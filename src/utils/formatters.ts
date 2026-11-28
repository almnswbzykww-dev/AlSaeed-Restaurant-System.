export function toEnglishDigits(value: unknown): string {
  return String(value ?? '')
    .replace(/[\u0660-\u0669]/g, (ch) => String(ch.charCodeAt(0) - 0x0660))
    .replace(/[\u06F0-\u06F9]/g, (ch) => String(ch.charCodeAt(0) - 0x06f0))
    .replace(/\u066B/g, '.')
    .replace(/\u066C/g, ',');
}

export function pad2(n: number): string {
  return String(Math.trunc(n)).padStart(2, '0');
}

export function formatDateDMY(d: Date | string = new Date()): string {
  if (d instanceof Date) {
    return `${pad2(d.getDate())}/${pad2(d.getMonth() + 1)}/${d.getFullYear()}`;
  }
  const clean = toEnglishDigits(d).trim();
  const isoMatch = clean.match(/^(\d{4})-(\d{1,2})-(\d{1,2})/);
  if (isoMatch) {
    return `${pad2(Number(isoMatch[3]))}/${pad2(Number(isoMatch[2]))}/${isoMatch[1]}`;
  }
  const dmyMatch = clean.match(/^(\d{1,2})\/(\d{1,2})\/(\d{4})/);
  if (dmyMatch) {
    return `${pad2(Number(dmyMatch[1]))}/${pad2(Number(dmyMatch[2]))}/${dmyMatch[3]}`;
  }
  const parsed = new Date(clean);
  if (!Number.isNaN(parsed.getTime())) {
    return `${pad2(parsed.getDate())}/${pad2(parsed.getMonth() + 1)}/${parsed.getFullYear()}`;
  }
  return clean;
}

export function formatDateISO(d: Date = new Date()): string {
  return `${d.getFullYear()}-${pad2(d.getMonth() + 1)}-${pad2(d.getDate())}`;
}

export function formatTime24(d: Date = new Date()): string {
  return `${pad2(d.getHours())}:${pad2(d.getMinutes())}:${pad2(d.getSeconds())}`;
}

export function formatTimeHM(d: Date = new Date()): string {
  return `${pad2(d.getHours())}:${pad2(d.getMinutes())}`;
}

export function formatDateTimeDMY(d: Date = new Date()): string {
  return `${formatDateDMY(d)} ${formatTime24(d)}`;
}

export function formatNumEn(value: number | string, fractionDigits?: number): string {
  const numeric = typeof value === 'number' ? value : Number(toEnglishDigits(value).replace(/,/g, '').trim());
  if (!Number.isFinite(numeric)) {
    return toEnglishDigits(value);
  }
  const formatted =
    typeof fractionDigits === 'number'
      ? numeric.toLocaleString('en-US', {
          minimumFractionDigits: fractionDigits,
          maximumFractionDigits: fractionDigits,
        })
      : numeric.toLocaleString('en-US');
  return toEnglishDigits(formatted);
}

export function normalizeDateStringEn(raw: unknown): string {
  return toEnglishDigits(raw).trim();
}
