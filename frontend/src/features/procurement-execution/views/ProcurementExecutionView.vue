<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import {
  AlertTriangle,
  ArrowLeft,
  Award,
  CheckCircle2,
  ClipboardCheck,
  FileText,
  Gavel,
  Plus,
  Printer,
  RefreshCw,
  Search,
  ShieldAlert,
  Trash2,
  X,
} from '@lucide/vue'

import { useAuthStore } from '@/stores/auth'
import { useProcurementExecutionApprovalsStore } from '@/stores/procurement-execution-approvals'
import PPMPConfirmModal from '@/features/ppmp-app/components/PPMPConfirmModal.vue'
import WorkflowProgressStepper, {
  type WorkflowTrackerStep,
} from '@/shared/components/WorkflowProgressStepper.vue'
import { procurementExecutionApiService } from '../services/procurementExecutionApiService'
import type {
  ProcurementExecutionDetail,
  ProcurementExecutionListRecord,
  ProcurementExecutionStatus,
  ReadyProjectForExecution,
  SupplierBidRecord,
} from '../models/procurement-execution.types'
import { formatDatePH, formatPHP } from '@/shared/utilities/ppmpUiHelpers'

const route = useRoute()
const router = useRouter()
const authStore = useAuthStore()
const executionApprovals = useProcurementExecutionApprovalsStore()

const isLoading = ref(false)
const isActing = ref(false)
const errorMessage = ref('')
const successMessage = ref('')

const records = ref<ProcurementExecutionListRecord[]>([])
const detail = ref<ProcurementExecutionDetail | null>(null)
const statusFilter = ref('ALL')
const trackFilter = ref('ALL')
const searchQuery = ref('')

// Start Execution modal
const showStartModal = ref(false)
const readyProjects = ref<ReadyProjectForExecution[]>([])
const isLoadingReady = ref(false)
const startProjectId = ref<number | null>(null)
const startPhilgepsRef = ref('')
const startPostingDate = ref('')
const startPreBidDate = ref('')
const startDeadline = ref('')
const startOpeningDate = ref('')
const startNotes = ref('')

// Add Supplier Bid / Quotation modal
const showBidModal = ref(false)
const bidSupplierName = ref('')
const bidSupplierAddress = ref('')
const bidSupplierContact = ref('')
const bidPhilgepsNo = ref('')
const bidAmount = ref<number>(0)
const bidDeliveryDays = ref<number | null>(30)
const bidEligible = ref(true)
const bidDisqReason = ref('')
const bidRemarks = ref('')

// Post-Qualification modal
const showPostQualModal = ref(false)
const postQualBid = ref<SupplierBidRecord | null>(null)
const postQualDate = ref('')
const postQualPassed = ref(true)
const postQualRemarks = ref('')

// BAC Resolution modal
const showBacResModal = ref(false)
const bacResNumber = ref('')
const bacResDate = ref('')
const bacResRemarks = ref('')

// HoPE NOA modal
const showNoaModal = ref(false)
const noaNumber = ref('')
const noaDate = ref('')
const noaRemarks = ref('')

// Declare Failed modal
const showFailedModal = ref(false)
const failedDate = ref('')
const failedReason = ref('')

// Confirmation modal
const pendingConfirm = ref<{
  title: string
  description: string
  confirmLabel: string
  tone?: 'brand' | 'danger'
  run: () => Promise<void>
} | null>(null)

const detailId = computed(() => {
  const raw = route.params.id
  return raw ? Number(raw) : null
})
const isDetailView = computed(() => detailId.value !== null && !Number.isNaN(detailId.value))

const canStaffOrBacAct = computed(() =>
  authStore.hasAnyRole([
    'Procurement Staff',
    'Bids and Awards Committee Secretariat',
    'Bids and Awards Committee Chairperson',
    'BAC',
    'System Administrator',
  ]),
)
const canBacChairAct = computed(() =>
  authStore.hasAnyRole(['Bids and Awards Committee Chairperson', 'BAC', 'System Administrator']),
)
const canHopeAct = computed(() =>
  authStore.hasAnyRole([
    'Head of the Procuring Entity',
    'Medical Center Chief',
    'System Administrator',
  ]),
)

const filteredRecords = computed(() => {
  const q = searchQuery.value.trim().toLowerCase()
  return records.value.filter(r => {
    const matchesStatus = statusFilter.value === 'ALL' || r.status === statusFilter.value
    const matchesTrack = trackFilter.value === 'ALL' || r.executionTrack === trackFilter.value
    const matchesQuery =
      !q ||
      r.referenceNumber.toLowerCase().includes(q) ||
      r.projectCode.toLowerCase().includes(q) ||
      r.projectTitle.toLowerCase().includes(q) ||
      (r.winningSupplierName?.toLowerCase().includes(q) ?? false)
    return matchesStatus && matchesTrack && matchesQuery
  })
})

const summaryCounts = computed(() => ({
  total: records.value.length,
  solicitation: records.value.filter(
    r => r.status === 'Posting & Solicitation' || r.status === 'Opening & Evaluation',
  ).length,
  forBacRes: records.value.filter(r => r.status === 'For BAC Resolution').length,
  forHopeNoa: records.value.filter(r => r.status === 'For HoPE NOA').length,
  awarded: records.value.filter(r => r.status === 'Awarded').length,
}))

const winningBid = computed(() => {
  if (!detail.value) return null
  if (detail.value.selectedSupplierBidId) {
    return (
      detail.value.supplierBids.find(b => b.supplierBidId === detail.value!.selectedSupplierBidId) ??
      null
    )
  }
  return detail.value.supplierBids.find(b => b.isLowestCalculatedResponsive) ?? null
})

function computeDRMC2026Guidance(
  approvedBudget: number,
  executionTrack: string,
  modeOfProcurement: string,
) {
  const isBidding = executionTrack === 'Competitive Bidding'
  const preBidMandatory = isBidding && approvedBudget >= 3_000_000
  let postingRule = 'Posting exempt / optional (ABC ≤ ₱200,000)'
  if (isBidding) {
    postingRule =
      approvedBudget > 3_000_000
        ? '21 calendar days mandatory posting (ABC > ₱3M — PhilGEPS, website, social media & premises)'
        : 'At least 7 calendar days mandatory posting (ABC ≤ ₱3M — PhilGEPS, website, social media & premises)'
  } else if (approvedBudget > 200_000) {
    postingRule =
      'At least 3 calendar days mandatory posting (RFQ/RFP > ₱200,000 — PhilGEPS, website, social media & premises)'
  }

  const lowerMode = modeOfProcurement.toLowerCase()
  const milestoneDays = isBidding
    ? 136
    : lowerMode.includes('direct contracting') || lowerMode.includes('repeat order')
      ? 30
      : 50

  return {
    preBidMandatory,
    postingRule,
    milestoneDays,
  }
}

const detailGuidance = computed(() => {
  if (!detail.value) return null
  return computeDRMC2026Guidance(
    detail.value.approvedBudget,
    detail.value.executionTrack,
    detail.value.modeOfProcurement,
  )
})

const startSelectedProject = computed(() =>
  readyProjects.value.find(p => p.procurementProjectId === startProjectId.value) ?? null,
)

const startGuidance = computed(() => {
  if (!startSelectedProject.value) return null
  return computeDRMC2026Guidance(
    startSelectedProject.value.approvedBudget,
    startSelectedProject.value.executionTrack,
    startSelectedProject.value.modeOfProcurement,
  )
})

