export type ProcurementExecutionStatus =
  | 'Posting & Solicitation'
  | 'Opening & Evaluation'
  | 'Post-Qualification'
  | 'For BAC Resolution'
  | 'For HoPE NOA'
  | 'Awarded'
  | 'Failed'

export interface ReadyProjectForExecution {
  procurementProjectId: number
  projectCode: string
  projectTitle: string
  planningYear: number
  modeOfProcurement: string
  executionTrack: 'Competitive Bidding' | 'Alternative Mode'
  fundSource: string
  approvedBudget: number
  failedBiddingCount: number
  linkedPRNumbers: string[]
}

export interface ProcurementExecutionListRecord {
  procurementExecutionId: number
  procurementProjectId: number
  projectCode: string
  projectTitle: string
  planningYear: number
  referenceNumber: string
  modeOfProcurement: string
  executionTrack: 'Competitive Bidding' | 'Alternative Mode'
  roundNo: number
  status: ProcurementExecutionStatus
  approvedBudget: number
  awardedAmount: number | null
  bidCount: number
  winningSupplierName: string | null
  philGEPSReferenceNo: string | null
  noaNumber: string | null
  createdAt: string
}

export interface SupplierBidRecord {
  supplierBidId: number
  supplierName: string
  supplierAddress: string | null
  supplierContact: string | null
  philGEPSRegistrationNo: string | null
  quotedAmount: number
  deliveryDays: number | null
  exceedsABC: boolean
  isEligibleAndCompliant: boolean
  disqualificationReason: string | null
  isLowestCalculatedResponsive: boolean
  submittedAt: string
  remarks: string | null
}

export interface ExecutionItemRecord {
  prNumber: string
  stockNo: string
  unit: string
  itemDescription: string
  quantity: number
  estimatedUnitCost: number
  estimatedTotalCost: number
}

export interface ProcurementExecutionDetail {
  procurementExecutionId: number
  procurementProjectId: number
  projectCode: string
  projectTitle: string
  projectClassification: string
  planningYear: number
  modeOfProcurement: string
  executionTrack: 'Competitive Bidding' | 'Alternative Mode'
  fundSource: string
  approvedBudget: number
  hasIndicativeAPP: boolean

  referenceNumber: string
  roundNo: number
  status: ProcurementExecutionStatus

  philGEPSReferenceNo: string | null
  postingDate: string | null
  preBidConferenceDate: string | null
  submissionDeadline: string | null
  openingDate: string | null
  solicitationNotes: string | null

  selectedSupplierBidId: number | null
  postQualDate: string | null
  postQualPassed: boolean | null
  postQualRemarks: string | null
  postQualByName: string | null

  bacResolutionNumber: string | null
  bacResolutionDate: string | null
  bacResolutionRemarks: string | null
  bacRecommendedByName: string | null
  bacRecommendedAt: string | null

  noaNumber: string | null
  noaDate: string | null
  awardedAmount: number | null
  noaRemarks: string | null
  awardedByName: string | null
  awardedAt: string | null

  createdByName: string
  createdAt: string
  updatedAt: string

  linkedPRNumbers: string[]
  items: ExecutionItemRecord[]
  supplierBids: SupplierBidRecord[]
}

export interface StartExecutionPayload {
  procurementProjectId: number
  philGEPSReferenceNo?: string | null
  postingDate?: string | null
  preBidConferenceDate?: string | null
  submissionDeadline?: string | null
  openingDate?: string | null
  solicitationNotes?: string | null
}

export interface AddSupplierBidPayload {
  supplierName: string
  supplierAddress?: string | null
  supplierContact?: string | null
  philGEPSRegistrationNo?: string | null
  quotedAmount: number
  deliveryDays?: number | null
  isEligibleAndCompliant: boolean
  disqualificationReason?: string | null
  remarks?: string | null
}

export interface RecordPostQualPayload {
  supplierBidId: number
  postQualDate: string
  passed: boolean
  remarks?: string | null
}

export interface ApproveBACResolutionPayload {
  bacResolutionNumber?: string | null
  resolutionDate: string
  remarks?: string | null
}

export interface IssueNOAPayload {
  noaNumber?: string | null
  noaDate: string
  remarks?: string | null
}

export interface DeclareFailedPayload {
  failedDate: string
  reason: string
}
