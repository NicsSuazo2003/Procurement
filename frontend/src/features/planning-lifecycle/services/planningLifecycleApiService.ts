import { apiRequest } from '@/services/api'

export interface APPListApi {
  appId: number
  planningYearId: number
  appReference: string
  status: string
  appType: 'Indicative' | 'Final' | 'Revised'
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
  generateAPP(planningYearId: number): Promise<unknown> {
    return apiRequest(`/APPs/generate/${planningYearId}`, {
      method: 'POST',
      body: JSON.stringify({}),
    })
  },
  recommendAPP(id: number, appType: 'Indicative' | 'Final' | 'Revised', remarks: string): Promise<APPDetailApi> {
    return apiRequest<APPDetailApi>(`/APPs/${id}/bac-recommend`, {
      method: 'PATCH',
      body: JSON.stringify({ appType, action: 'Recommended', remarks }),
    })
  },
  approveAPP(id: number, appType: 'Indicative' | 'Final' | 'Revised', remarks: string): Promise<APPDetailApi> {
    return apiRequest<APPDetailApi>(`/APPs/${id}/mcc-approve`, {
      method: 'PATCH',
      body: JSON.stringify({ appType, action: 'Approved', remarks }),
    })
  },
  reviseAPP(id: number, remarks: string): Promise<APPDetailApi> {
    return apiRequest<APPDetailApi>(`/APPs/${id}/revise`, {
      method: 'PATCH',
      body: JSON.stringify({ appType: 'Revised', action: 'Revised', remarks }),
    })
  },
  distributeAPP(id: number, recipientUnit: string, remarks: string): Promise<APPDetailApi> {
    return apiRequest<APPDetailApi>(`/APPs/${id}/distribute`, {
      method: 'POST',
      body: JSON.stringify({ recipientUnit, remarks }),
    })
  },
}
