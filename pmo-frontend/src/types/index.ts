export enum ProjectStatus {
  Draft = 'Draft',
  Planning = 'Planning',
  Active = 'Active',
  OnHold = 'OnHold',
  Completed = 'Completed',
  Cancelled = 'Cancelled',
}

export enum DocumentStatus {
  Queued = 'Queued',
  Processing = 'Processing',
  Processed = 'Processed',
  Failed = 'Failed',
  Rejected = 'Rejected',
}

export enum DocumentType {
  Unknown = 'Unknown',
  PDF = 'PDF',
  Word = 'Word',
  Excel = 'Excel',
  PowerPoint = 'PowerPoint',
  Image = 'Image',
  Text = 'Text',
}

export enum RiskSeverity {
  Low = 'Low',
  Medium = 'Medium',
  High = 'High',
  Critical = 'Critical',
}

export enum IssuePriority {
  Low = 'Low',
  Medium = 'Medium',
  High = 'High',
  Critical = 'Critical',
}

export interface Project {
  id: string;
  name: string;
  description: string;
  code: string;
  status: ProjectStatus;
  startDate: string;
  endDate?: string;
  budget?: number;
  owner?: string;
  department?: string;
  createdAt: string;
  updatedAt?: string;
}

export interface Document {
  id: string;
  projectId: string;
  fileName: string;
  originalName: string;
  type: DocumentType;
  status: DocumentStatus;
  sizeInBytes: number;
  contentType: string;
  blobUri: string;
  processedAt?: string;
  processingError?: string;
  extractedFieldsCount: number;
  createdAt: string;
}

export interface ExtractedField {
  id: string;
  fieldName: string;
  fieldType: string;
  value?: string;
  confidence: number;
  pageNumber?: number;
  isValidated: boolean;
  isManuallyOverridden: boolean;
}

export interface RiskItem {
  id: string;
  title: string;
  description: string;
  category: string;
  severity: RiskSeverity;
  likelihood: string;
  riskScore: number;
  owner?: string;
  isActive: boolean;
}

export interface IssueItem {
  id: string;
  title: string;
  description: string;
  priority: IssuePriority;
  status: string;
  assignedTo?: string;
  daysOpen: number;
}

export interface ProjectDashboard {
  projectId: string;
  projectName: string;
  projectCode: string;
  status: string;
  metrics: ProjectMetrics;
  topRisks: RiskItem[];
  openIssues: IssueItem[];
  recentDocuments: DocumentSummary[];
  metricTrends: MetricTrend[];
}

export interface ProjectMetrics {
  totalDocuments: number;
  processedDocuments: number;
  totalRisks: number;
  highRisks: number;
  totalIssues: number;
  openIssues: number;
  budget?: number;
  budgetSpent?: number;
  daysRemaining: number;
  completionPercentage: number;
}

export interface DocumentSummary {
  id: string;
  fileName: string;
  status: string;
  uploadedAt: string;
  extractedFieldsCount: number;
}

export interface MetricTrend {
  metricName: string;
  dataPoints: DataPoint[];
}

export interface DataPoint {
  date: string;
  value: number;
}

export interface UploadDocumentRequest {
  projectId: string;
  file: File;
  description?: string;
}

export interface User {
  id: string;
  email: string;
  name: string;
  role: string;
  token: string;
}