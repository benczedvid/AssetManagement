import { buildCsv, CsvColumn } from './csv-export';

interface Row {
  readonly name: string | null;
  readonly count: number;
}

const columns: CsvColumn<Row>[] = [
  { header: 'Név', value: row => row.name },
  { header: 'Darab', value: row => row.count },
];

describe('buildCsv', () => {
  it('should start with a UTF-8 BOM and use semicolons and CRLF line breaks', () => {
    const csv = buildCsv([{ name: 'Árvíztűrő', count: 3 }], columns);

    expect(csv).toBe('﻿Név;Darab\r\nÁrvíztűrő;3\r\n');
  });

  it('should write only the header when there are no rows', () => {
    expect(buildCsv([], columns)).toBe('﻿Név;Darab\r\n');
  });

  it('should leave empty values blank', () => {
    expect(buildCsv([{ name: null, count: 0 }], columns)).toBe('﻿Név;Darab\r\n;0\r\n');
  });

  it('should quote values containing separators, quotes or line breaks', () => {
    const csv = buildCsv(
      [
        { name: 'a;b', count: 1 },
        { name: 'say "hi"', count: 2 },
        { name: 'two\nlines', count: 3 },
      ],
      columns,
    );

    expect(csv.split('\r\n').slice(1, 4)).toEqual(['"a;b";1', '"say ""hi""";2', '"two\nlines";3']);
  });

  it('should neutralise text that a spreadsheet would run as a formula', () => {
    const csv = buildCsv([{ name: '=HYPERLINK("x")', count: 1 }], columns);

    expect(csv.split('\r\n')[1]).toBe('"\'=HYPERLINK(""x"")";1');
  });
});
