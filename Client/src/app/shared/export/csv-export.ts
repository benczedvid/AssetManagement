import { Injectable } from '@angular/core';

/** One column of a CSV export: its header text and how to read its value from a row. */
export interface CsvColumn<T> {
  readonly header: string;
  readonly value: (row: T) => string | number | null | undefined;
}

/** Excel in a Hungarian locale splits columns on semicolons, not commas. */
const CSV_SEPARATOR = ';';
const CSV_LINE_BREAK = '\r\n';
/** The byte order mark makes Excel read the file as UTF-8, so accented letters stay intact. */
const UTF8_BOM = '﻿';
/** Text cells starting with these characters would be evaluated as formulas by spreadsheet programs. */
const FORMULA_PREFIXES = ['=', '+', '-', '@', '\t', '\r'];

/** Builds a CSV document (with a UTF-8 BOM) from the rows, in the given column order. */
export function buildCsv<T>(rows: readonly T[], columns: readonly CsvColumn<T>[]): string {
  const header = columns.map(column => escapeCsvCell(column.header));
  const lines = rows.map(row => columns.map(column => escapeCsvCell(column.value(row))));

  return UTF8_BOM + [header, ...lines].map(cells => cells.join(CSV_SEPARATOR)).join(CSV_LINE_BREAK) + CSV_LINE_BREAK;
}

/** Offers files as downloads in the browser. Injectable so tests can capture the file instead. */
@Injectable({ providedIn: 'root' })
export class FileDownloader {
  /** Offers the CSV content as a file download. */
  downloadCsv(content: string, fileName: string): void {
    const blob = new Blob([content], { type: 'text/csv;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');

    link.href = url;
    link.download = fileName;
    link.style.display = 'none';
    document.body.appendChild(link);
    link.click();
    link.remove();

    setTimeout(() => URL.revokeObjectURL(url));
  }
}

function escapeCsvCell(value: string | number | null | undefined): string {
  if (value === null || value === undefined) {
    return '';
  }

  if (typeof value === 'number') {
    return String(value);
  }

  const text = FORMULA_PREFIXES.some(prefix => value.startsWith(prefix)) ? `'${value}` : value;

  return /[";\r\n]/.test(text) ? `"${text.replace(/"/g, '""')}"` : text;
}
