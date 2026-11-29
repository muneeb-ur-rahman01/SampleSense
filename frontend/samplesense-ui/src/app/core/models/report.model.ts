import { PagedResult } from './common.model';

/** Counts of the RULE-DERIVED status. */
export interface StatusCounts {
  total: number;
  thresholdExceeded: number;
  belowThreshold: number;
  unknown: number;
  exceededRate: number | null;
}

export interface OutcomeCounts {
  accepted: number;
  rejected: number;
  pending: number;
  notApplicable: number;
  notRecorded: number;
}

export interface NamedCount {
  name: string;
  count: number;
}

export interface GroupStatus {
  group: string;
  counts: StatusCounts;
}

export interface DashboardSummary {
  patients: number;
  specimens: number;
  orders: number;
  specimensWithSourceConflict: number;
  specimenHemolysisStatus: StatusCounts;
  orderHemolysisStatus: StatusCounts;
  actualOutcomes: OutcomeCounts;
  predictionsByStatus: NamedCount[];
  completedPredictionsByRiskLevel: NamedCount[];
  activeModelVersion: string | null;
  lastImportCompletedAt: string | null;
  byEncounterType: GroupStatus[];
  topOrderablesByExceeded: GroupStatus[];
  byDayOfMonth: { dayOfMonth: number; specimens: number; thresholdExceeded: number }[];
}

export type HemolysisReportGrouping =
  | 'EncounterType'
  | 'NursingUnit'
  | 'MedicalService'
  | 'SpecimenType'
  | 'Orderable';

export interface HemolysisReport {
  groupBy: HemolysisReportGrouping;
  level: 'Specimen' | 'Order';
  basis: string;
  rows: GroupStatus[];
}

export interface RedrawCostRow {
  encounterType: string;
  specimens: number;
  ruleDerivedExceeded: number;
  verifiedRejected: number;
  currentRedrawCost: number | null;
  estimatedRuleDerivedCost: number | null;
  verifiedRejectedCost: number | null;
}

export interface RedrawCostReport {
  rows: RedrawCostRow[];
  note: string;
}

export interface CollectorStats {
  collectorId: number;
  code: string;
  displayName: string | null;
  specimens: number;
  thresholdExceeded: number;
  belowThreshold: number;
  exceededRate: number | null;
  rateLower95: number | null;
  rateUpper95: number | null;
}

export interface CollectorAnalytics {
  collectors: PagedResult<CollectorStats>;
  overallExceededRate: number | null;
  minSpecimens: number;
  note: string;
}

export interface CollectorDetail {
  stats: CollectorStats;
  byEncounterType: GroupStatus[];
  byOrderable: GroupStatus[];
  overallExceededRate: number | null;
}
