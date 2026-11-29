import { TestBed } from '@angular/core/testing';
import { StatusChipComponent } from './status-chip.component';

function render(kind: string, value: string | null): HTMLElement {
  const fixture = TestBed.createComponent(StatusChipComponent);
  fixture.componentRef.setInput('kind', kind);
  fixture.componentRef.setInput('value', value);
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('StatusChipComponent', () => {
  beforeEach(() => TestBed.configureTestingModule({ imports: [StatusChipComponent] }));

  it('marks hemolysis statuses as rule-derived', () => {
    const el = render('hemolysis', 'ThresholdExceeded');
    expect(el.textContent).toContain('Rule');
    expect(el.textContent).toContain('Threshold exceeded');
    expect(el.querySelector('.chip')?.className).toContain('tone-bad');
  });

  it('marks predicted risk as ML', () => {
    const el = render('risk', 'High');
    expect(el.textContent).toContain('ML');
    expect(el.textContent).toContain('High');
  });

  it('shows "Not verified" when no verified outcome exists', () => {
    const el = render('outcome', null);
    expect(el.textContent).toContain('Not verified');
    expect(el.textContent).not.toContain('Rule');
  });
});
