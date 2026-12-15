import type { PPMPDocumentApi } from './ppmp-api.types'

export type PPMPStatus =
  | 'Draft'
  | 'For Unit Head Approval'
  | 'Returned by Unit Head'
  | 'Approved by Unit Head'
  | 'Under Review'
  | 'Updated'
  | 'Reviewed'
  | 'Approved by PBDC'
  | 'Returned by PBDC'
  | 'Included in APP'

export interface PPMPSectionAllocation {
  sectionId: string
  sectionName: string
  quantity: number
}

export interface PPMPItemTeamAllocation {
  teamId: number
  teamCode?: string
  teamName?: string
  quantity: number
}

export interface PendingSupportingAttachment {
  localId: string
  documentType: string
  file: File
}

export interface PPMPPlanningFields {
  recommendedModeOfProcurement: string
  startOfProcurementActivity: string
  endOfProcurementActivity: string
  expectedDeliveryImplementationPeriod: string
  sourceOfFunds: string
  attachedSupportingDocuments: string
}

export interface PPMPItem {
  lineId: number

  // Null for manually encoded items.
  catalogItemId: number | null

  // Actual procurement category ID from the planning year.
  categoryId: number
  teamId: number | null
  teamAllocations?: PPMPItemTeamAllocation[]

  // Legacy/display properties retained for compatibility.
  code: string
  name: string
  category: string
  itemType: string | null
  unit: string
  specifications: string

  // Official PPMP fields.
  generalDescriptionAndObjective?: string
  projectType?: string
  preProcurementConference?: boolean

  recommendedModeOfProcurement: string
  startOfProcurementActivity: string
  endOfProcurementActivity: string
  expectedDeliveryImplementationPeriod: string
  sourceOfFunds: string
  attachedSupportingDocuments: string

  quantity: number
  unitPrice: number

  sectionAllocations?: PPMPSectionAllocation[]
  pendingAttachments?: PendingSupportingAttachment[]
  uploadedDocuments?: PPMPDocumentApi[]
}