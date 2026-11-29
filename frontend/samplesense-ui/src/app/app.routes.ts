import { Routes } from '@angular/router';
import { ROLE_GROUPS } from './core/models/common.model';
import { authGuard } from './core/guards/auth.guard';
import { roleGuard } from './core/guards/role.guard';
import { MainLayoutComponent } from './layout/main-layout/main-layout.component';

/**
 * Route guards only control navigation; the API enforces the same role rules on every request.
 * Feature screens are lazy-loaded.
 */
export const routes: Routes = [
  // Public pages (no sign-in). Matched first; any other path falls through to the signed-in app below.
  {
    path: '',
    loadComponent: () => import('./features/public/public-layout.component').then((m) => m.PublicLayoutComponent),
    children: [
      { path: '', pathMatch: 'full', title: 'SampleSense · Hemolysis risk analysis', loadComponent: () => import('./features/public/home.component').then((m) => m.HomeComponent) },
      { path: 'features', title: 'Features · SampleSense', loadComponent: () => import('./features/public/features.component').then((m) => m.FeaturesComponent) },
      { path: 'how-it-works', title: 'How it works · SampleSense', loadComponent: () => import('./features/public/how-it-works.component').then((m) => m.HowItWorksComponent) },
      { path: 'about', title: 'About · SampleSense', loadComponent: () => import('./features/public/about.component').then((m) => m.AboutComponent) },
    ],
  },
  { path: 'login', title: 'Sign in · SampleSense', loadComponent: () => import('./features/auth/login/login.component').then((m) => m.LoginComponent) },
  { path: 'register', title: 'Request an account · SampleSense', loadComponent: () => import('./features/auth/register/register.component').then((m) => m.RegisterComponent) },
  { path: 'forgot-password', title: 'Forgot password · SampleSense', loadComponent: () => import('./features/auth/forgot-password/forgot-password.component').then((m) => m.ForgotPasswordComponent) },
  {
    path: '',
    component: MainLayoutComponent,
    canActivate: [authGuard],
    canActivateChild: [roleGuard],
    children: [
      { path: 'dashboard', title: 'Dashboard · SampleSense', loadComponent: () => import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent) },

      // Laboratory
      { path: 'specimens', title: 'Specimens · SampleSense', loadComponent: () => import('./features/specimens/specimen-list/specimen-list.component').then((m) => m.SpecimenListComponent) },
      { path: 'specimens/new', title: 'New specimen · SampleSense', data: { roles: ROLE_GROUPS.labStaff }, loadComponent: () => import('./features/specimens/specimen-form/specimen-form.component').then((m) => m.SpecimenFormComponent) },
      { path: 'specimens/:id', title: 'Specimen · SampleSense', loadComponent: () => import('./features/specimens/specimen-details/specimen-details.component').then((m) => m.SpecimenDetailsComponent) },
      { path: 'patients', title: 'Patients · SampleSense', loadComponent: () => import('./features/patients/patient-list/patient-list.component').then((m) => m.PatientListComponent) },
      { path: 'patients/new', title: 'New patient · SampleSense', data: { roles: ROLE_GROUPS.labStaff }, loadComponent: () => import('./features/patients/patient-form/patient-form.component').then((m) => m.PatientFormComponent) },
      { path: 'patients/:id', title: 'Patient · SampleSense', loadComponent: () => import('./features/patients/patient-details/patient-details.component').then((m) => m.PatientDetailsComponent) },
      { path: 'hemolysis-results', title: 'Hemolysis results · SampleSense', loadComponent: () => import('./features/hemolysis-results/result-list/result-list.component').then((m) => m.ResultListComponent) },
      { path: 'hemolysis-results/entry', title: 'Result entry · SampleSense', data: { roles: ROLE_GROUPS.labStaff }, loadComponent: () => import('./features/hemolysis-results/result-entry/result-entry.component').then((m) => m.ResultEntryComponent) },

      // Predictions
      { path: 'predictions', title: 'Prediction history · SampleSense', loadComponent: () => import('./features/predictions/prediction-history/prediction-history.component').then((m) => m.PredictionHistoryComponent) },
      { path: 'predictions/new', title: 'Request prediction · SampleSense', data: { roles: ROLE_GROUPS.labStaff }, loadComponent: () => import('./features/predictions/prediction-form/prediction-form.component').then((m) => m.PredictionFormComponent) },
      { path: 'predictions/:id', title: 'Prediction · SampleSense', loadComponent: () => import('./features/predictions/prediction-result/prediction-result.component').then((m) => m.PredictionResultComponent) },

      // Collectors
      { path: 'collectors', title: 'Collectors · SampleSense', loadComponent: () => import('./features/collectors/collector-list/collector-list.component').then((m) => m.CollectorListComponent) },
      { path: 'collectors/analytics', title: 'Collector analytics · SampleSense', data: { roles: ROLE_GROUPS.managers }, loadComponent: () => import('./features/collectors/collector-analytics/collector-analytics.component').then((m) => m.CollectorAnalyticsComponent) },

      // Reports
      { path: 'reports/hemolysis', title: 'Hemolysis report · SampleSense', loadComponent: () => import('./features/reports/hemolysis-report/hemolysis-report.component').then((m) => m.HemolysisReportComponent) },
      { path: 'reports/redraw', title: 'Redraw report · SampleSense', loadComponent: () => import('./features/reports/redraw-report/redraw-report.component').then((m) => m.RedrawReportComponent) },
      { path: 'reports/cost', title: 'Cost report · SampleSense', loadComponent: () => import('./features/reports/cost-report/cost-report.component').then((m) => m.CostReportComponent) },

      // Administration
      { path: 'admin/users', title: 'Users · SampleSense', data: { roles: ROLE_GROUPS.adminOnly }, loadComponent: () => import('./features/administration/users/users.component').then((m) => m.UsersComponent) },
      { path: 'admin/master-data', title: 'Master data · SampleSense', data: { roles: ROLE_GROUPS.adminOnly }, loadComponent: () => import('./features/administration/master-data/master-data.component').then((m) => m.MasterDataComponent) },
      { path: 'admin/thresholds', title: 'Thresholds & costs · SampleSense', data: { roles: ROLE_GROUPS.adminOnly }, loadComponent: () => import('./features/administration/thresholds/thresholds.component').then((m) => m.ThresholdsComponent) },
      { path: 'admin/ml-models', title: 'ML models · SampleSense', data: { roles: ROLE_GROUPS.adminOnly }, loadComponent: () => import('./features/administration/ml-models/ml-models.component').then((m) => m.MlModelsComponent) },
      { path: 'admin/imports', title: 'Dataset imports · SampleSense', data: { roles: ROLE_GROUPS.adminOnly }, loadComponent: () => import('./features/administration/imports/imports.component').then((m) => m.ImportsComponent) },
      { path: 'admin/audit-log', title: 'Audit log · SampleSense', data: { roles: ROLE_GROUPS.adminOnly }, loadComponent: () => import('./features/administration/audit-log/audit-log.component').then((m) => m.AuditLogComponent) },

      { path: 'forbidden', title: 'Access denied · SampleSense', loadComponent: () => import('./features/auth/status-pages.component').then((m) => m.ForbiddenComponent) },
      { path: '**', title: 'Not found · SampleSense', loadComponent: () => import('./features/auth/status-pages.component').then((m) => m.NotFoundComponent) },
    ],
  },
];
