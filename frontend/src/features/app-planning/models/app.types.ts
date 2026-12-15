export interface APPListRecord {
  appId: number
  planningYearId: number
  appReference: string
  status: string
  appType: 'Indicative' | 'Final' | 'Revised' | 'Updated'
  revisionNo: number
  totalEstimatedBudget: number
  totalEPABudget?: number
  totalPSDBMCSEBudget?: number
  totalMOOE?: number
  totalCapitalOutlay?: number
  createdAt: string
  categoryCount: number
  itemCount: number
}

export interface APPItemSource {
  appItemSourceId: number
  ppmpItemId: number
  ppmpId: number
  ppmpReference: string
  contributedQuantity: number
  contributedBudget: number
}

export interface APPItem {
  appItemId: number
  itemId: number | null
  itemCode: string
  itemDescription: string
  itemType: string | null
  unit: string
  specifications: string | null
  papCode: string | null
  objectCode: string | null
  procurementProjectName: string | null
  generalDescription: string | null
  endUser: string | null
  classification: string | null
  modeOfProcurement: string | null
  bidEvaluationCriteria: string | null
  isEarlyProcurementActivity: boolean
  isPSDBMCSE: boolean
  isUpdatedInRevision: boolean
  marginalizedSectorConsideration: boolean | null
  greenTechnicalSpecifications: boolean | null
  targetPRSubmissionDate: string | null
  startOfProcurementActivity: string | null
  endOfProcurementActivity: string | null
  sourceOfFunds: string | null
  mooe: number | null
  capitalOutlay: number | null
  multiYearContractCost: number | null
  lifeCycleCost: number | null
  procurementStrategyTools: string | null
  prospectiveBidders: string | null
  potentialObservers: string | null
  procurementAgent: string | null
  collaboratingEntities: string | null
  remarks: string | null
  totalQuantity: number
  estimatedUnitPrice: number
  estimatedBudget: number
  sources: APPItemSource[]
}

export interface APPCategory {
  appCategoryId: number
  categoryId: number
  totalEstimatedBudget: number
  items: APPItem[]
}

export interface APPDetail {
  appId: number
  planningYearId: number
  createdBy: number
  appReference: string
  status: string
  appType: 'Indicative' | 'Final' | 'Revised' | 'Updated'
  revisedReason: string | null
  revisionNo: number
  totalEstimatedBudget: number
  totalEPABudget?: number
  totalPSDBMCSEBudget?: number
  totalCompetitiveBiddingBudget?: number
  totalAlternativeModesBudget?: number
  totalMOOE?: number
  totalCapitalOutlay?: number
  createdAt: string
  approvedAt: string | null
  gppbSubmittedAt: string | null
  transparencyPostedAt: string | null
  postingReference: string | null
  preparedByUserId: number | null
  preparedByName: string | null
  preparedByPosition: string | null
  preparedAt: string | null
  caoRecommendedByUserId: number | null
  caoRecommendedByName: string | null
  caoRecommendedByPosition: string | null
  caoRecommendedAt: string | null
  recommendedByUserId: number | null
  recommendedByName: string | null
  recommendedByPosition: string | null
  recommendedAt: string | null
  approvedByUserId: number | null
  approvedByName: string | null
  approvedByPosition: string | null
  distributions?: APPDistribution[]
  categories: APPCategory[]
}

export interface APPDistribution {
  appDistributionId: number
  recipientUnit: string
  distributedAt: string
  distributedBy: number
  acknowledgedAt: string | null
  acknowledgedBy: number | null
  remarks: string | null
}

export interface GenerateAPPResult {
  appId: number
  appReference: string
  status: string
  appType: 'Indicative' | 'Final'
  includedPPMPCount: number
  categoryCount: number
  itemCount: number
  totalEstimatedBudget: number
}

export interface RecordAPPPostingRequest {
  gppbSubmittedAt: string | null
  transparencyPostedAt: string | null
  postingReference: string | null
}

export interface UpdateAPPItemRequest {
  papCode: string | null
  objectCode: string | null
  procurementProjectName: string | null
  generalDescription: string | null
  classification: string | null
  modeOfProcurement: string | null
  bidEvaluationCriteria: string | null
  isEarlyProcurementActivity: boolean
  isPSDBMCSE: boolean
  marginalizedSectorConsideration: boolean | null
  greenTechnicalSpecifications: boolean | null
  targetPRSubmissionDate: string | null
  startOfProcurementActivity: string | null
  endOfProcurementActivity: string | null
  sourceOfFunds: string | null
  mooe: number | null
  capitalOutlay: number | null
  multiYearContractCost: number | null
  lifeCycleCost: number | null
  procurementStrategyTools: string | null
  prospectiveBidders: string | null
  potentialObservers: string | null
  procurementAgent: string | null
  collaboratingEntities: string | null
  remarks: string | null
}
