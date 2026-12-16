import { apiRequest } from '@/services/api'
import type {
  ApprovedAPPItemBalance,
  CertifyALOBSPayload,
  CreatePurchaseRequestPayload,
  PurchaseRequestDetail,
  PurchaseRequestListRecord,
  UpdatePurchaseRequestPayload,
} from '../models/purchase-request.types'

export const purchaseRequestApiService = {
  getApprovedAPPItems(appId: number): Promise<ApprovedAPPItemBalance[]> {
    return apiRequest<ApprovedAPPItemBalance[]>(
      `/PurchaseRequests/approved-app/${appId}/items`,
    )
  },

  getAll(params?: {
    status?: string
    planningYearId?: number
  }): Promise<PurchaseRequestListRecord[]> {
    const query = new URLSearchParams()
    if (params?.status) query.set('status', params.status)
    if (params?.planningYearId) query.set('planningYearId', String(params.planningYearId))
    const qs = query.toString()
    return apiRequest<PurchaseRequestListRecord[]>(`/PurchaseRequests${qs ? `?${qs}` : ''}`)
  },

  getById(id: number): Promise<PurchaseRequestDetail> {
    return apiRequest<PurchaseRequestDetail>(`/PurchaseRequests/${id}`)
  },

  create(payload: CreatePurchaseRequestPayload): Promise<PurchaseRequestDetail> {
    return apiRequest<PurchaseRequestDetail>('/PurchaseRequests', {
      method: 'POST',
      body: JSON.stringify(payload),
    })
  },

  update(id: number, payload: UpdatePurchaseRequestPayload): Promise<PurchaseRequestDetail> {
    return apiRequest<PurchaseRequestDetail>(`/PurchaseRequests/${id}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    })
  },

  submit(id: number): Promise<PurchaseRequestDetail> {
    return apiRequest<PurchaseRequestDetail>(`/PurchaseRequests/${id}/submit`, {
      method: 'PATCH',
    })
  },

  approveByUnitHead(id: number): Promise<PurchaseRequestDetail> {
    return apiRequest<PurchaseRequestDetail>(`/PurchaseRequests/${id}/unit-head-approve`, {
      method: 'PATCH',
    })
  },

  returnByUnitHead(id: number, reason: string): Promise<PurchaseRequestDetail> {
    return apiRequest<PurchaseRequestDetail>(`/PurchaseRequests/${id}/unit-head-return`, {
      method: 'PATCH',
      body: JSON.stringify({ reason }),
    })
  },

  async getNextALOBSNumber(planningYearId: number): Promise<string> {
    const res = await apiRequest<{ alobsNumber: string }>(
      `/PurchaseRequests/next-alobs-number?planningYearId=${planningYearId}`,
    )
    return res.alobsNumber
  },

  certifyALOBS(id: number, payload: CertifyALOBSPayload): Promise<PurchaseRequestDetail> {
    return apiRequest<PurchaseRequestDetail>(`/PurchaseRequests/${id}/certify-alobs`, {
      method: 'PATCH',
      body: JSON.stringify(payload),
    })
  },

  returnByBudget(id: number, reason: string): Promise<PurchaseRequestDetail> {
    return apiRequest<PurchaseRequestDetail>(`/PurchaseRequests/${id}/budget-return`, {
      method: 'PATCH',
      body: JSON.stringify({ reason }),
    })
  },

  approveByHope(id: number): Promise<PurchaseRequestDetail> {
    return apiRequest<PurchaseRequestDetail>(`/PurchaseRequests/${id}/hope-approve`, {
      method: 'PATCH',
    })
  },

  cancel(id: number, reason?: string | null): Promise<PurchaseRequestDetail> {
    return apiRequest<PurchaseRequestDetail>(`/PurchaseRequests/${id}/cancel`, {
      method: 'PATCH',
      body: JSON.stringify({ reason: reason ?? '' }),
    })
  },
}