function getStatusBadge(status: ProcurementExecutionStatus): string {
  switch (status) {
    case 'Awarded':
      return 'bg-emerald-50 text-emerald-800 ring-1 ring-inset ring-emerald-600/20'
    case 'For HoPE NOA':
      return 'bg-indigo-50 text-indigo-800 ring-1 ring-inset ring-indigo-600/20'
    case 'For BAC Resolution':
      return 'bg-sky-50 text-sky-800 ring-1 ring-inset ring-sky-600/20'
    case 'Posting & Solicitation':
    case 'Opening & Evaluation':
    case 'Post-Qualification':
      return 'bg-amber-50 text-amber-800 ring-1 ring-inset ring-amber-600/20'
    default:
      return 'bg-rose-50 text-rose-800 ring-1 ring-inset ring-rose-600/20'
  }
}

function getStageIndex(status: ProcurementExecutionStatus): number {
  switch (status) {
    case 'Posting & Solicitation':
      return 1
    case 'Opening & Evaluation':
      return 2
    case 'Post-Qualification':
      return 3
    case 'For BAC Resolution':
      return 4
    case 'For HoPE NOA':
      return 5
    case 'Awarded':
      return 6
    default:
      return 0
  }
}

async function loadData(): Promise<void> {
  isLoading.value = true
  errorMessage.value = ''
  try {
    if (isDetailView.value && detailId.value) {
      detail.value = await procurementExecutionApiService.getById(detailId.value)
    } else {
      detail.value = null
      records.value = await procurementExecutionApiService.getAll()
    }
  } catch (err) {
    errorMessage.value =
      err instanceof Error ? err.message : 'Unable to load Bidding & Canvassing records.'
  } finally {
    isLoading.value = false
  }
}

function openDetail(id: number): void {
  void router.push({ name: 'procurement-execution-detail', params: { id } })
}

function backToList(): void {
  void router.push({ name: 'procurement-execution' })
}

const executionTracker = computed<{
  steps: WorkflowTrackerStep[]
  title: string
  hint: string
  tone: 'amber' | 'emerald' | 'rose' | 'blue'
}>(() => {
  const d = detail.value
  if (!d) {
    return { steps: [], title: '', hint: '', tone: 'blue' }
  }
  const s = d.status
  const idx = getStageIndex(s)
  const isFailed = s === 'Failed'

  const stateFor = (stepNum: number): WorkflowTrackerStep['state'] => {
    if (isFailed) return stepNum === Math.max(1, idx) ? 'failed' : stepNum < idx ? 'done' : 'upcoming'
    if (s === 'Awarded') return 'done'
    if (idx > stepNum) return 'done'
    if (idx === stepNum) return 'current'
    return 'upcoming'
  }

  const steps: WorkflowTrackerStep[] = [
    {
      key: 'posting',
      label: '1. Posting / RFQ',
      owner: 'Procurement / BAC Sec',
      state: stateFor(1),
      timestamp: d.postingDate ? formatDatePH(d.postingDate) : null,
    },
    {
      key: 'opening',
      label: '2. Bids & Abstract',
      owner: `${d.supplierBids.length} quote(s) recorded`,
      state: stateFor(2),
      timestamp: d.openingDate ? formatDatePH(d.openingDate) : null,
    },
    {
      key: 'postqual',
      label: '3. Post-Qualification',
      owner: 'BAC / TWG Verification',
      state: stateFor(3),
      timestamp: d.postQualDate ? formatDatePH(d.postQualDate) : null,
    },
    {
      key: 'bacres',
      label: '4. BAC Resolution',
      owner: 'BAC Chairperson',
      state: stateFor(4),
      timestamp: d.bacResolutionDate ? formatDatePH(d.bacResolutionDate) : null,
    },
    {
      key: 'noa',
      label: '5. HoPE NOA',
      owner: 'Medical Center Chief II',
      state: stateFor(5),
      timestamp: d.noaDate ? formatDatePH(d.noaDate) : null,
    },
  ]

  if (s === 'Posting & Solicitation') {
    return {
      steps,
      title: 'Currently with: Procurement / BAC Secretariat (Solicitation)',
      hint: 'Collect supplier bids / quotations, then click Open Bids / Abstract.',
      tone: 'blue',
    }
  }
  if (s === 'Opening & Evaluation') {
    return {
      steps,
      title: 'Currently with: Procurement / BAC Secretariat (Abstract of Quotations)',
      hint: 'Verify lowest responsive bid (LCRB/LCRQ) and select a supplier for Post-Qualification.',
      tone: 'amber',
    }
  }
  if (s === 'Post-Qualification') {
    return {
      steps,
      title: 'Currently with: BAC / TWG (Post-Qualification)',
      hint: 'Verify supplier eligibility and technical compliance, then pass to BAC Resolution.',
      tone: 'amber',
    }
  }
  if (s === 'For BAC Resolution') {
    return {
      steps,
      title: 'Currently with: BAC Chairperson',
      hint: 'Waiting for BAC Resolution Recommending Award before forwarding to HoPE.',
      tone: 'amber',
    }
  }
  if (s === 'For HoPE NOA') {
    return {
      steps,
      title: 'Currently with: Medical Center Chief II (HoPE)',
      hint: 'BAC Resolution approved. Waiting for HoPE to issue the Notice of Award (NOA).',
      tone: 'amber',
    }
  }
  if (s === 'Awarded') {
    const winningSupplier =
      d.supplierBids.find((b) => b.supplierBidId === d.selectedSupplierBidId)?.supplierName ||
      'winning supplier'
    return {
      steps,
      title: `Awarded — NOA ${d.noaNumber || 'Issued'}`,
      hint: `Awarded to ${winningSupplier}. Ready for Purchase Order (PO) & Notice to Proceed (NTP).`,
      tone: 'emerald',
    }
  }
  return {
    steps,
    title: 'Declared Failed Bidding (Section 35 / RA 12009)',
    hint: 'Returned to Procurement Projects for Mandatory Review & Re-Bidding.',
    tone: 'rose',
  }
})

function requestAction(
  title: string,
  description: string,
  confirmLabel: string,
  action: () => Promise<ProcurementExecutionDetail>,
  successMsg: string,
  tone: 'brand' | 'danger' = 'brand',
): void {
  pendingConfirm.value = {
    title,
    description,
    confirmLabel,
    tone,
    run: async () => {
      isActing.value = true
      errorMessage.value = ''
      successMessage.value = ''
      try {
        detail.value = await action()
        successMessage.value = successMsg
        void executionApprovals.refresh()
      } catch (err) {
        errorMessage.value = err instanceof Error ? err.message : 'Action failed.'
      } finally {
        isActing.value = false
      }
    },
  }
}

async function openStartModal(): Promise<void> {
  startProjectId.value = null
  startPhilgepsRef.value = ''
  startPostingDate.value = new Date().toISOString().slice(0, 10)
  startPreBidDate.value = ''
  startDeadline.value = ''
  startOpeningDate.value = ''
  startNotes.value = ''
  showStartModal.value = true
  isLoadingReady.value = true
  try {
    readyProjects.value = await procurementExecutionApiService.getReadyProjects()
    if (readyProjects.value.length > 0) {
      startProjectId.value = readyProjects.value[0]!.procurementProjectId
    }
  } catch (err) {
    errorMessage.value =
      err instanceof Error ? err.message : 'Unable to load Ready Procurement Projects.'
  } finally {
    isLoadingReady.value = false
  }
}

