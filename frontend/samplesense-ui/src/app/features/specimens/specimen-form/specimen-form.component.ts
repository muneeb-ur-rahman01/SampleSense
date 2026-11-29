import { Component, inject, OnInit, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormArray, NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatAutocompleteModule } from '@angular/material/autocomplete';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged, of, switchMap } from 'rxjs';
import { AgeCategory } from '../../../core/models/common.model';
import { Collector, Patient } from '../../../core/models/specimen.model';
import { ApiService } from '../../../core/services/api.service';
import { NotificationService } from '../../../core/services/notification.service';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { CODE_HINT, codeValidators } from '../../../shared/validators/code.validator';

/** Registers a collected specimen with its orders. Results and outcomes are recorded later. */
@Component({
  selector: 'app-specimen-form',
  imports: [PageHeaderComponent, ReactiveFormsModule, RouterLink, MatFormFieldModule, MatInputModule, MatSelectModule,
    MatAutocompleteModule, MatButtonModule, MatIconModule],
  templateUrl: './specimen-form.component.html',
  styles: `
    .order-row { display: flex; gap: 12px; align-items: center; flex-wrap: wrap; }
    .order-row .grow { flex: 1; min-width: 240px; }
    h3 { margin-top: 0; font-size: 16px; }
  `,
})
export class SpecimenFormComponent implements OnInit {
  protected readonly codeHint = CODE_HINT;
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly specimenTypes = toSignal(this.api.lookups('specimen-types'), { initialValue: [] });
  protected readonly nursingUnits = toSignal(this.api.lookups('nursing-units'), { initialValue: [] });
  protected readonly encounterTypes = toSignal(this.api.lookups('encounter-types'), { initialValue: [] });
  protected readonly medicalServices = toSignal(this.api.lookups('medical-services'), { initialValue: [] });
  protected readonly drawSites = toSignal(this.api.lookups('draw-sites'), { initialValue: [] });
  protected readonly orderables = toSignal(this.api.lookups('orderables'), { initialValue: [] });

  protected readonly patientOptions = signal<Patient[]>([]);
  protected readonly collectorOptions = signal<Collector[]>([]);
  protected readonly busy = signal(false);
  protected readonly serverErrors = signal<string | null>(null);
  protected readonly ageCategories: AgeCategory[] = ['Exact', 'Under18', 'Over89', 'Unknown'];

  protected readonly form = this.fb.group({
    specimenCode: ['', codeValidators],
    patient: this.fb.control<Patient | string | null>(null, Validators.required),
    collector: this.fb.control<Collector | string | null>(null),
    specimenTypeId: this.fb.control<number | null>(null, Validators.required),
    drawSiteId: this.fb.control<number | null>(null),
    nursingUnitId: this.fb.control<number | null>(null, Validators.required),
    encounterTypeId: this.fb.control<number | null>(null, Validators.required),
    medicalServiceId: this.fb.control<number | null>(null, Validators.required),
    patientAgeCategory: this.fb.control<AgeCategory>('Exact', Validators.required),
    patientAgeYears: this.fb.control<number | null>(null, [Validators.min(0), Validators.max(120)]),
    collectionDate: [new Date().toISOString().slice(0, 10), Validators.required],
    collectionTime: [new Date().toTimeString().slice(0, 5), Validators.required],
    orders: this.fb.array([this.orderGroup()]),
  });

  get orders(): FormArray {
    return this.form.controls.orders;
  }

  ngOnInit(): void {
    this.form.controls.patient.valueChanges.pipe(
      debounceTime(250), distinctUntilChanged(),
      switchMap((v) => (typeof v === 'string' && v.trim().length >= 2
        ? this.api.patients({ search: v.trim(), pageSize: 10 }) : of({ items: [] as Patient[] }))),
    ).subscribe((r) => this.patientOptions.set(r.items));

    this.form.controls.collector.valueChanges.pipe(
      debounceTime(250), distinctUntilChanged(),
      switchMap((v) => (typeof v === 'string' && v.trim().length >= 2
        ? this.api.collectors({ search: v.trim(), pageSize: 10 }) : of({ items: [] as Collector[] }))),
    ).subscribe((r) => this.collectorOptions.set(r.items.filter((c) => c.isActive)));

    // Exact age is required only for the "Exact" category; censored categories never carry a number.
    this.form.controls.patientAgeCategory.valueChanges.subscribe((category) => {
      const age = this.form.controls.patientAgeYears;
      if (category === 'Exact') age.addValidators(Validators.required);
      else { age.removeValidators(Validators.required); age.setValue(null); }
      age.updateValueAndValidity();
    });
    this.form.controls.patientAgeYears.addValidators(Validators.required);
  }

  protected orderGroup() {
    return this.fb.group({
      orderCode: ['', codeValidators],
      orderableId: this.fb.control<number | null>(null, Validators.required),
    });
  }

  protected addOrder(): void {
    this.orders.push(this.orderGroup());
  }

  protected removeOrder(index: number): void {
    if (this.orders.length > 1) this.orders.removeAt(index);
  }

  protected displayPatient = (p: Patient | string | null) => (typeof p === 'string' ? p : p?.patientCode ?? '');
  protected displayCollector = (c: Collector | string | null) =>
    (typeof c === 'string' ? c : c ? `${c.code}${c.displayName ? ' – ' + c.displayName : ''}` : '');

  protected submit(): void {
    const v = this.form.getRawValue();
    if (this.form.invalid || typeof v.patient !== 'object' || !v.patient) {
      this.form.markAllAsTouched();
      if (typeof v.patient === 'string') this.serverErrors.set('Select an existing patient from the list (or create the patient first).');
      return;
    }
    if (typeof v.collector === 'string' && v.collector.trim()) {
      this.serverErrors.set('Select a collector from the list, or leave the field empty.');
      return;
    }

    this.busy.set(true);
    this.serverErrors.set(null);
    this.api.createSpecimen({
      specimenCode: v.specimenCode.trim(),
      patientId: v.patient.id,
      collectorId: v.collector && typeof v.collector === 'object' ? v.collector.id : null,
      specimenTypeId: v.specimenTypeId!,
      drawSiteId: v.drawSiteId,
      nursingUnitId: v.nursingUnitId!,
      encounterTypeId: v.encounterTypeId!,
      medicalServiceId: v.medicalServiceId!,
      patientAgeCategory: v.patientAgeCategory,
      patientAgeYears: v.patientAgeCategory === 'Exact' ? v.patientAgeYears : null,
      collectionDate: v.collectionDate,
      collectionTime: v.collectionTime.length === 5 ? `${v.collectionTime}:00` : v.collectionTime,
      orders: (v.orders as { orderCode: string; orderableId: number }[]).map((o) => ({ orderCode: o.orderCode.trim(), orderableId: o.orderableId })),
    }).subscribe({
      next: (specimen) => {
        this.notifications.success(`Specimen ${specimen.specimenCode} registered.`);
        void this.router.navigate(['/specimens', specimen.id]);
      },
      error: (err) => {
        this.busy.set(false);
        this.serverErrors.set(NotificationService.describe(err, 'The specimen could not be saved.'));
      },
    });
  }
}
