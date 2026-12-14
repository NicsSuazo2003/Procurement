import { apiDownload, apiRequest } from '@/services/api'

import type {
  APPDetail,
  APPListRecord,
  GenerateAPPResult,
  RecordAPPPostingRequest,
  UpdateAPPItemRequest,
} from '../models/app.types'

export const appApiService = {
  getAll(): Promise<APPListRecord[]> {
    return apiRequest<APPListRecord[]>('/APPs')
  },

  getById(id: number): Promise<APPDetail> {
    return apiRequest<APPDetail>(`/APPs/${id}`)
  },

  generate(
    planningYearId: number,
    appType: 'Indicative' | 'Final' = 'Indicative',
  ): Promise<GenerateAPPResult> {
    return apiRequest<GenerateAPPResult>(
      `/APPs/generate/${planningYearId}?appType=${appType}`,
      {
      method: 'POST',
      },
    )
  },

  addReviewedPPMPs(id: number): Promise<GenerateAPPResult> {
    return apiRequest<GenerateAPPResult>(`/APPs/${id}/add-reviewed-ppmp`, {
      method: 'POST',
    })
  },

  markPrepared(id: number): Promise<APPDetail> {
    return apiRequest<APPDetail>(`/APPs/${id}/prepare`, {
      method: 'POST',
    })
  },

  markCAORecommended(id: number): Promise<APPDetail> {
    return apiRequest<APPDetail>(`/APPs/${id}/cao-recommend`, {
      method: 'POST',
    })
  },

  markRecommended(id: number): Promise<APPDetail> {
    return apiRequest<APPDetail>(`/APPs/${id}/recommend`, {
      method: 'POST',
    })
  },

  markApproved(id: number): Promise<APPDetail> {
    return apiRequest<APPDetail>(`/APPs/${id}/approve`, {
      method: 'POST',
    })
  },

  updateItem(
    appId: number,
    appItemId: number,
    request: UpdateAPPItemRequest,
  ): Promise<APPDetail> {
    return apiRequest<APPDetail>(`/APPs/${appId}/items/${appItemId}`, {
      method: 'PUT',
      body: JSON.stringify(request),
    })
  },

  revise(id: number, reason: string): Promise<APPDetail> {
    return apiRequest<APPDetail>(`/APPs/${id}/revise`, {
      method: 'PATCH',
      body: JSON.stringify({ reason }),
    })
  },

  distribute(
    id: number,
    recipientUnit: string,
    remarks: string | null = null,
  ): Promise<APPDetail> {
    return apiRequest<APPDetail>(`/APPs/${id}/distribute`, {
      method: 'POST',
      body: JSON.stringify({ recipientUnit, remarks }),
    })
  },

  acknowledgeDistribution(distributionId: number): Promise<APPDetail> {
    return apiRequest<APPDetail>(
      `/APPs/distributions/${distributionId}/acknowledge`,
      { method: 'PATCH' },
    )
  },

  recordPosting(id: number, request: RecordAPPPostingRequest): Promise<APPDetail> {
    return apiRequest<APPDetail>(`/APPs/${id}/posting`, {
      method: 'PATCH',
      body: JSON.stringify(request),
    })
  },

  exportExcel(
    id: number,
    format: 'drmc' | 'ngpa',
    fallbackFileName: string,
  ): Promise<void> {
    return apiDownload(`/APPs/${id}/export?format=${format}`, fallbackFileName)
  },
}
