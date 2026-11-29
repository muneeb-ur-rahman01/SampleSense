import { EnumLabelPipe } from './enum-label.pipe';

describe('EnumLabelPipe', () => {
  const pipe = new EnumLabelPipe();

  it('turns enum names into readable labels', () => {
    expect(pipe.transform('ThresholdExceeded')).toBe('Threshold exceeded');
    expect(pipe.transform('ServiceUnavailable')).toBe('Service unavailable');
    expect(pipe.transform('LabTechnician')).toBe('Lab technician');
  });

  it('uses the empty label for missing values', () => {
    expect(pipe.transform(null)).toBe('—');
    expect(pipe.transform(undefined, 'Not verified')).toBe('Not verified');
  });
});
