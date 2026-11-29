import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { LookupItem, LookupType, PagedResult } from '../models/common.model';
import { MLModelVersion, Prediction, PredictionDetail, PredictionFeedback } from '../models/prediction.model';
import {
  CollectorAnalytics,
  CollectorDetail,
  DashboardSummary,
  HemolysisReport,
  HemolysisReportGrouping,
  RedrawCostReport,
} from '../models/report.model';
import {
  Collector,
  CreateSpecimenRequest,
  DatasetImport,
  HemolysisResult,
  HemolysisResultRow,
  Patient,
  RedrawCost,
  SpecimenDetail,
  SpecimenQuery,
  SpecimenSummary,
  Threshold,
} from '../models/specimen.model';
import { AuditLog, CreateUserRequest, UserAccount } from '../models/user.model';

type QueryValue = string | number | boolean | null | undefined;

/** Typed client for the SampleSense ASP.NET Core API. The browser never talks to SQL Server or the ML service. */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiUrl;

  // ---------------------------------------------------------------- helpers
  private params(query?: object): HttpParams {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(query ?? {}) as [string, QueryValue][]) {
      if (value !== null && value !== undefined && value !== '') params = params.set(key, String(value));
    }
    return params;
  }

  private get<T>(path: string, query?: object): Observable<T> {
    return this.http.get<T>(`${this.base}${path}`, { params: this.params(query) });
  }

  private post<T>(path: string, body: unknown = null): Observable<T> {
    return this.http.post<T>(`${this.base}${path}`, body);
  }

  private put<T>(path: string, body: unknown = null): Observable<T> {
    return this.http.put<T>(`${this.base}${path}`, body);
  }

  // ---------------------------------------------------------------- dashboard & reports
  dashboard = () => this.get<DashboardSummary>('/dashboard');
  hemolysisReport = (groupBy: HemolysisReportGrouping, encounterTypeId?: number, nursingUnitId?: number) =>
    this.get<HemolysisReport>('/reports/hemolysis', { groupBy, encounterTypeId, nursingUnitId });
  redrawCostReport = () => this.get<RedrawCostReport>('/reports/redraw-costs');

  // ---------------------------------------------------------------- patients & collectors
  patients = (query: { page?: number; pageSize?: number; search?: string }) => this.get<PagedResult<Patient>>('/patients', query);
  patient = (id: number) => this.get<Patient>(`/patients/${id}`);
  createPatient = (body: { patientCode: string; sex: string }) => this.post<Patient>('/patients', body);

  collectors = (query: { page?: number; pageSize?: number; search?: string }) =>
    this.get<PagedResult<Collector>>('/collectors', query);
  updateCollector = (id: number, displayName: string | null) => this.put<Collector>(`/collectors/${id}`, { displayName });
  setCollectorActive = (id: number, isActive: boolean) => this.put<Collector>(`/collectors/${id}/status`, { isActive });
  collectorAnalytics = (query: { page?: number; pageSize?: number; minSpecimens?: number; search?: string; sortBy?: string }) =>
    this.get<CollectorAnalytics>('/collectors/analytics', query);
  collectorDetail = (id: number) => this.get<CollectorDetail>(`/collectors/${id}/analytics`);

  // ---------------------------------------------------------------- specimens & results
  specimens = (query: SpecimenQuery) => this.get<PagedResult<SpecimenSummary>>('/specimens', query);
  specimen = (id: number) => this.get<SpecimenDetail>(`/specimens/${id}`);
  createSpecimen = (body: CreateSpecimenRequest) => this.post<SpecimenDetail>('/specimens', body);
  setActualOutcome = (id: number, status: string, reason: string | null) =>
    this.put<SpecimenDetail>(`/specimens/${id}/actual-outcome`, { status, reason });
  recordHemolysisResult = (orderId: number, hemolysisIndex: number) =>
    this.post<HemolysisResult>(`/specimen-orders/${orderId}/hemolysis-result`, { hemolysisIndex });
  hemolysisResults = (query: object) => this.get<PagedResult<HemolysisResultRow>>('/hemolysis-results', query);

  // ---------------------------------------------------------------- predictions & models
  requestPrediction = (specimenId: number) => this.post<Prediction>(`/specimens/${specimenId}/predictions`);
  predictions = (query: object) => this.get<PagedResult<Prediction>>('/predictions', query);
  prediction = (id: number) => this.get<PredictionDetail>(`/predictions/${id}`);
  addPredictionFeedback = (id: number, wasUseful: boolean | null, comment: string | null) =>
    this.post<PredictionFeedback>(`/predictions/${id}/feedback`, { wasUseful, comment });
  models = () => this.get<MLModelVersion[]>('/ml-models');
  syncModel = () => this.post<MLModelVersion>('/ml-models/sync');
  activateModel = (id: number) => this.put<MLModelVersion>(`/ml-models/${id}/activate`);
  deactivateModel = (id: number) => this.put<MLModelVersion>(`/ml-models/${id}/deactivate`);

  // ---------------------------------------------------------------- master data, thresholds, costs
  lookupTypes = () => this.get<LookupType[]>('/master-data');
  lookups = (type: string, includeInactive = false) => this.get<LookupItem[]>(`/master-data/${type}`, { includeInactive });
  createLookup = (type: string, name: string) => this.post<LookupItem>(`/master-data/${type}`, { name });
  renameLookup = (type: string, id: number, name: string) => this.put<LookupItem>(`/master-data/${type}/${id}`, { name });
  setLookupActive = (type: string, id: number, isActive: boolean) =>
    this.put<LookupItem>(`/master-data/${type}/${id}/status`, { isActive });

  thresholds = (orderableId?: number) => this.get<Threshold[]>('/thresholds', { orderableId });
  createThreshold = (body: { orderableId: number; thresholdValue: number; effectiveFrom: string; notes: string | null }) =>
    this.post<Threshold>('/thresholds', body);
  redrawCosts = () => this.get<RedrawCost[]>('/redraw-costs');
  createRedrawCost = (body: { encounterTypeId: number; cost: number; effectiveFrom: string }) =>
    this.post<RedrawCost>('/redraw-costs', body);

  // ---------------------------------------------------------------- administration
  users = () => this.get<UserAccount[]>('/users');
  roles = () => this.get<string[]>('/roles');
  createUser = (body: CreateUserRequest) => this.post<UserAccount>('/users', body);
  setUserRoles = (id: string, roles: string[]) => this.put<UserAccount>(`/users/${id}/roles`, { roles });
  setUserActive = (id: string, isActive: boolean) => this.put<UserAccount>(`/users/${id}/status`, { isActive });
  approveUser = (id: string, role: string) => this.put<UserAccount>(`/users/${id}/approve`, { role });
  rejectUser = (id: string) => this.put<UserAccount>(`/users/${id}/reject`);
  resetPassword = (id: string, newPassword: string) => this.put<void>(`/users/${id}/password`, { newPassword });

  datasetImports = () => this.get<DatasetImport[]>('/dataset-imports');
  runKaggleImport = () => this.post<DatasetImport>('/dataset-imports/kaggle');
  auditLogs = (query: object) => this.get<PagedResult<AuditLog>>('/audit-logs', query);
}
