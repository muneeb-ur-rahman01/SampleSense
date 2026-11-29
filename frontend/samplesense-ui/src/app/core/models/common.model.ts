/** Mirrors PagedResult<T> from the API. */
export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

/** RFC 7807 problem details returned by the API for errors. */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}

export type Sex = 'Male' | 'Female' | 'Unknown';
export type AgeCategory = 'Exact' | 'Under18' | 'Over89' | 'Unknown';

/** RULE-DERIVED status (HI >= threshold). Never a laboratory rejection. */
export type HemolysisBasedStatus = 'BelowThreshold' | 'ThresholdExceeded' | 'Unknown';

/** VERIFIED laboratory outcome. Null = not verified yet. */
export type ActualSampleStatus = 'Accepted' | 'Rejected' | 'Pending' | 'NotApplicable';

export type ResultSource = 'Imported' | 'Manual' | 'Instrument';
export type PredictionStatus = 'Completed' | 'Pending' | 'Failed' | 'ServiceUnavailable';
export type RiskLevel = 'Low' | 'Medium' | 'High';
export type PredictedRedrawRisk = 'True' | 'False' | 'Unknown';
export type ImportStatus = 'Running' | 'Completed' | 'Failed';

export const ROLES = {
  admin: 'Admin',
  labManager: 'LabManager',
  labTechnician: 'LabTechnician',
  viewer: 'Viewer',
} as const;

/** Role groups matching the API authorization policies. */
export const ROLE_GROUPS = {
  adminOnly: [ROLES.admin],
  labStaff: [ROLES.admin, ROLES.labManager, ROLES.labTechnician],
  managers: [ROLES.admin, ROLES.labManager],
} as const;

export interface LookupItem {
  id: number;
  name: string;
  isActive: boolean;
}

export interface LookupType {
  key: string;
  displayName: string;
  maxLength: number;
}
