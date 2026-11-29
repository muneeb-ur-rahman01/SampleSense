type Cell = string | number | null;

/** Builds RFC 4180 CSV text. Cells starting with = + - @ are prefixed with ' so spreadsheets do not execute them. */
export function toCsv(header: string[], rows: Cell[][]): string {
  const escape = (value: Cell): string => {
    let text = value === null ? '' : String(value);
    if (/^[=+\-@\t\r]/.test(text)) text = `'${text}`;
    return /[",\r\n]/.test(text) ? `"${text.replace(/"/g, '""')}"` : text;
  };
  return [header, ...rows].map((row) => row.map(escape).join(',')).join('\r\n');
}

/** Triggers a browser download of the CSV (UTF-8 with BOM so Excel detects the encoding). */
export function downloadCsv(fileName: string, header: string[], rows: Cell[][]): void {
  const url = URL.createObjectURL(new Blob([`﻿${toCsv(header, rows)}`], { type: 'text/csv;charset=utf-8' }));
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.click();
  URL.revokeObjectURL(url);
}
