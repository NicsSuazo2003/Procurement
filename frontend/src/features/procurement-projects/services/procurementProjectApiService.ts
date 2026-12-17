import { apiRequest } from '@/services/api'
import type {
  CompleteMandatoryReviewPayload,
  CreateProcurementProjectPayload,
  EligiblePurchaseRequest,
  ProcurementProjectDetail,
  ProcurementProjectListRecord,
  RecordFailedBiddingPayload,
  RecordPreProcurementPayload,
} from '../models/procurement-project.types'

export const procurementProjectApiService = {
  getEligiblePRs(planningYearId?: number): Promise<EligiblePurchaseRequest[]> {
    const query = planningYearId ? `?planningYearId=${planningYearId}` : ''
    return apiRequest<EligiblePurchaseRequest[]>(`/ProcurementProjects/eligible-prs${query}`)
  },

  getAll(params?: {
    status?: string
    planningYearId?: number
    executionTrack?: string
  }): Promise<ProcurementProjectListRecord[]> {
    const qs = new URLSearchParams()
    if (params?.status) qs.set('status', params.status)
    if (params?.planningYearId) qs.set('planningYearId', String(params.planningYearId))
    if (params?.executionTrack) qs.set('executionTrack', params.executionTrack)
    const suffix = qs.toString() ? `?${qs.toString()}` : ''
    return apiRequest<ProcurementProjectListRecord[]>(`/ProcurementProjects${suffix}`)
  },

  getById(id: number): Promise<ProcurementProjectDetail> {
    return apiRequest<ProcurementProjectDetail>(`/ProcurementProjects/${id}`)
  },

  create(payload: CreateProcurementProjectPayload): Promise<ProcurementProjectDetail> {
    return apiRequest<ProcurementProjectDetail>('/ProcurementProjects', {
      method: 'POST',
      body: JSON.stringify(payload),
    })
  },

  recordPreProcurement(
    id: number,
    payload: RecordPreProcurementPayload,
  ): Promise<ProcurementProjectDetail> {
    return apiRequest<ProcurementProjectDetail>(`/ProcurementProjects/${id}/pre-procurement`, {
      method: 'PATCH',
      body: JSON.stringify(payload),
    })
  },

  waivePreProcurement(id: number): Promise<ProcurementProjectDetail> {
    return apiRequest<ProcurementProjectDetail>(
      `/ProcurementProjects/${id}/waive-pre-procurement`,
      { method: 'PATCH' },
    )
  },

  resubmitForPreProcurement(id: number): Promise<ProcurementProjectDetail> {
    return apiRequest<ProcurementProjectDetail>(
      `/ProcurementProjects/${id}/resubmit-pre-procurement`,
      { method: 'PATCH' },
    )
  },

  recordFailedBidding(
    id: number,
    payload: RecordFailedBiddingPayload,
  ): Promise<ProcurementProjectDetail> {
    return apiRequest<ProcurementProjectDetail>(
      `/ProcurementProjects/${id}/record-failed-bidding`,
      {
        method: 'PATCH',
        body: JSON.stringify(payload),
      },
    )
  },

  startRebidding(id: number): Promise<ProcurementProjectDetail> {
    return apiRequest<ProcurementProjectDetail>(`/ProcurementProjects/${id}/rebid`, {
      method: 'PATCH',
    })
  },

  completeMandatoryReview(
    id: number,
    payload: CompleteMandatoryReviewPayload,
  ): Promise<ProcurementProjectDetail> {
    return apiRequest<ProcurementProjectDetail>(
      `/ProcurementProjects/${id}/complete-mandatory-review`,
      {
        method: 'PATCH',
        body: JSON.stringify(payload),
      },
    )
  },

  cancel(id: number, reason?: string | null): Promise<ProcurementProjectDetail> {
    return apiRequest<ProcurementProjectDetail>(`/ProcurementProjects/${id}/cancel`, {
      method: 'PATCH',
      body: JSON.stringify({ reason: reason ?? '' }),
    })
  },
}
