import {
  ActualSampleStatus,
  AgeCategory,
  HemolysisBasedStatus,
  ImportStatus,
  ResultSource,
  Sex,
} from './common.model';

export interface Patient {
  id: number;
  patientCode: string;
  sex: Sex;
  specimenCount: number;
  createdAt: string;
}

export interface Collector {
  id: number;
  code: string;
  displayName: string | null;
  isActive: boolean;
  specimenCount: number;
}

export interface SpecimenSummary {
  id: number;
  specimenCode: string;
  patientCode: string;
  encounterType: string;
  nursingUnit: string;
  collectorCode: string | null;
  collectionDate: string | null;
  collectionDayOfMonth: number;
  collectionTime: string;
  orderCount: number;
  hemolysisBasedStatus: HemolysisBasedStatus;
  actualSampleStatus: ActualSampleStatus | null;
  hasSourceDataConflict: boolean;
  isImported: boolean;
}

export interface HemolysisResult {
  id: number;
  hemolysisIndex: number | null;
  appliedThresholdValue: number | null;
  hemolysisBasedStatus: HemolysisBasedStatus;
  statusRule: string;
  statusBasis: string;
  resultSource: ResultSource;
  createdAt: string;
}

export interface SpecimenOrder {
  id: number;
  orderCode: string;
  orderableId: number;
  orderable: string;
  hasSourceDataConflict: boolean;
  result: HemolysisResult | null;
}

export interface ActualOutcome {
  status: ActualSampleStatus | null;
  reason: string | null;
  verifiedByUserId: string | null;
  verifiedByName: string | null;
  verifiedAt: string | null;
}

export interface SpecimenDetail {
  id: number;
  specimenCode: string;
  patientId: number;
  patientCode: string;
  patientSex: Sex;
  patientAgeYears: number | null;
  patientAgeCategory: AgeCategory;
  specimenType: string;
  drawSite: string | null;
  nursingUnit: string;
  encounterType: string;
  medicalService: string;
  collectorId: number | null;
  collectorCode: string | null;
  collectionDate: string | null;
  collectionDayOfMonth: number;
  collectionTime: string;
  hemolysisBasedStatus: HemolysisBasedStatus;
  hemolysisStatusBasis: string;
  actualOutcome: ActualOutcome;
  hasSourceDataConflict: boolean;
  datasetImportId: number | null;
  orders: SpecimenOrder[];
  createdAt: string;
}

export interface CreateSpecimenRequest {
  specimenCode: string;
  patientId: number;
  collectorId: number | null;
  specimenTypeId: number;
  drawSiteId: number | null;
  nursingUnitId: number;
  encounterTypeId: number;
  medicalServiceId: number;
  patientAgeYears: number | null;
  patientAgeCategory: AgeCategory;
  collectionDate: string;
  collectionTime: string;
  orders: { orderCode: string; orderableId: number }[];
}

export interface SpecimenQuery {
  page?: number;
  pageSize?: number;
  search?: string;
  encounterTypeId?: number;
  nursingUnitId?: number;
  collectorId?: number;
  patientId?: number;
  hemolysisStatus?: HemolysisBasedStatus;
  actualStatus?: ActualSampleStatus;
  awaitingOutcome?: boolean;
  hasSourceDataConflict?: boolean;
}

export interface HemolysisResultRow {
  resultId: number;
  specimenOrderId: number;
  orderCode: string;
  specimenId: number;
  specimenCode: string;
  orderable: string;
  encounterType: string;
  hemolysisIndex: number | null;
  appliedThresholdValue: number | null;
  hemolysisBasedStatus: HemolysisBasedStatus;
  resultSource: ResultSource;
  createdAt: string;
}

export interface Threshold {
  id: number;
  orderableId: number;
  orderableName: string;
  thresholdValue: number;
  effectiveFrom: string | null;
  effectiveTo: string | null;
  isBaseline: boolean;
  notes: string | null;
}

export interface RedrawCost {
  id: number;
  encounterTypeId: number;
  encounterTypeName: string;
  cost: number;
  effectiveFrom: string | null;
  effectiveTo: string | null;
  isBaseline: boolean;
}

export interface DatasetImport {
  id: number;
  sourceName: string;
  fileName: string;
  fileSha256: string;
  rowsRead: number;
  rowsImported: number;
  exactDuplicatesRemoved: number;
  orderDuplicatesResolved: number;
  conflictsFlagged: number;
  status: ImportStatus;
  importedByUserId: string | null;
  startedAt: string;
  completedAt: string | null;
  notes: string | null;
}
