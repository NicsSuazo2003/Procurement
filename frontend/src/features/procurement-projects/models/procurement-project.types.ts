export type ProcurementProjectStatus =
  | 'For Pre-Procurement'
  | 'Needs Revision'
  | 'Ready for Execution'
  | 'Bidding Failed'
  | 'Mandatory Review'
  | 'Cancelled'

export type ExecutionTrack = 'Competitive Bidding' | 'Alternative Mode'

export interface EligiblePurchaseRequest {
  purchaseRequestId: number
  prNumber: string
  planningYearId: number
  planningYear: number
  appReference: string
  departmentName: string
  sectionName: string | null
  purpose: string
  alobsNumber: string | null
  fundSource: string | null
  totalEstimatedCost: number
  itemCount: number
  primaryModeOfProcurement: string | null
  approvedAt: string | null
}

export interface ProcurementProjectListRecord {
  procurementProjectId: number
  projectCode: string
  projectTitle: string
  projectClassification: string
  planningYearId: number
  planningYear: number
  modeOfProcurement: string
  executionTrack: ExecutionTrack
  fundSource: string
  approvedBudget: number
  status: ProcurementProjectStatus
  isPreProcurementRequired: boolean
  failedBiddingCount: number
  linkedPRCount: number
  linkedPRNumbers: string[]
  createdAt: string
  updatedAt: string
}

export interface LinkedPurchaseRequestSummary {
  purchaseRequestId: number
  prNumber: string
  departmentName: string
  sectionName: string | null
  purpose: string
  alobsNumber: string | null
  fundSource: string | null
  totalEstimatedCost: number
  itemCount: number
}

export interface ProjectConsolidatedItem {
  purchaseRequestItemId: number
  prNumber: string
  stockNo: string
  unit: string
  itemDescription: string
  modeOfProcurement: string | null
  quantity: number
  estimatedUnitCost: number
  estimatedTotalCost: number
}

export interface ProcurementProjectDetail {
  procurementProjectId: number
  projectCode: string
  projectTitle: string
  projectClassification: string
  planningYearId: number
  planningYear: number
  modeOfProcurement: string
  executionTrack: ExecutionTrack
  fundSource: string
  approvedBudget: number
  status: ProcurementProjectStatus
  isPreProcurementRequired: boolean
  preProcurementThreshold: number

  preProcConferenceDate: string | null
  preProcVenue: string | null
  preProcAttendees: string | null
  preProcSpecsConfirmed: boolean
  preProcABCVerified: boolean
  preProcBiddingDocsReady: boolean
  preProcScheduleConfirmed: boolean
  preProcNotes: string | null
  preProcOutcome: string | null
  preProcCompletedByName: string | null
  preProcCompletedAt: string | null

  failedBiddingCount: number
  lastFailedBiddingDate: string | null
  lastFailedBiddingReason: string | null
  mandatoryReviewDate: string | null
  mandatoryReviewFindings: string | null
  mandatoryReviewAction: string | null
  mandatoryReviewCompletedByName: string | null
  mandatoryReviewCompletedAt: string | null

  createdByName: string
  createdAt: string
  updatedAt: string

  linkedPurchaseRequests: LinkedPurchaseRequestSummary[]
  items: ProjectConsolidatedItem[]
}

export interface CreateProcurementProjectPayload {
  projectTitle: string
  projectClassification: string
  modeOfProcurement: string
  forcePreProcurement: boolean
  purchaseRequestIds: number[]
}

export interface RecordPreProcurementPayload {
  conferenceDate: string
  venue?: string | null
  attendees: string
  specsConfirmed: boolean
  abcVerified: boolean
  biddingDocsReady: boolean
  scheduleConfirmed: boolean
  notes?: string | null
  outcome: 'Proceed' | 'NeedsRevision'
}

export interface RecordFailedBiddingPayload {
  failedDate: string
  reason: string
}

export interface CompleteMandatoryReviewPayload {
  reviewDate: string
  findings: string
  action: 'RebidSameTerms' | 'ReviseSpecsOrABC' | 'ShiftToNegotiatedTwoFailed'
}
