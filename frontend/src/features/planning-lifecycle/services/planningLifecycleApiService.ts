import { apiRequest } from '@/services/api'

export interface APPListApi {
  appId: number
  planningYearId: number
  appReference: string
  status: string
  appType: 'Indicative' | 'Final' | 'Revised'
  revisionNo: number
  totalEstimatedBudget: number
  createdAt: string
  categoryCount: number
  itemCount: number
}

export interface APPDetailApi extends APPListApi {
  approvedAt: string | null
  revisedReason: string | null
  approvals: Array<{
    appApprovalId: number
    approvalStage: string
    action: string
    remarks: string | null
    approvedBy: number
    actedAt: string
  }>
  distributions: Array<{
    appDistributionId: number
    recipientUnit: string
    distributedAt: string
    distributedBy: number
    acknowledgedAt: string | null
    acknowledgedBy: number | null
    remarks: string | null
  }>
  categories: Array<unknown>
}

export const planningLifecycleApiService = {
  getApps(): Promise<APPListApi[]> {
    return apiRequest<APPListApi[]>('/APPs')
  },
  getApp(id: number): Promise<APPDetailApi> {
    return apiRequest<APPDetailApi>(`/APPs/${id}`)
  },
  generateAPP(planningYearId: number, appType: 'Indicative' | 'Final' = 'Indicative'): Promise<unknown> {
    return apiRequest(`/APPs/generate/${planningYearId}?appType=${appType}`, {
      method: 'POST',
      body: JSON.stringify({}),
    })
  },
  prepareAPP(id: number): Promise<APPDetailApi> {
    return apiRequest<APPDetailApi>(`/APPs/${id}/prepare`, {
      method: 'POST',
      body: JSON.stringify({}),
    })
  },
  recommendAPPByCAO(id: number): Promise<APPDetailApi> {
    return apiRequest<APPDetailApi>(`/APPs/${id}/cao-recommend`, {
      method: 'POST',
      body: JSON.stringify({}),
    })
  },
  recommendAPP(id: number): Promise<APPDetailApi> {
    return apiRequest<APPDetailApi>(`/APPs/${id}/recommend`, {
      method: 'POST',
      body: JSON.stringify({}),
    })
  },
  approveAPP(id: number): Promise<APPDetailApi> {
    return apiRequest<APPDetailApi>(`/APPs/${id}/approve`, {
      method: 'POST',
      body: JSON.stringify({}),
    })
  },
  reviseAPP(id: number, remarks: string): Promise<APPDetailApi> {
    return apiRequest<APPDetailApi>(`/APPs/${id}/revise`, {
      method: 'PATCH',
      body: JSON.stringify({ reason: remarks }),
    })
  },
  distributeAPP(id: number, recipientUnit: string, remarks: string): Promise<APPDetailApi> {
    return apiRequest<APPDetailApi>(`/APPs/${id}/distribute`, {
      method: 'POST',
      body: JSON.stringify({ recipientUnit, remarks }),
    })
  },
  acknowledgeDistribution(id: number): Promise<APPDetailApi> {
    return apiRequest<APPDetailApi>(`/APPs/distributions/${id}/acknowledge`, {
      method: 'PATCH',
      body: JSON.stringify({}),
    })
  },
}
