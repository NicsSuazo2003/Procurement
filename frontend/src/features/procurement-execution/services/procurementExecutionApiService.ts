import { apiRequest } from '@/services/api'
import type {
  AddSupplierBidPayload,
  ApproveBACResolutionPayload,
  DeclareFailedPayload,
  IssueNOAPayload,
  ProcurementExecutionDetail,
  ProcurementExecutionListRecord,
  ReadyProjectForExecution,
  RecordPostQualPayload,
  StartExecutionPayload,
} from '../models/procurement-execution.types'

export const procurementExecutionApiService = {
  getReadyProjects(): Promise<ReadyProjectForExecution[]> {
    return apiRequest<ReadyProjectForExecution[]>('/ProcurementExecutions/ready-projects')
  },

  getAll(params?: {
    status?: string
    executionTrack?: string
  }): Promise<ProcurementExecutionListRecord[]> {
    const qs = new URLSearchParams()
    if (params?.status) qs.set('status', params.status)
    if (params?.executionTrack) qs.set('executionTrack', params.executionTrack)
    const suffix = qs.toString() ? `?${qs.toString()}` : ''
    return apiRequest<ProcurementExecutionListRecord[]>(`/ProcurementExecutions${suffix}`)
  },

  getById(id: number): Promise<ProcurementExecutionDetail> {
    return apiRequest<ProcurementExecutionDetail>(`/ProcurementExecutions/${id}`)
  },

  startExecution(payload: StartExecutionPayload): Promise<ProcurementExecutionDetail> {
    return apiRequest<ProcurementExecutionDetail>('/ProcurementExecutions', {
      method: 'POST',
      body: JSON.stringify(payload),
    })
  },

  addSupplierBid(id: number, payload: AddSupplierBidPayload): Promise<ProcurementExecutionDetail> {
    return apiRequest<ProcurementExecutionDetail>(`/ProcurementExecutions/${id}/bids`, {
      method: 'POST',
      body: JSON.stringify(payload),
    })
  },

  deleteSupplierBid(id: number, bidId: number): Promise<ProcurementExecutionDetail> {
    return apiRequest<ProcurementExecutionDetail>(`/ProcurementExecutions/${id}/bids/${bidId}`, {
      method: 'DELETE',
    })
  },

  openEvaluation(id: number): Promise<ProcurementExecutionDetail> {
    return apiRequest<ProcurementExecutionDetail>(`/ProcurementExecutions/${id}/open-evaluation`, {
      method: 'PATCH',
    })
  },

  recordPostQualification(
    id: number,
    payload: RecordPostQualPayload,
  ): Promise<ProcurementExecutionDetail> {
    return apiRequest<ProcurementExecutionDetail>(`/ProcurementExecutions/${id}/post-qualify`, {
      method: 'PATCH',
      body: JSON.stringify(payload),
    })
  },

  approveBACResolution(
    id: number,
    payload: ApproveBACResolutionPayload,
  ): Promise<ProcurementExecutionDetail> {
    return apiRequest<ProcurementExecutionDetail>(`/ProcurementExecutions/${id}/bac-resolution`, {
      method: 'PATCH',
      body: JSON.stringify(payload),
    })
  },

  issueNOA(id: number, payload: IssueNOAPayload): Promise<ProcurementExecutionDetail> {
    return apiRequest<ProcurementExecutionDetail>(`/ProcurementExecutions/${id}/issue-noa`, {
      method: 'PATCH',
      body: JSON.stringify(payload),
    })
  },

  declareFailed(id: number, payload: DeclareFailedPayload): Promise<ProcurementExecutionDetail> {
    return apiRequest<ProcurementExecutionDetail>(`/ProcurementExecutions/${id}/declare-failed`, {
      method: 'PATCH',
      body: JSON.stringify(payload),
    })
  },
}
