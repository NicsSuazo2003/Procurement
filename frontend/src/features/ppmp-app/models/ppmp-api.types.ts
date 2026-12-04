
export type PPMPSubmissionType = 'Initial' | 'Supplemental'

export interface CreatePPMPRequest {
  departmentId: number
  planningYearId: number
  ppmpType: PPMPSubmissionType
  planType?: 'Indicative' | 'Final'
  isAddendum?: boolean
  items: CreatePPMPItemRequest[]
}

export interface CreatePPMPItemRequest {
  itemId: number | null
  categoryId: number
  teamId: number | null
  teamAllocations: PPMPItemTeamAllocationRequest[]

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
  isAddendum: boolean
  planType: 'Indicative' | 'Final'
  ppmpType: PPMPSubmissionType
  departmentId: number
  departmentName: string
  endUserUnitName?: string | null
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

export interface PPMPItemTeamAllocationRequest {
  teamId: number
  quantity: number
}

export interface PPMPItemTeamAllocationApi extends PPMPItemTeamAllocationRequest {
  teamCode: string
  teamName: string
}

export interface PPMPItemApi {
  ppmpItemId: number
  itemId: number | null
  categoryId: number
  teamId: number | null
  teamAllocations: PPMPItemTeamAllocationApi[]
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

export interface LinkedPPMPAppApi {
  appId: number
  appReference: string
  appType: string
  status: string
}

export type MarketScopingResultStatus = 'Yes' | 'No' | 'Not Applicable'

export interface PPMPMarketScopingApi {
  ppmpMarketScopingId: number
  ppmpId: number
  projectName: string
  estimatedBudget: number
  periodFrom: string
  periodTo: string
  expectedDeliveryDate: string
  representativeName: string
  representativeDesignation: string
  activityConsultations: boolean
  activitySummitsFora: boolean
  activityTechnicalReports: boolean
  activityBrochuresPublications: boolean
  activityPriceSourcing: boolean
  activityPhilGepsWebsite: boolean
  activityOther: boolean
  activityOtherText: string | null
  costEstimateStatus: MarketScopingResultStatus
  costEstimateRecommendation: string | null
  designSpecStatus: MarketScopingResultStatus
  designSpecRecommendation: string | null
  technicalCriteriaStatus: MarketScopingResultStatus
  technicalCriteriaRecommendation: string | null
  deliveryLeadTimeStatus: MarketScopingResultStatus
  deliveryLeadTimeRecommendation: string | null
  storageWarehousingStatus: MarketScopingResultStatus
  storageWarehousingRecommendation: string | null
  identifiedRisksStatus: MarketScopingResultStatus
  identifiedRisksRecommendation: string | null
  preparedByName: string | null
  preparedByPosition: string | null
  preparedAt: string | null
  approvedByName: string | null
  approvedByPosition: string | null
  approvedAt: string | null
  updatedAt: string
}

export interface UpsertPPMPMarketScopingRequest {
  projectName: string
  estimatedBudget: number
  periodFrom: string
  periodTo: string
  expectedDeliveryDate: string
  representativeName: string
  representativeDesignation: string
  activityConsultations: boolean
  activitySummitsFora: boolean
  activityTechnicalReports: boolean
  activityBrochuresPublications: boolean
  activityPriceSourcing: boolean
  activityPhilGepsWebsite: boolean
  activityOther: boolean
  activityOtherText: string | null
  costEstimateStatus: MarketScopingResultStatus
  costEstimateRecommendation: string | null
  designSpecStatus: MarketScopingResultStatus
  designSpecRecommendation: string | null
  technicalCriteriaStatus: MarketScopingResultStatus
  technicalCriteriaRecommendation: string | null
  deliveryLeadTimeStatus: MarketScopingResultStatus
  deliveryLeadTimeRecommendation: string | null
  storageWarehousingStatus: MarketScopingResultStatus
  storageWarehousingRecommendation: string | null
  identifiedRisksStatus: MarketScopingResultStatus
  identifiedRisksRecommendation: string | null
}

export interface PPMPDocumentApi {
  ppmpDocumentId: number
  ppmpId: number
  ppmpItemId: number | null
  documentType: string
  fileName: string
  contentType: string
  fileSizeBytes: number
  remarks: string | null
  uploadedBy: number
  uploadedByName: string
  uploadedAt: string
}

export interface PPMPDetailApi extends PPMPListApi {
  createdByPosition: string | null
  pbdcReviewedAt: string | null
  pbdcApprovedAt: string | null
  pbdcRemarks: string | null
  unitHeadReturnReason: string | null
  linkedAPPs?: LinkedPPMPAppApi[]
  marketScoping?: PPMPMarketScopingApi | null
  documents?: PPMPDocumentApi[]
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
  teamId: number | null
  teamAllocations: PPMPItemTeamAllocationRequest[]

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
