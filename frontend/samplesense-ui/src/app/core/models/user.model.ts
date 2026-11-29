export interface CurrentUser {
  id: string;
  email: string;
  fullName: string;
  roles: string[];
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: CurrentUser;
}

/** Self-service account request. No role can be requested: an administrator assigns it on approval. */
export interface RegisterRequest {
  email: string;
  fullName: string;
  password: string;
}

export interface RegisterResponse {
  message: string;
}

export type AccountStatus = 'Approved' | 'PendingApproval' | 'Rejected';

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export interface UserAccount {
  id: string;
  email: string;
  fullName: string;
  isActive: boolean;
  accountStatus: AccountStatus;
  roles: string[];
  createdAt: string;
}

export interface CreateUserRequest {
  email: string;
  fullName: string;
  password: string;
  role: string;
}

export interface AuditLog {
  id: number;
  userId: string | null;
  userName: string | null;
  action: string;
  entityName: string;
  entityId: string | null;
  oldValuesJson: string | null;
  newValuesJson: string | null;
  correlationId: string | null;
  occurredAt: string;
}
