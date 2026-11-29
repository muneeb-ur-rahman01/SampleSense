import {
  ActualSampleStatus,
  HemolysisBasedStatus,
  PredictedRedrawRisk,
  PredictionStatus,
  RiskLevel,
} from './common.model';

/** A stored ML prediction. It is never a laboratory result. */
export interface Prediction {
  id: number;
  specimenId: number;
  specimenCode: string;
  predictionStatus: PredictionStatus;
  predictedRiskLevel: RiskLevel | null;
  /** Only present when the model version is calibrated. */
  riskProbability: number | null;
  predictedRedrawRisk: PredictedRedrawRisk;
  mlModelVersionId: number | null;
  modelVersion: string | null;
  errorMessage: string | null;
  requestedByUserId: string;
  requestedByName: string | null;
  requestedAt: string;
  completedAt: string | null;
  specimenHemolysisBasedStatus: HemolysisBasedStatus;
  specimenActualSampleStatus: ActualSampleStatus | null;
  feedbackCount: number;
}

export interface PredictionFeedback {
  id: number;
  submittedByUserId: string;
  submittedByName: string | null;
  wasUseful: boolean | null;
  comment: string | null;
  createdAt: string;
}

export interface PredictionDetail {
  prediction: Prediction;
  inputFeaturesJson: string;
  feedback: PredictionFeedback[];
}

export interface MLModelVersion {
  id: number;
  versionLabel: string;
  algorithm: string;
  targetDefinition: string;
  featureSetVersion: string;
  isCalibrated: boolean;
  metricsJson: string;
  artifactSha256: string;
  trainedAt: string;
  isActive: boolean;
  notes: string | null;
  predictionCount: number;
  createdAt: string;
}
