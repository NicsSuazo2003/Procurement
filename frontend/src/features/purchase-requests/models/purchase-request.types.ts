export type PurchaseRequestStatus =
  | 'Draft'
  | 'For Unit Head Approval'
  | 'Returned by Unit Head'
  | 'For ALOBS Certification'
  | 'Returned by Budget'
  | 'ALOBS Certified'
  | 'Approved'
  | 'Cancelled'

export interface ApprovedAPPItemBalance {
  appItemId: number
  appId: number
  appReference: string
  categoryId: number
  categoryName: string
  stockNo: string
  itemDescription: string
  unit: string
  modeOfProcurement: string | null
  sourceOfFunds: string | null
  estimatedUnitCost: number
  approvedQuantity: number
  requestedQuantity: number
  remainingQuantity: number
  approvedBudget: number
  remainingBudget: number
}

export interface PurchaseRequestListRecord {
  purchaseRequestId: number
  prNumber: string
  appId: number
  appReference: string
  appType: string
  planningYearId: number
  planningYear: number
  departmentId: number
  departmentName: string
  sectionId: number | null
  sectionName: string | null
  purpose: string
  status: PurchaseRequestStatus
  alobsNumber: string | null
  alobsDate: string | null
  totalEstimatedCost: number
  itemCount: number
  requestedByName: string
  requestedAt: string
  approvedAt: string | null
}

export interface PurchaseRequestItemRecord {
  purchaseRequestItemId: number
  appItemId: number
  stockNo: string
  unit: string
  itemDescription: string
  modeOfProcurement: string | null
  quantity: number
  estimatedUnitCost: number
  estimatedTotalCost: number
}

export interface PurchaseRequestDetail {
  purchaseRequestId: number
  prNumber: string
  appId: number
  appReference: string
  appType: string
  linkedProjectId: number | null
  linkedProjectCode: string | null
  planningYearId: number
  planningYear: number
  departmentId: number
  departmentName: string
  sectionId: number | null
  sectionName: string | null
  purpose: string
  status: PurchaseRequestStatus
  returnReason: string | null
  totalEstimatedCost: number

  requestedByUserId: number
  requestedByName: string
  requestedByPosition: string | null
  requestedAt: string
  submittedAt: string | null

  unitHeadApprovedByName: string | null
  unitHeadApprovedByPosition: string | null
  unitHeadApprovedAt: string | null

  alobsNumber: string | null
  alobsDate: string | null
  fundSource: string | null
  alobsRemarks: string | null
  alobsCertifiedByName: string | null
  alobsCertifiedByPosition: string | null
  alobsCertifiedAt: string | null

  approvedByName: string | null
  approvedByPosition: string | null
  approvedAt: string | null

  items: PurchaseRequestItemRecord[]
}

export interface CreatePurchaseRequestPayload {
  appId: number
  departmentId?: number | null
  sectionId?: number | null
  purpose: string
  submitImmediately: boolean
  items: { appItemId: number; quantity: number }[]
}

export interface UpdatePurchaseRequestPayload {
  purpose: string
  items: { appItemId: number; quantity: number }[]
}

export interface CertifyALOBSPayload {
  alobsNumber: string
  alobsDate: string
  fundSource: string
  remarks: string | null
}
