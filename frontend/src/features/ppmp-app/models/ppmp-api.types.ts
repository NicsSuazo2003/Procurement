
export type PPMPSubmissionType = 'Initial' | 'Supplemental'

export interface CreatePPMPRequest {
  departmentId: number
  planningYearId: number
  ppmpType: PPMPSubmissionType
  items: CreatePPMPItemRequest[]
}

export interface CreatePPMPItemRequest {
  itemId: number | null
  categoryId: number
  teamId: number | null

  // Legacy backend compatibility fields.
  itemCode: string
  itemDescription: string
  itemType: string | null
  unit: string
  specifications: string | null

  // Official PPMP fields.
  generalDescriptionAndObjective: string
  projectType: string
  preProcurementConference: boolean

  recommendedModeOfProcurement: string
  startOfProcurementActivity: string
  endOfProcurementActivity: string
  expectedDeliveryImplementationPeriod: string
  sourceOfFunds: string
  attachedSupportingDocuments: string

  quantity: number
  unitPrice: number

  sectionAllocations: CreatePPMPSectionAllocationRequest[]
}

export interface CreatePPMPSectionAllocationRequest {
  sectionId: number
  quantity: number
}

export interface PPMPListApi {
  ppmpId: number
  ppmpReference: string
  ppmpNumber: string | null
  planType: 'Indicative' | 'Final'
  ppmpType: PPMPSubmissionType
  departmentId: number
  departmentName: string
  planningYearId: number
  planningYear: number
  createdBy: number
  createdByName: string
  status: string
  estimatedBudget: number
  approvedWFPBudget: number | null
  pbdcStatus: string
  pbdcRecordNumber: string | null
  createdAt: string
  submittedAt: string | null
  updatedAt: string | null
  itemCount: number
}

export interface PPMPSectionAllocationApi {
  allocationId: number
  sectionId: number
  sectionCode: string
  sectionName: string
  quantity: number
}

export interface PPMPItemApi {
  ppmpItemId: number
  itemId: number | null
  categoryId: number
  teamId: number | null
  categoryName: string

  // Legacy fields returned by the current backend.
  itemCode: string
  itemDescription: string
  itemType: string | null
  unit: string
  specifications: string | null

  // Official PPMP fields.
  generalDescriptionAndObjective: string
  projectType: string
  preProcurementConference: boolean

  recommendedModeOfProcurement: string
  startOfProcurementActivity: string
  endOfProcurementActivity: string
  expectedDeliveryImplementationPeriod: string
  sourceOfFunds: string
  attachedSupportingDocuments: string

  quantity: number
  unitPrice: number
  estimatedBudget: number
  sectionAllocations: PPMPSectionAllocationApi[]
}

export interface PPMPDetailApi extends PPMPListApi {
  createdByPosition: string | null
  pbdcReviewedAt: string | null
  pbdcApprovedAt: string | null
  pbdcRemarks: string | null
  items: PPMPItemApi[]
}

export interface UpdatePPMPRequest {
  reason: string
  items: UpdatePPMPItemRequest[]
}

export interface UpdatePPMPItemRequest {
  ppmpItemId: number | null
  itemId: number | null
  categoryId: number

  // Legacy backend compatibility fields.
  itemCode: string
  itemDescription: string
  itemType: string | null
  unit: string
  specifications: string | null

  // Official PPMP fields.
  generalDescriptionAndObjective: string
  projectType: string
  preProcurementConference: boolean

  recommendedModeOfProcurement: string
  startOfProcurementActivity: string
  endOfProcurementActivity: string
  expectedDeliveryImplementationPeriod: string
  sourceOfFunds: string
  attachedSupportingDocuments: string

  quantity: number
  unitPrice: number

  sectionAllocations: {
    sectionId: number
    quantity: number
  }[]
}