function requestStartExecution(): void {
  if (!startProjectId.value) {
    errorMessage.value = 'Please select a Ready Procurement Project.'
    return
  }
  const chosen = readyProjects.value.find(p => p.procurementProjectId === startProjectId.value)
  showStartModal.value = false
  pendingConfirm.value = {
    title: 'Start Bidding / Canvassing Execution',
    description: `Start ${chosen?.executionTrack === 'Competitive Bidding' ? 'Invitation to Bid (ITB)' : 'Request for Quotation / Canvass (RFQ)'} for ${chosen?.projectCode}?`,
    confirmLabel: 'Confirm & Start',
    run: async () => {
      isActing.value = true
      errorMessage.value = ''
      try {
        const created = await procurementExecutionApiService.startExecution({
          procurementProjectId: startProjectId.value!,
          philGEPSReferenceNo: startPhilgepsRef.value.trim() || null,
          postingDate: startPostingDate.value ? `${startPostingDate.value}T00:00:00Z` : null,
          preBidConferenceDate: startPreBidDate.value ? `${startPreBidDate.value}T00:00:00Z` : null,
          submissionDeadline: startDeadline.value ? `${startDeadline.value}T00:00:00Z` : null,
          openingDate: startOpeningDate.value ? `${startOpeningDate.value}T00:00:00Z` : null,
          solicitationNotes: startNotes.value.trim() || null,
        })
        successMessage.value = `${created.referenceNumber} created for ${created.projectCode}.`
        void executionApprovals.refresh()
        void router.push({
          name: 'procurement-execution-detail',
          params: { id: created.procurementExecutionId },
        })
      } catch (err) {
        errorMessage.value = err instanceof Error ? err.message : 'Unable to start execution.'
      } finally {
        isActing.value = false
      }
    },
  }
}

function openBidModal(): void {
  bidSupplierName.value = ''
  bidSupplierAddress.value = ''
  bidSupplierContact.value = ''
  bidPhilgepsNo.value = ''
  bidAmount.value = 0
  bidDeliveryDays.value = 30
  bidEligible.value = true
  bidDisqReason.value = ''
  bidRemarks.value = ''
  showBidModal.value = true
}

function requestAddBid(): void {
  if (!detail.value) return
  if (!bidSupplierName.value.trim() || bidAmount.value <= 0) {
    errorMessage.value = 'Supplier Name and a Quoted Amount greater than 0 are required.'
    return
  }
  const id = detail.value.procurementExecutionId
  const exceeds = bidAmount.value > detail.value.approvedBudget
  showBidModal.value = false
  requestAction(
    'Confirm Supplier Quotation / Bid',
    exceeds
      ? `Record quote from ${bidSupplierName.value.trim()} (${formatPHP(bidAmount.value)})? Note: This exceeds the ABC (${formatPHP(detail.value.approvedBudget)}) and will be automatically flagged as Non-Compliant.`
      : `Record quote from ${bidSupplierName.value.trim()} for ${formatPHP(bidAmount.value)}?`,
    'Confirm & Add Quote',
    () =>
      procurementExecutionApiService.addSupplierBid(id, {
        supplierName: bidSupplierName.value.trim(),
        supplierAddress: bidSupplierAddress.value.trim() || null,
        supplierContact: bidSupplierContact.value.trim() || null,
        philGEPSRegistrationNo: bidPhilgepsNo.value.trim() || null,
        quotedAmount: bidAmount.value,
        deliveryDays: bidDeliveryDays.value,
        isEligibleAndCompliant: bidEligible.value,
        disqualificationReason: bidDisqReason.value.trim() || null,
        remarks: bidRemarks.value.trim() || null,
      }),
    `Quotation from ${bidSupplierName.value.trim()} recorded.`,
  )
}

function openPostQualModal(bid: SupplierBidRecord): void {
  postQualBid.value = bid
  postQualDate.value = new Date().toISOString().slice(0, 10)
  postQualPassed.value = true
  postQualRemarks.value = ''
  showPostQualModal.value = true
}

function requestSavePostQual(): void {
  if (!detail.value || !postQualBid.value) return
  const id = detail.value.procurementExecutionId
  const bid = postQualBid.value
  showPostQualModal.value = false
  requestAction(
    'Confirm Post-Qualification Result',
    postQualPassed.value
      ? `Declare ${bid.supplierName} (${formatPHP(bid.quotedAmount)}) as Lowest Calculated & Responsive Bid (LCRB) and advance to BAC Resolution?`
      : `Post-disqualify ${bid.supplierName} and return to Abstract of Quotations to evaluate the next lowest bidder?`,
    postQualPassed.value ? 'Confirm LCRB & Forward to BAC' : 'Confirm Post-Disqualification',
    () =>
      procurementExecutionApiService.recordPostQualification(id, {
        supplierBidId: bid.supplierBidId,
        postQualDate: `${postQualDate.value}T00:00:00Z`,
        passed: postQualPassed.value,
        remarks: postQualRemarks.value.trim() || null,
      }),
    postQualPassed.value
      ? `${bid.supplierName} passed Post-Qualification. Ready for BAC Resolution.`
      : `${bid.supplierName} post-disqualified.`,
    postQualPassed.value ? 'brand' : 'danger',
  )
}

function openBacResModal(): void {
  bacResNumber.value = ''
  bacResDate.value = new Date().toISOString().slice(0, 10)
  bacResRemarks.value = ''
  showBacResModal.value = true
}

function requestApproveBacRes(): void {
  if (!detail.value) return
  const id = detail.value.procurementExecutionId
  showBacResModal.value = false
  requestAction(
    'Confirm BAC Resolution Recommending Award',
    `Approve BAC Resolution recommending award to ${winningBid.value?.supplierName ?? 'winning bidder'} (${formatPHP(winningBid.value?.quotedAmount ?? 0)}) and forward to HoPE for Notice of Award?`,
    'Confirm & Forward to HoPE',
    () =>
      procurementExecutionApiService.approveBACResolution(id, {
        bacResolutionNumber: bacResNumber.value.trim() || null,
        resolutionDate: `${bacResDate.value}T00:00:00Z`,
        remarks: bacResRemarks.value.trim() || null,
      }),
    'BAC Resolution approved. Ready for HoPE Notice of Award.',
  )
}

function openNoaModal(): void {
  noaNumber.value = ''
  noaDate.value = new Date().toISOString().slice(0, 10)
  noaRemarks.value = ''
  showNoaModal.value = true
}

function requestIssueNoa(): void {
  if (!detail.value) return
  const id = detail.value.procurementExecutionId
  showNoaModal.value = false
  requestAction(
    'Confirm HoPE Notice of Award (NOA)',
    `Issue official Notice of Award to ${winningBid.value?.supplierName ?? 'winning supplier'} for ${formatPHP(winningBid.value?.quotedAmount ?? 0)}?`,
    'Confirm & Issue NOA',
    () =>
      procurementExecutionApiService.issueNOA(id, {
        noaNumber: noaNumber.value.trim() || null,
        noaDate: `${noaDate.value}T00:00:00Z`,
        remarks: noaRemarks.value.trim() || null,
      }),
    'Notice of Award (NOA) issued successfully!',
  )
}

function openFailedModal(): void {
  failedDate.value = new Date().toISOString().slice(0, 10)
  failedReason.value = ''
  showFailedModal.value = true
}

