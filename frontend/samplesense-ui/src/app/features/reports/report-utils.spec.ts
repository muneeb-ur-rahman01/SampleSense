import { toCsv } from './report-utils';

describe('toCsv', () => {
  it('quotes values containing commas, quotes and new lines', () => {
    expect(toCsv(['A', 'B'], [['antecubital, right', 'say "hi"']])).toBe('A,B\r\n"antecubital, right","say ""hi"""');
  });

  it('neutralises spreadsheet formulas', () => {
    expect(toCsv(['A'], [['=HYPERLINK("x")'], ['+1'], ['-2'], ['@SUM(A1)']]))
      .toBe('A\r\n"\'=HYPERLINK(""x"")"\r\n\'+1\r\n\'-2\r\n\'@SUM(A1)');
  });

  it('writes empty cells for nulls and keeps numbers', () => {
    expect(toCsv(['A', 'B'], [[null, 0.0175]])).toBe('A,B\r\n,0.0175');
  });
});