function requestDeclareFailed(): void {
  if (!detail.value || !failedReason.value.trim()) {
    errorMessage.value = 'Reason for declaring failed bidding / canvassing is required.'
    return
  }
  const id = detail.value.procurementExecutionId
  showFailedModal.value = false
  requestAction(
    'Confirm Failed Bidding / Canvassing',
    `Declare ${detail.value.referenceNumber} as Failed? This will update ${detail.value.projectCode}'s failed-bidding counter (triggering Mandatory Review on 2nd failure).`,
    'Confirm Failure',
    () =>
      procurementExecutionApiService.declareFailed(id, {
        failedDate: `${failedDate.value}T00:00:00Z`,
        reason: failedReason.value.trim(),
      }),
    'Execution marked as Failed and parent Procurement Project updated.',
    'danger',
  )
}

async function executeConfirmedAction(): Promise<void> {
  if (!pendingConfirm.value) return
  const action = pendingConfirm.value
  pendingConfirm.value = null
  await action.run()
}

function printDocument(): void {
  window.print()
}

watch(
  () => route.params.id,
  () => {
    successMessage.value = ''
    errorMessage.value = ''
    void loadData()
  },
)

onMounted(() => {
  void loadData()
})
</script>

<template>
  <div class="mx-auto max-w-7xl space-y-6">
    <!-- ==================== LIST VIEW ==================== -->
    <template v-if="!isDetailView">
      <div class="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
        <div class="flex items-start gap-3.5">
          <div class="flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl bg-brand-50 text-brand-700 ring-1 ring-inset ring-brand-600/20">
            <Gavel :size="24" />
          </div>
          <div>
            <h1 class="text-2xl font-bold tracking-tight text-slate-900">
              Bidding, Canvassing &amp; Award (Part 3)
            </h1>
            <p class="mt-0.5 text-sm text-slate-500">
              Manage PhilGEPS Posting / RFQ Canvassing (DRMC-QR-104), Abstract of Quotations (HOP-QR-PRO-093/094), Post-Qualification, BAC Resolution, and HoPE Notice of Award (NOA).
            </p>
          </div>
        </div>

        <div class="flex items-center gap-2.5">
          <button type="button" class="drmc-btn-secondary" :disabled="isLoading" @click="loadData">
            <RefreshCw :size="16" :class="{ 'animate-spin': isLoading }" />
            Refresh
          </button>
          <button
            v-if="canStaffOrBacAct"
            type="button"
            class="drmc-btn-primary"
            @click="openStartModal"
          >
            <Plus :size="16" />
            Start Bidding / Canvassing
          </button>
        </div>
      </div>

      <!-- Alerts -->
      <div v-if="successMessage" class="flex items-center justify-between rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm font-medium text-emerald-900">
        <span>{{ successMessage }}</span>
        <button type="button" @click="successMessage = ''"><X :size="16" /></button>
      </div>
      <div v-if="errorMessage" class="flex items-center justify-between rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm font-medium text-red-900">
        <span>{{ errorMessage }}</span>
        <button type="button" @click="errorMessage = ''"><X :size="16" /></button>
      </div>

      <!-- Summary Cards -->
      <div class="grid grid-cols-2 gap-3 sm:grid-cols-5">
        <div class="drmc-card p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wider text-slate-500">Total Executions</p>
          <p class="mt-1 text-2xl font-bold text-slate-900 tabular-nums">{{ summaryCounts.total }}</p>
        </div>
        <div class="drmc-card p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wider text-amber-700">Posting / Abstract</p>
          <p class="mt-1 text-2xl font-bold text-amber-700 tabular-nums">{{ summaryCounts.solicitation }}</p>
        </div>
        <div class="drmc-card p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wider text-sky-700">For BAC Resolution</p>
          <p class="mt-1 text-2xl font-bold text-sky-700 tabular-nums">{{ summaryCounts.forBacRes }}</p>
        </div>
        <div class="drmc-card p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wider text-indigo-700">For HoPE NOA</p>
          <p class="mt-1 text-2xl font-bold text-indigo-700 tabular-nums">{{ summaryCounts.forHopeNoa }}</p>
        </div>
        <div class="drmc-card p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wider text-emerald-700">Awarded (NOA)</p>
          <p class="mt-1 text-2xl font-bold text-emerald-700 tabular-nums">{{ summaryCounts.awarded }}</p>
        </div>
      </div>

      <!-- Filters & Table -->
      <div class="drmc-card overflow-hidden">
        <div class="flex flex-wrap items-center gap-3 border-b border-slate-200 bg-slate-50/70 px-5 py-3.5">
          <div class="relative min-w-[220px] flex-1">
            <Search :size="16" class="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-slate-400" />
            <input v-model="searchQuery" type="text" placeholder="Search ITB/RFQ ref, project code, title, or supplier..." class="drmc-input pl-9 text-sm" />
          </div>
          <select v-model="statusFilter" class="drmc-input w-auto bg-white text-sm">
            <option value="ALL">All Statuses</option>
            <option value="Posting & Solicitation">Posting &amp; Solicitation</option>
            <option value="Opening & Evaluation">Opening &amp; Evaluation</option>
            <option value="For BAC Resolution">For BAC Resolution</option>
            <option value="For HoPE NOA">For HoPE NOA</option>
            <option value="Awarded">Awarded</option>
            <option value="Failed">Failed</option>
          </select>
          <select v-model="trackFilter" class="drmc-input w-auto bg-white text-sm">
            <option value="ALL">All Tracks</option>
            <option value="Competitive Bidding">Competitive Bidding</option>
            <option value="Alternative Mode">Alternative Mode</option>
          </select>
        </div>

        <div v-if="isLoading" class="p-12 text-center text-sm text-slate-500">Loading execution records...</div>
        <div v-else-if="filteredRecords.length === 0" class="p-12 text-center">
          <Gavel :size="32" class="mx-auto mb-2 text-slate-300" />
          <p class="text-sm font-semibold text-slate-700">No Bidding or Canvassing executions yet.</p>
          <p class="mt-1 text-xs text-slate-500">Click <strong>Start Bidding / Canvassing</strong> once a Procurement Project is Ready for Execution.</p>
        </div>
        <div v-else class="overflow-x-auto">
          <table class="w-full text-left text-sm">
            <thead class="border-b border-slate-200 bg-slate-50 text-[11px] font-semibold uppercase tracking-wider text-slate-500">
              <tr>
                <th class="px-5 py-3">Ref No. &amp; Project</th>
                <th class="px-4 py-3">Track &amp; Mode</th>
                <th class="px-4 py-3 text-center">Bids / Quotes</th>
                <th class="px-4 py-3 text-right">ABC / Awarded</th>
                <th class="px-4 py-3">Status</th>
                <th class="px-5 py-3 text-right">Action</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              <tr
                v-for="row in filteredRecords"
                :key="row.procurementExecutionId"
                class="cursor-pointer transition hover:bg-slate-50/80"
                @click="openDetail(row.procurementExecutionId)"
              >
                <td class="px-5 py-3.5">
                  <p class="font-bold text-slate-900">{{ row.referenceNumber }} <span class="text-xs font-normal text-slate-400">· Round {{ row.roundNo }}</span></p>
                  <p class="max-w-xs truncate text-xs text-slate-600">{{ row.projectCode }} — {{ row.projectTitle }}</p>
                  <p v-if="row.winningSupplierName" class="text-[11px] font-semibold text-emerald-700">
                    Winner: {{ row.winningSupplierName }}
                  </p>
                </td>
                <td class="px-4 py-3.5">
                  <p class="text-xs font-semibold text-slate-800">{{ row.modeOfProcurement }}</p>
                  <span
                    class="mt-0.5 inline-block rounded-full px-2 py-0.5 text-[10px] font-semibold"
                    :class="row.executionTrack === 'Competitive Bidding' ? 'bg-indigo-50 text-indigo-700' : 'bg-teal-50 text-teal-700'"
                  >
                    {{ row.executionTrack }}
                  </span>
                </td>
                <td class="px-4 py-3.5 text-center font-bold text-slate-800 tabular-nums">{{ row.bidCount }}</td>
                <td class="px-4 py-3.5 text-right tabular-nums">
                  <p class="text-xs text-slate-500">ABC: {{ formatPHP(row.approvedBudget) }}</p>
                  <p v-if="row.awardedAmount" class="font-bold text-emerald-700">Award: {{ formatPHP(row.awardedAmount) }}</p>
                </td>
                <td class="px-4 py-3.5">
                  <span :class="['inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-semibold', getStatusBadge(row.status)]">
                    {{ row.status }}
                  </span>
                  <p v-if="row.noaNumber" class="mt-1 text-[11px] font-semibold text-emerald-700">{{ row.noaNumber }}</p>
                </td>
                <td class="px-5 py-3.5 text-right">
                  <button type="button" class="drmc-btn-secondary text-xs" @click.stop="openDetail(row.procurementExecutionId)">
                    Open
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </template>

    <!-- ==================== DETAIL VIEW ==================== -->
    <template v-else>
      <div class="print:hidden flex flex-wrap items-center justify-between gap-3">
        <button type="button" class="drmc-btn-secondary" @click="backToList">
          <ArrowLeft :size="16" />
          Back to Bidding &amp; Canvassing
        </button>

        <div v-if="detail" class="flex flex-wrap items-center gap-2">
          <button type="button" class="drmc-btn-secondary" @click="printDocument">
            <Printer :size="16" />
            Print Abstract / NOA Summary
          </button>

          <button
            v-if="canStaffOrBacAct && (detail.status === 'Posting & Solicitation' || detail.status === 'Opening & Evaluation')"
            type="button"
            class="drmc-btn-primary"
            :disabled="isActing"
            @click="openBidModal"
          >
            <Plus :size="16" />
            Add Supplier Quote / Bid
          </button>

          <button
            v-if="canStaffOrBacAct && detail.status === 'Posting & Solicitation'"
            type="button"
            class="drmc-btn-secondary"
            :disabled="isActing || detail.supplierBids.length === 0"
            @click="
              requestAction(
                'Open Bids / Abstract of Quotations',
                `Close solicitation and open ${detail.supplierBids.length} recorded supplier quote(s) for evaluation?`,
                'Confirm & Open Evaluation',
                () => procurementExecutionApiService.openEvaluation(detail!.procurementExecutionId),
                'Advanced to Opening & Evaluation (Abstract of Quotations).',
              )
            "
          >
            <ClipboardCheck :size="16" />
            Open Bids / Abstract
          </button>

          <button
            v-if="canBacChairAct && detail.status === 'For BAC Resolution'"
            type="button"
            class="drmc-btn-primary"
            :disabled="isActing"
            @click="openBacResModal"
          >
            <FileText :size="16" />
            Approve BAC Resolution
          </button>

          <button
            v-if="canHopeAct && detail.status === 'For HoPE NOA'"
            type="button"
            class="drmc-btn-primary"
            :disabled="isActing"
            @click="openNoaModal"
          >
            <Award :size="16" />
            Issue HoPE Notice of Award (NOA)
          </button>

          <button
            v-if="canStaffOrBacAct && detail.status !== 'Awarded' && detail.status !== 'Failed'"
            type="button"
            class="inline-flex items-center gap-1.5 rounded-xl border border-rose-300 bg-rose-50 px-3.5 py-2 text-xs font-semibold text-rose-800 hover:bg-rose-100"
            :disabled="isActing"
            @click="openFailedModal"
          >
            <ShieldAlert :size="15" />
            Declare Failed
          </button>
        </div>
      </div>

      <!-- Alerts -->
      <div v-if="successMessage" class="print:hidden flex items-center justify-between rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm font-medium text-emerald-900">
        <span>{{ successMessage }}</span>
        <button type="button" @click="successMessage = ''"><X :size="16" /></button>
      </div>
      <div v-if="errorMessage" class="print:hidden flex items-center justify-between rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm font-medium text-red-900">
        <span>{{ errorMessage }}</span>
        <button type="button" @click="errorMessage = ''"><X :size="16" /></button>
      </div>

      <div v-if="isLoading || !detail" class="drmc-card p-12 text-center text-sm text-slate-500">
        Loading execution details...
      </div>

      <template v-else>
        <!-- EPA Short-of-Award Notice -->
        <div
          v-if="detail.hasIndicativeAPP && detail.status !== 'Awarded'"
          class="flex items-start gap-2.5 rounded-xl border border-amber-300 bg-amber-50 p-4 text-xs text-amber-950"
        >
          <AlertTriangle :size="16" class="mt-0.5 shrink-0 text-amber-700" />
          <div>
            <strong>Early Procurement Activity (Indicative APP):</strong>
            Procurement may proceed <em>short of award</em>. Ensure the GAA / Final APP is approved before issuing the official Notice of Award (NOA).
          </div>
        </div>

        <!-- Header & 5-Step Stepper -->
        <div class="drmc-card space-y-5 p-6">
          <div class="flex flex-wrap items-start justify-between gap-4 border-b border-slate-200 pb-4">
            <div>
              <div class="flex flex-wrap items-center gap-2">
                <h1 class="text-xl font-bold text-slate-900">{{ detail.referenceNumber }}</h1>
                <span :class="['inline-flex items-center rounded-full px-3 py-0.5 text-xs font-semibold', getStatusBadge(detail.status)]">
                  {{ detail.status }}
                </span>
                <span class="rounded-full bg-indigo-50 px-2.5 py-0.5 text-xs font-semibold text-indigo-700">
                  {{ detail.executionTrack }} · Round {{ detail.roundNo }}
                </span>
              </div>
              <p class="mt-1 text-base font-semibold text-slate-800">{{ detail.projectTitle }}</p>
              <p class="mt-0.5 text-xs text-slate-500">
                Project:
                <RouterLink
                  :to="{ name: 'procurement-project-detail', params: { id: detail.procurementProjectId } }"
                  class="font-semibold text-brand-700 hover:underline"
                >
                  {{ detail.projectCode }}
                </RouterLink>
                · Mode: {{ detail.modeOfProcurement }} · PRs: {{ detail.linkedPRNumbers.join(', ') }}
              </p>
            </div>
            <div class="text-right">
              <p class="text-[11px] font-semibold uppercase tracking-wider text-slate-500">Approved Budget (ABC)</p>
              <p class="text-2xl font-extrabold text-brand-700 tabular-nums">{{ formatPHP(detail.approvedBudget) }}</p>
              <p v-if="detail.awardedAmount" class="text-xs font-bold text-emerald-700">
                Awarded: {{ formatPHP(detail.awardedAmount) }} (Savings: {{ formatPHP(detail.approvedBudget - detail.awardedAmount) }})
              </p>
            </div>
          </div>

          <!-- Package-Tracker Progress Bar -->
          <WorkflowProgressStepper
            :steps="executionTracker.steps"
            :current-holder-title="executionTracker.title"
            :current-holder-hint="executionTracker.hint"
            :banner-tone="executionTracker.tone"
          />

          <div class="grid grid-cols-2 gap-3 text-xs sm:grid-cols-4">
            <div class="rounded-lg bg-slate-50 p-3">
              <p class="font-semibold uppercase text-slate-500">PhilGEPS Ref No.</p>
              <p class="mt-0.5 font-bold text-slate-900">{{ detail.philGEPSReferenceNo || '—' }}</p>
            </div>
            <div class="rounded-lg bg-slate-50 p-3">
              <p class="font-semibold uppercase text-slate-500">Posting / RFQ Date</p>
              <p class="mt-0.5 font-bold text-slate-900">{{ detail.postingDate ? formatDatePH(detail.postingDate) : '—' }}</p>
            </div>
            <div class="rounded-lg bg-slate-50 p-3">
              <p class="font-semibold uppercase text-slate-500">BAC Resolution</p>
              <p class="mt-0.5 font-bold text-slate-900">{{ detail.bacResolutionNumber || 'Pending' }}</p>
            </div>
            <div class="rounded-lg bg-slate-50 p-3">
              <p class="font-semibold uppercase text-slate-500">Notice of Award (NOA)</p>
              <p class="mt-0.5 font-bold text-emerald-700">{{ detail.noaNumber || 'Pending' }}</p>
            </div>
          </div>

          <!-- DRMC 2026 RA 12009 Posting & Pre-Bid Rules (HOP-SOP-PRO-002 / HOP-GL-PRO-009) -->
          <div
            v-if="detailGuidance"
            class="print:hidden rounded-xl border border-sky-200 bg-sky-50/70 px-4 py-3 text-xs text-sky-950"
          >
            <p class="font-bold text-sky-900">
              DRMC 2026 RA 12009 Compliance Guide · Target Milestone: {{ detailGuidance.milestoneDays }} Calendar Days
            </p>
            <p class="mt-1 text-sky-900/90">
              <strong>Posting:</strong> {{ detailGuidance.postingRule }}.
              <span class="ml-1">
                <strong>Pre-Bid Conference:</strong>
                {{
                  detailGuidance.preBidMandatory
                    ? 'MANDATORY (ABC ≥ ₱3M — ≥7 CDs after posting & ≥12 CDs before bid submission).'
                    : 'Optional / BAC discretion (ABC < ₱3M or Alternative Mode).'
                }}
              </span>
            </p>
          </div>
        </div>

        <!-- Abstract of Quotations / Bids Table (HOP-QR-PRO-093 / 094) -->
        <div class="drmc-card overflow-hidden">
          <div class="flex flex-wrap items-center justify-between gap-2 border-b border-slate-200 bg-slate-50 px-6 py-4">
            <div>
              <h2 class="text-base font-bold text-slate-900">
                Abstract of Quotations / Supplier Bids ({{ detail.supplierBids.length }})
              </h2>
              <p class="text-xs text-slate-500">
                Sorted automatically from lowest compliant quote. Quotes exceeding ABC ({{ formatPHP(detail.approvedBudget) }}) are flagged non-compliant under RA 12009.
              </p>
            </div>
          </div>

          <div v-if="detail.supplierBids.length === 0" class="p-10 text-center text-sm text-slate-500">
            No supplier quotations or bids recorded yet. Click <strong>Add Supplier Quote / Bid</strong> to encode offers.
          </div>

          <div v-else class="overflow-x-auto">
            <table class="w-full text-left text-xs">
              <thead class="border-b border-slate-200 bg-slate-50 font-semibold uppercase text-slate-500">
                <tr>
                  <th class="px-4 py-3">Rank</th>
                  <th class="px-4 py-3">Supplier / Bidder</th>
                  <th class="px-4 py-3">PhilGEPS Reg.</th>
                  <th class="px-4 py-3 text-right">Quoted Amount</th>
                  <th class="px-4 py-3 text-right">Variance vs ABC</th>
                  <th class="px-4 py-3">Compliance</th>
                  <th class="print:hidden px-4 py-3 text-right">Actions</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-slate-100">
                <tr
                  v-for="(bid, idx) in detail.supplierBids"
                  :key="bid.supplierBidId"
                  :class="bid.isLowestCalculatedResponsive ? 'bg-emerald-50/60' : ''"
                >
                  <td class="px-4 py-3 font-bold text-slate-700">
                    <span v-if="bid.isLowestCalculatedResponsive" class="rounded-full bg-emerald-600 px-2 py-0.5 text-[10px] text-white">LCRB</span>
                    <span v-else-if="bid.isEligibleAndCompliant">#{{ idx + 1 }}</span>
                    <span v-else class="text-rose-600">—</span>
                  </td>
                  <td class="px-4 py-3">
                    <p class="font-bold text-slate-900">{{ bid.supplierName }}</p>
                    <p v-if="bid.supplierAddress" class="text-[11px] text-slate-500">{{ bid.supplierAddress }}</p>
                    <p v-if="bid.deliveryDays" class="text-[11px] text-slate-500">Delivery: {{ bid.deliveryDays }} calendar days</p>
                  </td>
                  <td class="px-4 py-3 text-slate-600">{{ bid.philGEPSRegistrationNo || '—' }}</td>
                  <td class="px-4 py-3 text-right font-bold tabular-nums" :class="bid.exceedsABC ? 'text-rose-700' : 'text-slate-900'">
                    {{ formatPHP(bid.quotedAmount) }}
                  </td>
                  <td class="px-4 py-3 text-right tabular-nums" :class="bid.exceedsABC ? 'text-rose-700 font-semibold' : 'text-emerald-700'">
                    {{ bid.exceedsABC ? '+' : '-' }}{{ formatPHP(Math.abs(detail.approvedBudget - bid.quotedAmount)) }}
                  </td>
                  <td class="px-4 py-3">
                    <span
                      v-if="bid.isEligibleAndCompliant"
                      class="inline-flex items-center gap-1 rounded-full bg-emerald-50 px-2 py-0.5 font-semibold text-emerald-700"
                    >
                      <CheckCircle2 :size="12" /> Compliant
                    </span>
                    <div v-else>
                      <span class="inline-flex items-center rounded-full bg-rose-50 px-2 py-0.5 font-semibold text-rose-700">
                        {{ bid.exceedsABC ? 'Exceeds ABC' : 'Disqualified' }}
                      </span>
                      <p v-if="bid.disqualificationReason" class="mt-0.5 text-[11px] text-rose-700">{{ bid.disqualificationReason }}</p>
                    </div>
                  </td>
                  <td class="print:hidden px-4 py-3 text-right">
                    <div class="inline-flex items-center gap-1.5">
                      <button
                        v-if="canStaffOrBacAct && detail.status === 'Opening & Evaluation' && bid.isEligibleAndCompliant"
                        type="button"
                        class="drmc-btn-primary px-2.5 py-1 text-[11px]"
                        @click="openPostQualModal(bid)"
                      >
                        Post-Qualify
                      </button>
                      <button
                        v-if="canStaffOrBacAct && (detail.status === 'Posting & Solicitation' || detail.status === 'Opening & Evaluation')"
                        type="button"
                        class="rounded-lg p-1.5 text-slate-400 hover:bg-rose-50 hover:text-rose-700"
                        title="Remove quote"
                        @click="
                          requestAction(
                            'Remove Supplier Quotation',
                            `Remove quotation from ${bid.supplierName}?`,
                            'Remove',
                            () => procurementExecutionApiService.deleteSupplierBid(detail!.procurementExecutionId, bid.supplierBidId),
                            `Quotation from ${bid.supplierName} removed.`,
                            'danger',
                          )
                        "
                      >
                        <Trash2 :size="14" />
                      </button>
                    </div>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

        <!-- Award / Resolution Summary (when completed) -->
        <div v-if="detail.bacResolutionNumber || detail.noaNumber" class="drmc-card grid grid-cols-1 gap-4 p-6 text-sm sm:grid-cols-2">
          <div class="rounded-xl border border-slate-200 p-4">
            <p class="text-xs font-bold uppercase tracking-wider text-slate-500">BAC Resolution Recommending Award</p>
            <p class="mt-1 text-base font-bold text-slate-900">{{ detail.bacResolutionNumber || 'Pending' }}</p>
            <p v-if="detail.bacResolutionDate" class="text-xs text-slate-600">
              Date: {{ formatDatePH(detail.bacResolutionDate) }} · Signed by {{ detail.bacRecommendedByName }}
            </p>
            <p v-if="detail.bacResolutionRemarks" class="mt-1 text-xs text-slate-600">{{ detail.bacResolutionRemarks }}</p>
          </div>
          <div class="rounded-xl border border-emerald-200 bg-emerald-50/50 p-4">
            <p class="text-xs font-bold uppercase tracking-wider text-emerald-700">HoPE Notice of Award (NOA)</p>
            <p class="mt-1 text-base font-bold text-emerald-900">{{ detail.noaNumber || 'Awaiting HoPE Approval' }}</p>
            <p v-if="detail.noaDate" class="text-xs text-emerald-800">
              Issued: {{ formatDatePH(detail.noaDate) }} · Approved by {{ detail.awardedByName }}
            </p>
            <p v-if="detail.noaRemarks" class="mt-1 text-xs text-emerald-800">{{ detail.noaRemarks }}</p>
          </div>
        </div>

        <!-- Scope / Items Table -->
        <div class="drmc-card overflow-hidden">
          <div class="border-b border-slate-200 bg-slate-50 px-6 py-4">
            <h2 class="text-base font-bold text-slate-900">Items Covered ({{ detail.items.length }})</h2>
          </div>
          <div class="overflow-x-auto">
            <table class="w-full text-left text-xs">
              <thead class="bg-slate-50 font-semibold uppercase text-slate-500">
                <tr>
                  <th class="px-4 py-2.5">PR No.</th>
                  <th class="px-4 py-2.5">Stock No.</th>
                  <th class="px-4 py-2.5">Item Description</th>
                  <th class="px-4 py-2.5 text-right">Qty</th>
                  <th class="px-4 py-2.5">Unit</th>
                  <th class="px-4 py-2.5 text-right">ABC / Unit</th>
                  <th class="px-4 py-2.5 text-right">Total ABC</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-slate-100">
                <tr v-for="(item, idx) in detail.items" :key="idx">
                  <td class="px-4 py-2.5 font-semibold text-slate-700">{{ item.prNumber }}</td>
                  <td class="px-4 py-2.5 text-slate-500">{{ item.stockNo }}</td>
                  <td class="px-4 py-2.5 text-slate-900">{{ item.itemDescription }}</td>
                  <td class="px-4 py-2.5 text-right font-semibold tabular-nums">{{ item.quantity }}</td>
                  <td class="px-4 py-2.5 text-slate-600">{{ item.unit }}</td>
                  <td class="px-4 py-2.5 text-right tabular-nums">{{ formatPHP(item.estimatedUnitCost) }}</td>
                  <td class="px-4 py-2.5 text-right font-bold text-slate-900 tabular-nums">{{ formatPHP(item.estimatedTotalCost) }}</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </template>
    </template>

    <!-- ==================== MODALS ==================== -->
    <!-- Start Execution Modal -->
    <div v-if="showStartModal" class="print:hidden fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs" @click.self="showStartModal = false">
      <div class="w-full max-w-lg space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <div class="flex items-center justify-between">
          <h3 class="text-lg font-bold text-slate-900">Start Bidding / Canvassing Execution</h3>
          <button type="button" class="rounded-lg p-1 text-slate-400 hover:bg-slate-100" @click="showStartModal = false"><X :size="18" /></button>
        </div>

        <div v-if="isLoadingReady" class="p-6 text-center text-sm text-slate-500">Loading Ready Procurement Projects...</div>
        <div v-else-if="readyProjects.length === 0" class="rounded-xl border border-amber-200 bg-amber-50 p-4 text-xs text-amber-900">
          No Procurement Projects are currently in <strong>Ready for Execution</strong> status. Clear a project in <strong>Procurement Projects</strong> first.
        </div>
        <div v-else class="space-y-3 text-sm">
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Ready Procurement Project <span class="text-red-500">*</span></label>
            <select v-model="startProjectId" class="drmc-input bg-white text-sm">
              <option v-for="p in readyProjects" :key="p.procurementProjectId" :value="p.procurementProjectId">
                {{ p.projectCode }} — {{ p.projectTitle }} ({{ formatPHP(p.approvedBudget) }} · {{ p.executionTrack }})
              </option>
            </select>
          </div>
          <div class="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <div>
              <label class="mb-1 block text-xs font-semibold text-slate-700">PhilGEPS Reference No.</label>
              <input v-model="startPhilgepsRef" type="text" maxlength="100" placeholder="e.g., 10982345" class="drmc-input text-sm" />
            </div>
            <div>
              <label class="mb-1 block text-xs font-semibold text-slate-700">Posting / RFQ Issue Date</label>
              <input v-model="startPostingDate" type="date" class="drmc-input text-sm" />
            </div>
            <div>
              <label class="mb-1 block text-xs font-semibold text-slate-700">Submission Deadline</label>
              <input v-model="startDeadline" type="date" class="drmc-input text-sm" />
            </div>
            <div>
              <label class="mb-1 block text-xs font-semibold text-slate-700">Bid Opening Date</label>
              <input v-model="startOpeningDate" type="date" class="drmc-input text-sm" />
            </div>
          </div>
          <div
            v-if="startGuidance"
            class="rounded-xl border border-sky-200 bg-sky-50/80 p-3 text-xs text-sky-950"
          >
            <p class="font-bold text-sky-900">
              RA 12009 Rule · Target: {{ startGuidance.milestoneDays }} Calendar Days
            </p>
            <p class="mt-0.5">{{ startGuidance.postingRule }}</p>
            <p class="mt-0.5">
              <strong>Pre-Bid Conference:</strong>
              {{
                startGuidance.preBidMandatory
                  ? 'MANDATORY (ABC ≥ ₱3,000,000 — ≥12 CDs before bid deadline)'
                  : 'Optional (ABC < ₱3,000,000 or Alternative Mode)'
              }}
            </p>
          </div>
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Solicitation / Canvass Notes (Optional)</label>
            <textarea v-model="startNotes" rows="2" maxlength="1000" class="drmc-input text-sm" />
          </div>
        </div>

        <div class="flex justify-end gap-2 pt-2">
          <button type="button" class="drmc-btn-secondary" @click="showStartModal = false">Cancel</button>
          <button type="button" class="drmc-btn-primary" :disabled="!startProjectId" @click="requestStartExecution">Continue</button>
        </div>
      </div>
    </div>

    <!-- Add Supplier Bid Modal -->
    <div v-if="showBidModal" class="print:hidden fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs" @click.self="showBidModal = false">
      <div class="w-full max-w-lg space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <div class="flex items-center justify-between">
          <h3 class="text-lg font-bold text-slate-900">Add Supplier Quotation / Bid</h3>
          <button type="button" class="rounded-lg p-1 text-slate-400 hover:bg-slate-100" @click="showBidModal = false"><X :size="18" /></button>
        </div>
        <div class="space-y-3 text-sm">
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Supplier / Bidder Name <span class="text-red-500">*</span></label>
            <input v-model="bidSupplierName" type="text" maxlength="200" class="drmc-input text-sm" />
          </div>
          <div class="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <div>
              <label class="mb-1 block text-xs font-semibold text-slate-700">Quoted / Bid Amount (₱) <span class="text-red-500">*</span></label>
              <input v-model.number="bidAmount" type="number" min="0" step="0.01" class="drmc-input text-sm" />
              <p v-if="detail && bidAmount > detail.approvedBudget" class="mt-1 text-[11px] font-semibold text-rose-700">
                Exceeds ABC ({{ formatPHP(detail.approvedBudget) }}) — will be marked Non-Compliant.
              </p>
            </div>
            <div>
              <label class="mb-1 block text-xs font-semibold text-slate-700">Delivery Period (Calendar Days)</label>
              <input v-model.number="bidDeliveryDays" type="number" min="1" class="drmc-input text-sm" />
            </div>
            <div>
              <label class="mb-1 block text-xs font-semibold text-slate-700">PhilGEPS Registration No.</label>
              <input v-model="bidPhilgepsNo" type="text" maxlength="100" class="drmc-input text-sm" />
            </div>
            <div>
              <label class="mb-1 block text-xs font-semibold text-slate-700">Contact Info</label>
              <input v-model="bidSupplierContact" type="text" maxlength="150" class="drmc-input text-sm" />
            </div>
          </div>
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Supplier Address</label>
            <input v-model="bidSupplierAddress" type="text" maxlength="300" class="drmc-input text-sm" />
          </div>
          <label class="flex items-center gap-2 text-xs font-semibold text-slate-700">
            <input v-model="bidEligible" type="checkbox" class="h-4 w-4 rounded border-slate-300" />
            Technically &amp; Legally Eligible / Compliant
          </label>
          <div v-if="!bidEligible">
            <label class="mb-1 block text-xs font-semibold text-slate-700">Disqualification Reason</label>
            <input v-model="bidDisqReason" type="text" maxlength="500" class="drmc-input text-sm" />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <button type="button" class="drmc-btn-secondary" @click="showBidModal = false">Cancel</button>
          <button type="button" class="drmc-btn-primary" @click="requestAddBid">Continue</button>
        </div>
      </div>
    </div>

    <!-- Post-Qualification Modal -->
    <div v-if="showPostQualModal && postQualBid" class="print:hidden fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs" @click.self="showPostQualModal = false">
      <div class="w-full max-w-md space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <h3 class="text-lg font-bold text-slate-900">Record TWG / BAC Post-Qualification</h3>
        <p class="text-xs text-slate-600">
          Bidder: <strong>{{ postQualBid.supplierName }}</strong> · Quote: <strong>{{ formatPHP(postQualBid.quotedAmount) }}</strong>
        </p>
        <div class="space-y-3 text-sm">
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Post-Qualification Date</label>
            <input v-model="postQualDate" type="date" class="drmc-input text-sm" />
          </div>
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Result</label>
            <select v-model="postQualPassed" class="drmc-input bg-white text-sm">
              <option :value="true">Passed — Declare LCRB &amp; Forward for BAC Resolution</option>
              <option :value="false">Failed — Post-Disqualify &amp; Evaluate Next Lowest</option>
            </select>
          </div>
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Findings / Remarks</label>
            <textarea v-model="postQualRemarks" rows="3" maxlength="1500" class="drmc-input text-sm" />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <button type="button" class="drmc-btn-secondary" @click="showPostQualModal = false">Cancel</button>
          <button type="button" class="drmc-btn-primary" @click="requestSavePostQual">Continue</button>
        </div>
      </div>
    </div>

    <!-- BAC Resolution Modal -->
    <div v-if="showBacResModal" class="print:hidden fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs" @click.self="showBacResModal = false">
      <div class="w-full max-w-md space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <h3 class="text-lg font-bold text-slate-900">Approve BAC Resolution Recommending Award</h3>
        <div class="space-y-3 text-sm">
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">BAC Resolution No. (Leave blank to auto-generate)</label>
            <input v-model="bacResNumber" type="text" maxlength="100" placeholder="Auto: BAC-RES-2027-0001" class="drmc-input text-sm" />
          </div>
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Resolution Date</label>
            <input v-model="bacResDate" type="date" class="drmc-input text-sm" />
          </div>
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Remarks (Optional)</label>
            <textarea v-model="bacResRemarks" rows="2" maxlength="1500" class="drmc-input text-sm" />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <button type="button" class="drmc-btn-secondary" @click="showBacResModal = false">Cancel</button>
          <button type="button" class="drmc-btn-primary" @click="requestApproveBacRes">Continue</button>
        </div>
      </div>
    </div>

    <!-- HoPE NOA Modal -->
    <div v-if="showNoaModal" class="print:hidden fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs" @click.self="showNoaModal = false">
      <div class="w-full max-w-md space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <h3 class="text-lg font-bold text-slate-900">Issue HoPE Notice of Award (NOA)</h3>
        <div class="space-y-3 text-sm">
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">NOA Number (Leave blank to auto-generate)</label>
            <input v-model="noaNumber" type="text" maxlength="100" placeholder="Auto: NOA-2027-0001" class="drmc-input text-sm" />
          </div>
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">NOA Date</label>
            <input v-model="noaDate" type="date" class="drmc-input text-sm" />
          </div>
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">HoPE Remarks (Optional)</label>
            <textarea v-model="noaRemarks" rows="2" maxlength="1500" class="drmc-input text-sm" />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <button type="button" class="drmc-btn-secondary" @click="showNoaModal = false">Cancel</button>
          <button type="button" class="drmc-btn-primary" @click="requestIssueNoa">Continue</button>
        </div>
      </div>
    </div>

    <!-- Declare Failed Modal -->
    <div v-if="showFailedModal" class="print:hidden fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs" @click.self="showFailedModal = false">
      <div class="w-full max-w-md space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <h3 class="text-lg font-bold text-slate-900">Declare Failed Bidding / Canvassing</h3>
        <div class="space-y-3 text-sm">
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Date</label>
            <input v-model="failedDate" type="date" class="drmc-input text-sm" />
          </div>
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Reason <span class="text-red-500">*</span></label>
            <textarea v-model="failedReason" rows="3" maxlength="1000" placeholder="e.g., No quotations/bids received, all bids exceeded ABC, or post-disqualification" class="drmc-input text-sm" />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <button type="button" class="drmc-btn-secondary" @click="showFailedModal = false">Cancel</button>
          <button type="button" class="drmc-btn-primary" @click="requestDeclareFailed">Continue</button>
        </div>
      </div>
    </div>

    <!-- In-App Confirmation Modal -->
    <PPMPConfirmModal
      :open="pendingConfirm !== null"
      :title="pendingConfirm?.title ?? ''"
      :description="pendingConfirm?.description ?? ''"
      :confirm-label="pendingConfirm?.confirmLabel ?? 'Confirm'"
      :tone="pendingConfirm?.tone ?? 'brand'"
      :loading="isActing"
      @cancel="pendingConfirm = null"
      @confirm="executeConfirmedAction"
    />
  </div>
</template>
