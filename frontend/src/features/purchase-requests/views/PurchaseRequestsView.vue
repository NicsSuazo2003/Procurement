<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import {
  AlertCircle,
  ArrowLeft,
  CheckCircle2,
  ClipboardCheck,
  FilePlus2,
  FileText,
  FolderKanban,
  Pencil,
  Printer,
  RefreshCw,
  RotateCcw,
  Search,
  Send,
  ShieldCheck,
  X,
  XCircle,
} from '@lucide/vue'

import { useAuthStore } from '@/stores/auth'
import { usePurchaseRequestApprovalsStore } from '@/stores/purchase-request-approvals'
import PPMPConfirmModal from '@/features/ppmp-app/components/PPMPConfirmModal.vue'
import WorkflowProgressStepper, {
  type WorkflowTrackerStep,
} from '@/shared/components/WorkflowProgressStepper.vue'
import { usePlanningOptions } from '@/features/ppmp-app/composables/usePlanningOptions'
import { formatDatePH, formatPHP } from '@/shared/utilities/ppmpUiHelpers'
import CreatePurchaseRequestModal from '../components/CreatePurchaseRequestModal.vue'
import { purchaseRequestApiService } from '../services/purchaseRequestApiService'
import type {
  PurchaseRequestDetail,
  PurchaseRequestListRecord,
  PurchaseRequestStatus,
} from '../models/purchase-request.types'

const route = useRoute()
const router = useRouter()
const authStore = useAuthStore()
const prApprovals = usePurchaseRequestApprovalsStore()
const { fundSources } = usePlanningOptions()

const records = ref<PurchaseRequestListRecord[]>([])
const detail = ref<PurchaseRequestDetail | null>(null)
const isLoading = ref(false)
const isActing = ref(false)
const errorMessage = ref('')
const successMessage = ref('')

const searchQuery = ref('')
const statusFilter = ref<'ALL' | PurchaseRequestStatus>('ALL')
const showCreateModal = ref(false)

// ALOBS Certification Modal
const showALOBSModal = ref(false)
const alobsNumber = ref('')
const alobsDate = ref(new Date().toISOString().slice(0, 10))
const alobsFundSource = ref('GAA')
const alobsRemarks = ref('')

// Return / Cancel Reason Modal
const reasonModal = ref<{
  mode: 'unit-head-return' | 'budget-return' | 'cancel'
  title: string
  description: string
  confirmLabel: string
} | null>(null)
const reasonInput = ref('')

// Confirmation Modal
const pendingConfirm = ref<{
  title: string
  description: string
  confirmLabel: string
  run: () => Promise<void>
} | null>(null)

const detailId = computed(() =>
  route.params.id !== undefined ? Number(route.params.id) : null,
)
const isDetailView = computed(() => detailId.value !== null)

const canCreatePR = computed(() =>
  authStore.hasAnyRole(['End-user', 'Unit Head', 'Procurement Staff', 'System Administrator']),
)
const isUnitHead = computed(() => authStore.hasRole('Unit Head'))
const canCreateProject = computed(() =>
  authStore.hasAnyRole([
    'Procurement Staff',
    'Bids and Awards Committee Secretariat',
    'System Administrator',
  ]),
)
const canUnitHeadAct = computed(() =>
  authStore.hasAnyRole(['Unit Head', 'System Administrator']),
)

// Edit PR Modal (for Draft / Returned PRs)
const showEditPRModal = ref(false)
const editPurpose = ref('')
const editItems = ref<
  {
    appItemId: number
    itemDescription: string
    unit: string
    estimatedUnitCost: number
    quantity: number
    maxAllowed: number
  }[]
>([])
const isLoadingEditBalances = ref(false)

async function openEditPRModal(): Promise<void> {
  if (!detail.value) return
  editPurpose.value = detail.value.purpose
  editItems.value = detail.value.items.map((item) => ({
    appItemId: item.appItemId,
    itemDescription: item.itemDescription,
    unit: item.unit,
    estimatedUnitCost: item.estimatedUnitCost,
    quantity: item.quantity,
    maxAllowed: item.quantity,
  }))
  showEditPRModal.value = true
  isLoadingEditBalances.value = true
  try {
    const balances = await purchaseRequestApiService.getApprovedAPPItems(detail.value.appId)
    const balanceMap = new Map(balances.map((b) => [b.appItemId, b.remainingQuantity]))
    editItems.value = editItems.value.map((row) => ({
      ...row,
      maxAllowed: row.quantity + (balanceMap.get(row.appItemId) ?? 0),
    }))
  } catch {
    // Keep existing quantities as max fallback if balance lookup fails
  } finally {
    isLoadingEditBalances.value = false
  }
}

function requestSaveEditPR(): void {
  if (!detail.value) return
  if (!editPurpose.value.trim()) {
    errorMessage.value = 'Purpose / Remarks is required.'
    return
  }
  const validItems = editItems.value.filter((i) => i.quantity > 0)
  if (validItems.length === 0) {
    errorMessage.value = 'At least one item with quantity greater than 0 is required.'
    return
  }
  const overLimit = validItems.find((i) => i.quantity > i.maxAllowed)
  if (overLimit) {
    errorMessage.value = `Quantity for "${overLimit.itemDescription}" exceeds remaining Approved APP balance (${overLimit.maxAllowed} ${overLimit.unit}).`
    return
  }

  const prId = detail.value.purchaseRequestId
  const prNo = detail.value.prNumber
  showEditPRModal.value = false
  requestSimpleAction(
    'Confirm Purchase Request Changes',
    `Save updated Purpose and item quantities for ${prNo}?`,
    'Confirm & Save Changes',
    () =>
      purchaseRequestApiService.update(prId, {
        purpose: editPurpose.value.trim(),
        items: validItems.map((i) => ({
          appItemId: i.appItemId,
          quantity: i.quantity,
        })),
      }),
    `${prNo} updated successfully. You may now submit it.`,
  )
}
const canCertifyALOBS = computed(() =>
  authStore.hasAnyRole(['PBDC', 'Chief Administrative Officer', 'System Administrator']),
)
const canHopeApprove = computed(() =>
  authStore.hasAnyRole([
    'Head of the Procuring Entity',
    'Medical Center Chief',
    'System Administrator',
  ]),
)

const filteredRecords = computed(() => {
  const q = searchQuery.value.trim().toLowerCase()
  return records.value.filter((r) => {
    const matchesStatus = statusFilter.value === 'ALL' || r.status === statusFilter.value
    const matchesQuery =
      !q ||
      r.prNumber.toLowerCase().includes(q) ||
      r.appReference.toLowerCase().includes(q) ||
      r.departmentName.toLowerCase().includes(q) ||
      r.purpose.toLowerCase().includes(q) ||
      (r.alobsNumber?.toLowerCase().includes(q) ?? false)
    return matchesStatus && matchesQuery
  })
})

const summaryCounts = computed(() => ({
  total: records.value.length,
  forUnitHead: records.value.filter((r) => r.status === 'For Unit Head Approval').length,
  forALOBS: records.value.filter((r) => r.status === 'For ALOBS Certification').length,
  forHope: records.value.filter((r) => r.status === 'ALOBS Certified').length,
  approved: records.value.filter((r) => r.status === 'Approved').length,
}))

function getPRStatusBadge(status: PurchaseRequestStatus): string {
  switch (status) {
    case 'Approved':
      return 'bg-emerald-50 text-emerald-800 ring-1 ring-inset ring-emerald-600/20'
    case 'ALOBS Certified':
      return 'bg-indigo-50 text-indigo-800 ring-1 ring-inset ring-indigo-600/20'
    case 'For ALOBS Certification':
      return 'bg-sky-50 text-sky-800 ring-1 ring-inset ring-sky-600/20'
    case 'For Unit Head Approval':
      return 'bg-amber-50 text-amber-800 ring-1 ring-inset ring-amber-600/20'
    case 'Returned by Unit Head':
    case 'Returned by Budget':
      return 'bg-rose-50 text-rose-800 ring-1 ring-inset ring-rose-600/20'
    case 'Cancelled':
      return 'bg-slate-100 text-slate-500 ring-1 ring-inset ring-slate-300'
    default:
      return 'bg-slate-100 text-slate-700 ring-1 ring-inset ring-slate-300'
  }
}

function getStageIndex(status: PurchaseRequestStatus): number {
  switch (status) {
    case 'Draft':
    case 'Returned by Unit Head':
    case 'Returned by Budget':
      return 1
    case 'For Unit Head Approval':
      return 2
    case 'For ALOBS Certification':
      return 3
    case 'ALOBS Certified':
      return 4
    case 'Approved':
      return 5
    default:
      return 0
  }
}

async function loadData(): Promise<void> {
  isLoading.value = true
  errorMessage.value = ''
  try {
    if (isDetailView.value && detailId.value) {
      detail.value = await purchaseRequestApiService.getById(detailId.value)
    } else {
      detail.value = null
      records.value = await purchaseRequestApiService.getAll()
    }
  } catch (err) {
    errorMessage.value =
      err instanceof Error ? err.message : 'Unable to load Purchase Requests.'
  } finally {
    isLoading.value = false
  }
}

function openDetail(id: number): void {
  void router.push({ name: 'purchase-request-detail', params: { id } })
}

function backToList(): void {
  void router.push({ name: 'purchase-requests' })
}

function handlePRCreated(pr: PurchaseRequestDetail): void {
  showCreateModal.value = false
  successMessage.value = `Purchase Request ${pr.prNumber} created.`
  openDetail(pr.purchaseRequestId)
}

function requestSimpleAction(
  title: string,
  description: string,
  confirmLabel: string,
  action: () => Promise<PurchaseRequestDetail>,
  successText: string,
): void {
  pendingConfirm.value = {
    title,
    description,
    confirmLabel,
    run: async () => {
      isActing.value = true
      errorMessage.value = ''
      successMessage.value = ''
      try {
        detail.value = await action()
        successMessage.value = successText
      } catch (err) {
        errorMessage.value = err instanceof Error ? err.message : 'Action failed.'
      } finally {
        isActing.value = false
      }
    },
  }
}

async function openALOBSModal(): Promise<void> {
  alobsNumber.value = detail.value?.alobsNumber ?? ''
  alobsDate.value = detail.value?.alobsDate
    ? detail.value.alobsDate.slice(0, 10)
    : new Date().toISOString().slice(0, 10)
  alobsFundSource.value = detail.value?.fundSource || fundSources.value[0] || 'GAA'
  alobsRemarks.value = detail.value?.alobsRemarks ?? ''
  showALOBSModal.value = true

  if (!alobsNumber.value && detail.value) {
    try {
      alobsNumber.value = await purchaseRequestApiService.getNextALOBSNumber(
        detail.value.planningYearId,
      )
    } catch {
      // Allow manual entry if auto-suggestion fails
    }
  }
}

function requestCertifyALOBS(): void {
  if (!detail.value) return
  if (!alobsNumber.value.trim() || !alobsDate.value || !alobsFundSource.value.trim()) {
    errorMessage.value = 'ALOBS Number, ALOBS Date, and Source of Funds are required.'
    return
  }
  const prId = detail.value.purchaseRequestId
  const prNo = detail.value.prNumber
  showALOBSModal.value = false
  requestSimpleAction(
    'Confirm ALOBS / Fund Availability Certification',
    `Certify fund availability for ${prNo} with ALOBS No. ${alobsNumber.value.trim()} (${alobsFundSource.value.trim()})?`,
    'Confirm & Certify ALOBS',
    () =>
      purchaseRequestApiService.certifyALOBS(prId, {
        alobsNumber: alobsNumber.value.trim(),
        alobsDate: `${alobsDate.value}T00:00:00Z`,
        fundSource: alobsFundSource.value.trim(),
        remarks: alobsRemarks.value.trim() || null,
      }),
    `ALOBS No. ${alobsNumber.value.trim()} certified for ${prNo}. Ready for HoPE approval.`,
  )
}

function openReasonModal(mode: 'unit-head-return' | 'budget-return' | 'cancel'): void {
  reasonInput.value = ''
  if (mode === 'unit-head-return') {
    reasonModal.value = {
      mode,
      title: 'Return Purchase Request to End-User',
      description: 'Provide the reason so the End-User can revise and resubmit.',
      confirmLabel: 'Confirm Return',
    }
  } else if (mode === 'budget-return') {
    reasonModal.value = {
      mode,
      title: 'Return Purchase Request (Budget / ALOBS)',
      description: 'State the budget or fund-availability issue to resolve.',
      confirmLabel: 'Confirm Return',
    }
  } else {
    reasonModal.value = {
      mode,
      title: 'Cancel Purchase Request',
      description: 'Cancelling releases its reserved Approved APP balance back for other requests.',
      confirmLabel: 'Yes, Cancel PR',
    }
  }
}

async function submitReasonModal(): Promise<void> {
  if (!detail.value || !reasonModal.value) return
  const { mode } = reasonModal.value
  const reason = reasonInput.value.trim()
  if (mode !== 'cancel' && !reason) {
    errorMessage.value = 'Please enter a reason.'
    return
  }
  const prId = detail.value.purchaseRequestId
  const prNo = detail.value.prNumber
  reasonModal.value = null
  isActing.value = true
  errorMessage.value = ''
  successMessage.value = ''
  try {
    if (mode === 'unit-head-return') {
      detail.value = await purchaseRequestApiService.returnByUnitHead(prId, reason)
      successMessage.value = `${prNo} returned to End-User.`
    } else if (mode === 'budget-return') {
      detail.value = await purchaseRequestApiService.returnByBudget(prId, reason)
      successMessage.value = `${prNo} returned by Budget / ALOBS.`
    } else {
      detail.value = await purchaseRequestApiService.cancel(prId, reason || null)
      successMessage.value = `${prNo} has been cancelled and its APP balance released.`
    }
    void prApprovals.refresh()
  } catch (err) {
    errorMessage.value = err instanceof Error ? err.message : 'Unable to complete action.'
  } finally {
    isActing.value = false
  }
}

async function executeConfirmedAction(): Promise<void> {
  if (!pendingConfirm.value) return
  const action = pendingConfirm.value
  pendingConfirm.value = null
  await action.run()
  void prApprovals.refresh()
}

function printPR(): void {
  window.print()
}

const prTracker = computed<{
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
  const isReturned = s === 'Returned by Unit Head' || s === 'Returned by Budget'
  const isCancelled = s === 'Cancelled'

  const stateFor = (stepNum: number): WorkflowTrackerStep['state'] => {
    if (isCancelled) return stepNum === 1 ? 'failed' : 'upcoming'
    if (s === 'Approved') return 'done'
    if (isReturned && stepNum === 1) return 'returned'
    if (idx > stepNum) return 'done'
    if (idx === stepNum) return 'current'
    return 'upcoming'
  }

  const steps: WorkflowTrackerStep[] = [
    {
      key: 'draft',
      label: '1. Request Created',
      owner: 'End-User / Unit',
      state: stateFor(1),
      timestamp: d.requestedAt ? formatDatePH(d.requestedAt) : null,
    },
    {
      key: 'uh',
      label: '2. Unit Head',
      owner: 'Unit Head Sign-Off',
      state: stateFor(2),
      timestamp: d.unitHeadApprovedAt ? formatDatePH(d.unitHeadApprovedAt) : null,
    },
    {
      key: 'alobs',
      label: '3. Budget / ALOBS',
      owner: 'PBDC / Budget Officer',
      state: stateFor(3),
      timestamp: d.alobsDate ? formatDatePH(d.alobsDate) : null,
    },
    {
      key: 'hope',
      label: '4. HoPE Approval',
      owner: 'Medical Center Chief II',
      state: stateFor(4),
      timestamp: d.approvedAt ? formatDatePH(d.approvedAt) : null,
    },
    {
      key: 'approved',
      label: '5. Ready for Bidding',
      owner: 'Procurement / BAC',
      state: s === 'Approved' ? 'done' : 'upcoming',
      timestamp: d.linkedProjectCode ? `Project ${d.linkedProjectCode}` : null,
    },
  ]

  if (s === 'Draft') {
    return {
      steps,
      title: 'Currently with: Requesting Unit (Draft)',
      hint: 'Review items and click Submit to send this PR for approval.',
      tone: 'blue',
    }
  }
  if (s === 'For Unit Head Approval') {
    return {
      steps,
      title: 'Currently with: Unit Head',
      hint: 'Waiting for Unit Head endorsement before forwarding to Budget / ALOBS.',
      tone: 'amber',
    }
  }
  if (s === 'For ALOBS Certification') {
    return {
      steps,
      title: 'Currently with: Budget / PBDC (ALOBS)',
      hint: 'Waiting for fund availability check and ALOBS Number certification.',
      tone: 'amber',
    }
  }
  if (s === 'ALOBS Certified') {
    return {
      steps,
      title: 'Currently with: Medical Center Chief II (HoPE)',
      hint: 'Funds are certified (ALOBS). Waiting for final HoPE approval.',
      tone: 'amber',
    }
  }
  if (s === 'Approved') {
    return {
      steps,
      title: d.linkedProjectCode
        ? `Approved & Linked to Project ${d.linkedProjectCode}`
        : 'Approved PR — Ready for Procurement Project',
      hint: d.linkedProjectCode
        ? 'Procurement is now handling this request under Procurement Projects / Bidding.'
        : 'Procurement Staff / BAC Secretariat can now convert this PR into a Procurement Project.',
      tone: 'emerald',
    }
  }
  if (isReturned) {
    return {
      steps,
      title: `Returned to Requesting Unit (${s})`,
      hint: 'Check the return remarks below, edit the PR, and resubmit.',
      tone: 'rose',
    }
  }
  return {
    steps,
    title: 'Purchase Request Cancelled',
    hint: 'Reserved APP budget has been released back to the Approved APP.',
    tone: 'rose',
  }
})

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
            <ClipboardCheck :size="24" />
          </div>
          <div>
            <h1 class="text-2xl font-bold tracking-tight text-slate-900">
              Purchase Requests (PR) &amp; ALOBS
            </h1>
            <p class="mt-0.5 text-sm text-slate-500">
              Create APP-linked Purchase Requests, certify fund availability (ALOBS), and route for HoPE approval.
            </p>
          </div>
        </div>

        <div class="flex flex-wrap items-center gap-2.5">
          <button
            type="button"
            class="drmc-btn-secondary"
            :disabled="isLoading"
            @click="loadData"
          >
            <RefreshCw :size="15" :class="{ 'animate-spin': isLoading }" />
            Refresh
          </button>

          <button
            v-if="canCreatePR"
            type="button"
            class="drmc-btn-primary"
            @click="showCreateModal = true"
          >
            <FilePlus2 :size="16" />
            New Purchase Request
          </button>
        </div>
      </div>

      <!-- 3-Step Plain-English Guide -->
      <div class="grid grid-cols-1 gap-3 rounded-2xl border border-brand-200/80 bg-brand-50/40 p-4 sm:grid-cols-3">
        <div class="flex items-start gap-2.5">
          <span class="flex h-6 w-6 shrink-0 items-center justify-center rounded-full bg-brand-700 text-xs font-bold text-white">1</span>
          <p class="text-xs leading-relaxed text-slate-700">
            <strong class="block text-slate-900">Pick from Approved APP</strong>
            Every PR item must come from an Approved APP within its remaining balance (RA 12009).
          </p>
        </div>
        <div class="flex items-start gap-2.5">
          <span class="flex h-6 w-6 shrink-0 items-center justify-center rounded-full bg-brand-700 text-xs font-bold text-white">2</span>
          <p class="text-xs leading-relaxed text-slate-700">
            <strong class="block text-slate-900">Unit Head &amp; ALOBS Certification</strong>
            Unit Head approves the request, then Budget / PBDC certifies fund availability (ALOBS No.).
          </p>
        </div>
        <div class="flex items-start gap-2.5">
          <span class="flex h-6 w-6 shrink-0 items-center justify-center rounded-full bg-brand-700 text-xs font-bold text-white">3</span>
          <p class="text-xs leading-relaxed text-slate-700">
            <strong class="block text-slate-900">HoPE Approval &amp; Print</strong>
            Once approved by the Medical Center Chief II, the PR is ready for Canvassing or Bidding.
          </p>
        </div>
      </div>

      <!-- Alerts -->
      <div v-if="errorMessage" class="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm font-medium text-red-700">
        {{ errorMessage }}
      </div>
      <div v-if="successMessage" class="rounded-xl border border-brand-200 bg-brand-50 px-4 py-3 text-sm font-medium text-brand-800">
        {{ successMessage }}
      </div>

      <!-- Summary Cards -->
      <div class="grid grid-cols-2 gap-4 lg:grid-cols-5">
        <div class="drmc-card p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wider text-slate-500">Total PRs</p>
          <p class="mt-1 text-2xl font-bold text-slate-900 tabular-nums">{{ summaryCounts.total }}</p>
        </div>
        <div class="drmc-card p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wider text-amber-700">For Unit Head</p>
          <p class="mt-1 text-2xl font-bold text-amber-700 tabular-nums">{{ summaryCounts.forUnitHead }}</p>
        </div>
        <div class="drmc-card p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wider text-sky-700">For ALOBS</p>
          <p class="mt-1 text-2xl font-bold text-sky-700 tabular-nums">{{ summaryCounts.forALOBS }}</p>
        </div>
        <div class="drmc-card p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wider text-indigo-700">For HoPE Approval</p>
          <p class="mt-1 text-2xl font-bold text-indigo-700 tabular-nums">{{ summaryCounts.forHope }}</p>
        </div>
        <div class="drmc-card p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wider text-emerald-700">Approved PRs</p>
          <p class="mt-1 text-2xl font-bold text-emerald-700 tabular-nums">{{ summaryCounts.approved }}</p>
        </div>
      </div>

      <!-- List Card -->
      <div class="drmc-card overflow-hidden">
        <div class="flex flex-col gap-3 border-b border-slate-200/80 p-4 sm:flex-row sm:items-center sm:justify-between">
          <select v-model="statusFilter" class="drmc-input w-full bg-white py-2 text-sm sm:w-56">
            <option value="ALL">All Statuses</option>
            <option value="Draft">Draft</option>
            <option value="For Unit Head Approval">For Unit Head Approval</option>
            <option value="For ALOBS Certification">For ALOBS Certification</option>
            <option value="ALOBS Certified">ALOBS Certified</option>
            <option value="Approved">Approved</option>
            <option value="Returned by Unit Head">Returned by Unit Head</option>
            <option value="Returned by Budget">Returned by Budget</option>
            <option value="Cancelled">Cancelled</option>
          </select>

          <div class="relative w-full sm:w-72">
            <Search :size="15" class="pointer-events-none absolute top-1/2 left-3 -translate-y-1/2 text-slate-400" />
            <input
              v-model="searchQuery"
              type="text"
              placeholder="Search PR No., APP, unit, or ALOBS..."
              class="drmc-input bg-white py-2 pl-9 text-sm"
            />
          </div>
        </div>

        <div v-if="isLoading" class="py-12 text-center text-sm text-slate-500">
          Loading Purchase Requests...
        </div>
        <div v-else-if="filteredRecords.length === 0" class="py-12 text-center text-sm text-slate-500">
          No Purchase Requests found.
        </div>
        <div v-else class="overflow-x-auto">
          <table class="w-full text-left text-sm">
            <thead class="border-b border-slate-200 bg-slate-50/80 text-[11px] font-semibold uppercase tracking-wider text-slate-500">
              <tr>
                <th class="px-5 py-3">PR No. &amp; APP</th>
                <th class="px-5 py-3">Unit &amp; Purpose</th>
                <th class="px-5 py-3">ALOBS No.</th>
                <th class="px-5 py-3 text-right">Estimated Cost</th>
                <th class="px-5 py-3">Status</th>
                <th class="px-5 py-3 text-right">Action</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              <tr
                v-for="row in filteredRecords"
                :key="row.purchaseRequestId"
                class="cursor-pointer transition hover:bg-slate-50/70"
                @click="openDetail(row.purchaseRequestId)"
              >
                <td class="px-5 py-3.5">
                  <p class="font-bold text-slate-900">{{ row.prNumber }}</p>
                  <p class="text-xs text-slate-500">{{ row.appReference }} · FY {{ row.planningYear }}</p>
                </td>
                <td class="px-5 py-3.5">
                  <p class="font-semibold text-slate-800">
                    {{ row.sectionName ? `${row.departmentName} — ${row.sectionName}` : row.departmentName }}
                  </p>
                  <p class="max-w-xs truncate text-xs text-slate-500">{{ row.purpose }}</p>
                </td>
                <td class="px-5 py-3.5 text-xs font-medium text-slate-700">
                  {{ row.alobsNumber || '—' }}
                </td>
                <td class="px-5 py-3.5 text-right font-bold text-slate-900 tabular-nums">
                  {{ formatPHP(row.totalEstimatedCost) }}
                  <span class="block text-[11px] font-normal text-slate-500">{{ row.itemCount }} item(s)</span>
                </td>
                <td class="px-5 py-3.5">
                  <span class="inline-flex rounded-full px-2.5 py-0.5 text-xs font-semibold" :class="getPRStatusBadge(row.status)">
                    {{ row.status }}
                  </span>
                </td>
                <td class="px-5 py-3.5 text-right">
                  <button
                    type="button"
                    class="drmc-btn-secondary px-3 py-1.5 text-xs"
                    @click.stop="openDetail(row.purchaseRequestId)"
                  >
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
        <button
          type="button"
          class="inline-flex items-center gap-1.5 text-xs font-semibold text-slate-500 hover:text-brand-700"
          @click="backToList"
        >
          <ArrowLeft :size="15" />
          Back to Purchase Requests
        </button>

        <div class="flex flex-wrap items-center gap-2">
          <button type="button" class="drmc-btn-secondary px-3.5 py-2 text-xs" @click="printPR">
            <Printer :size="15" />
            Print DRMC PR Form
          </button>
          <button type="button" class="drmc-btn-secondary px-3.5 py-2 text-xs" :disabled="isLoading" @click="loadData">
            <RefreshCw :size="14" :class="{ 'animate-spin': isLoading }" />
            Refresh
          </button>
        </div>
      </div>

      <div v-if="errorMessage" class="print:hidden rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm font-medium text-red-700">
        {{ errorMessage }}
      </div>
      <div v-if="successMessage" class="print:hidden rounded-xl border border-brand-200 bg-brand-50 px-4 py-3 text-sm font-medium text-brand-800">
        {{ successMessage }}
      </div>

      <div v-if="isLoading" class="drmc-card p-12 text-center text-sm text-slate-500">
        Loading Purchase Request...
      </div>

      <template v-else-if="detail">
        <!-- Workflow Stepper (Screen Only) -->
        <div class="print:hidden drmc-card space-y-4 p-5">
          <div class="flex flex-wrap items-start justify-between gap-3">
            <div>
              <div class="flex flex-wrap items-center gap-2">
                <h1 class="text-xl font-bold text-slate-900">{{ detail.prNumber }}</h1>
                <span class="rounded-full px-2.5 py-0.5 text-xs font-semibold" :class="getPRStatusBadge(detail.status)">
                  {{ detail.status }}
                </span>
                <span
                  v-if="detail.appType === 'Indicative'"
                  class="rounded-full bg-amber-100 px-2.5 py-0.5 text-xs font-semibold text-amber-900"
                >
                  EPA · Indicative APP (Short of Award)
                </span>
                <RouterLink
                  v-if="detail.linkedProjectId && detail.linkedProjectCode"
                  :to="{ name: 'procurement-project-detail', params: { id: detail.linkedProjectId } }"
                  class="inline-flex items-center gap-1 rounded-full bg-indigo-50 px-2.5 py-0.5 text-xs font-semibold text-indigo-700 hover:bg-indigo-100"
                >
                  <FolderKanban :size="12" />
                  Linked Project: {{ detail.linkedProjectCode }}
                </RouterLink>
              </div>
              <p class="mt-1 text-xs text-slate-500">
                Linked Approved APP: <strong class="text-slate-800">{{ detail.appReference }}</strong> ({{ detail.appType }} · FY {{ detail.planningYear }}) ·
                {{ detail.departmentName }}<span v-if="detail.sectionName"> — {{ detail.sectionName }}</span>
              </p>
            </div>

            <div class="text-right">
              <p class="text-[11px] font-semibold uppercase tracking-wider text-slate-500">Total Estimated Cost</p>
              <p class="text-xl font-extrabold text-brand-700 tabular-nums">{{ formatPHP(detail.totalEstimatedCost) }}</p>
            </div>
          </div>

          <div
            v-if="detail.returnReason"
            class="flex items-start gap-2 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-xs font-medium text-rose-800"
          >
            <AlertCircle :size="15" class="mt-0.5 shrink-0" />
            <div>
              <strong>Remarks / Return Reason:</strong> {{ detail.returnReason }}
            </div>
          </div>

          <!-- Package-Tracker Progress Bar -->
          <WorkflowProgressStepper
            :steps="prTracker.steps"
            :current-holder-title="prTracker.title"
            :current-holder-hint="prTracker.hint"
            :banner-tone="prTracker.tone"
          />

          <div
            v-if="detail.appType === 'Indicative'"
            class="flex items-start gap-2 rounded-xl border border-amber-200 bg-amber-50 px-4 py-3 text-xs text-amber-950"
          >
            <AlertCircle :size="15" class="mt-0.5 shrink-0 text-amber-700" />
            <div>
              <strong>Early Procurement Activity (EPA — Indicative APP):</strong>
              Under RA 12009 / GPPB rules, procurement may proceed <em>short of award</em> pending GAA / Final APP approval.
            </div>
          </div>

          <!-- Role-Based Action Bar -->
          <div class="flex flex-wrap items-center justify-end gap-2 border-t border-slate-200/80 pt-4">
            <button
              v-if="canCreatePR && (detail.status === 'Draft' || detail.status === 'Returned by Unit Head' || detail.status === 'Returned by Budget')"
              type="button"
              :disabled="isActing"
              class="drmc-btn-secondary px-4 py-2 text-xs sm:text-sm"
              @click="openEditPRModal"
            >
              <Pencil :size="15" />
              Edit PR Details
            </button>

            <button
              v-if="canCreatePR && (detail.status === 'Draft' || detail.status === 'Returned by Unit Head' || detail.status === 'Returned by Budget')"
              type="button"
              :disabled="isActing"
              class="drmc-btn-primary px-4 py-2 text-xs sm:text-sm"
              @click="
                requestSimpleAction(
                  'Submit Purchase Request',
                  isUnitHead
                    ? `Submit ${detail.prNumber} (${formatPHP(detail.totalEstimatedCost)}) directly for Budget / ALOBS Certification (recording you as Unit Head)?`
                    : `Submit ${detail.prNumber} (${formatPHP(detail.totalEstimatedCost)}) for Unit Head approval?`,
                  'Confirm & Submit',
                  () => purchaseRequestApiService.submit(detail!.purchaseRequestId),
                  isUnitHead
                    ? `${detail.prNumber} endorsed by Unit Head and forwarded for ALOBS certification.`
                    : `${detail.prNumber} submitted for Unit Head approval.`,
                )
              "
            >
              <Send :size="15" />
              {{ isUnitHead ? 'Submit Directly for ALOBS' : 'Submit for Unit Head Approval' }}
            </button>

            <RouterLink
              v-if="detail.status === 'Approved' && !detail.linkedProjectId && canCreateProject"
              :to="{ name: 'procurement-projects' }"
              class="drmc-btn-primary px-4 py-2 text-xs sm:text-sm"
            >
              <FolderKanban :size="15" />
              Convert to Procurement Project
            </RouterLink>

            <template v-if="canUnitHeadAct && detail.status === 'For Unit Head Approval'">
              <button
                type="button"
                :disabled="isActing"
                class="drmc-btn-secondary px-4 py-2 text-xs text-rose-700 sm:text-sm"
                @click="openReasonModal('unit-head-return')"
              >
                <RotateCcw :size="15" />
                Return to End-User
              </button>
              <button
                type="button"
                :disabled="isActing"
                class="drmc-btn-primary px-4 py-2 text-xs sm:text-sm"
                @click="
                  requestSimpleAction(
                    'Approve Purchase Request (Unit Head)',
                    `Endorse ${detail.prNumber} (${formatPHP(detail.totalEstimatedCost)}) to Budget / PBDC for ALOBS fund certification?`,
                    'Confirm & Approve',
                    () => purchaseRequestApiService.approveByUnitHead(detail!.purchaseRequestId),
                    `${detail.prNumber} approved by Unit Head and forwarded for ALOBS certification.`,
                  )
                "
              >
                <CheckCircle2 :size="15" />
                Approve (Unit Head)
              </button>
            </template>

            <template v-if="canCertifyALOBS && detail.status === 'For ALOBS Certification'">
              <button
                type="button"
                :disabled="isActing"
                class="drmc-btn-secondary px-4 py-2 text-xs text-rose-700 sm:text-sm"
                @click="openReasonModal('budget-return')"
              >
                <RotateCcw :size="15" />
                Return (Budget)
              </button>
              <button
                type="button"
                :disabled="isActing"
                class="drmc-btn-primary px-4 py-2 text-xs sm:text-sm"
                @click="openALOBSModal"
              >
                <ShieldCheck :size="15" />
                Certify ALOBS / Funds
              </button>
            </template>

            <button
              v-if="canHopeApprove && detail.status === 'ALOBS Certified'"
              type="button"
              :disabled="isActing"
              class="drmc-btn-primary px-4 py-2 text-xs sm:text-sm"
              @click="
                requestSimpleAction(
                  'Approve Purchase Request (HoPE / MCC II)',
                  `Give final approval to ${detail.prNumber} (ALOBS: ${detail.alobsNumber}, ${formatPHP(detail.totalEstimatedCost)})?`,
                  'Confirm Final Approval',
                  () => purchaseRequestApiService.approveByHope(detail!.purchaseRequestId),
                  `${detail.prNumber} is now Approved and ready for Procurement execution.`,
                )
              "
            >
              <CheckCircle2 :size="15" />
              Approve Purchase Request (HoPE)
            </button>

            <button
              v-if="canCreatePR && detail.status !== 'Approved' && detail.status !== 'Cancelled'"
              type="button"
              :disabled="isActing"
              class="drmc-btn-secondary px-3.5 py-2 text-xs text-slate-600"
              @click="openReasonModal('cancel')"
            >
              <XCircle :size="14" />
              Cancel PR
            </button>
          </div>
        </div>

        <!-- OFFICIAL DRMC PURCHASE REQUEST FORM (Screen + Print) -->
        <div class="drmc-card space-y-5 bg-white p-6 print:border-0 print:p-0 print:shadow-none">
          <div class="border-b border-slate-300 pb-4 text-center">
            <p class="text-xs font-semibold uppercase tracking-wider text-slate-600">
              Republic of the Philippines · Department of Health
            </p>
            <h2 class="text-lg font-extrabold uppercase tracking-wide text-slate-900">
              Davao Regional Medical Center
            </h2>
            <p class="mt-1 text-base font-bold uppercase tracking-widest text-brand-800">
              Purchase Request
            </p>
          </div>

          <div class="grid grid-cols-1 gap-4 rounded-xl border border-slate-200 bg-slate-50/50 p-4 text-xs sm:grid-cols-2">
            <div class="space-y-1.5">
              <p><span class="font-semibold text-slate-500">Department:</span> <strong class="text-slate-900">{{ detail.departmentName }}</strong></p>
              <p><span class="font-semibold text-slate-500">Section:</span> <strong class="text-slate-900">{{ detail.sectionName || '—' }}</strong></p>
              <p><span class="font-semibold text-slate-500">Linked Approved APP:</span> <strong class="text-slate-900">{{ detail.appReference }} (FY {{ detail.planningYear }})</strong></p>
            </div>
            <div class="space-y-1.5">
              <p><span class="font-semibold text-slate-500">PR No.:</span> <strong class="text-slate-900">{{ detail.prNumber }}</strong> · <span class="text-slate-600">{{ formatDatePH(detail.requestedAt) }}</span></p>
              <p>
                <span class="font-semibold text-slate-500">ALOBS No.:</span>
                <strong class="text-slate-900">{{ detail.alobsNumber || 'Pending Certification' }}</strong>
                <span v-if="detail.alobsDate" class="text-slate-600"> · {{ formatDatePH(detail.alobsDate) }}</span>
              </p>
              <p><span class="font-semibold text-slate-500">Source of Funds:</span> <strong class="text-slate-900">{{ detail.fundSource || '—' }}</strong></p>
            </div>
          </div>

          <!-- PR Line Items Table -->
          <div class="overflow-x-auto rounded-xl border border-slate-200">
            <table class="w-full text-left text-xs">
              <thead class="border-b border-slate-200 bg-slate-50 text-[11px] font-bold uppercase tracking-wider text-slate-600">
                <tr>
                  <th class="px-3.5 py-2.5">Stock No.</th>
                  <th class="px-3.5 py-2.5">Unit</th>
                  <th class="px-3.5 py-2.5">Item Description</th>
                  <th class="px-3.5 py-2.5 text-right">Qty</th>
                  <th class="px-3.5 py-2.5 text-right">Est. Unit Cost</th>
                  <th class="px-3.5 py-2.5 text-right">Est. Total Cost</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-slate-100">
                <tr v-for="item in detail.items" :key="item.purchaseRequestItemId">
                  <td class="px-3.5 py-2.5 font-mono text-slate-600">{{ item.stockNo || '—' }}</td>
                  <td class="px-3.5 py-2.5 text-slate-700">{{ item.unit }}</td>
                  <td class="px-3.5 py-2.5">
                    <p class="font-semibold text-slate-900">{{ item.itemDescription }}</p>
                    <p v-if="item.modeOfProcurement" class="text-[11px] text-slate-500">
                      Mode: {{ item.modeOfProcurement }}
                    </p>
                  </td>
                  <td class="px-3.5 py-2.5 text-right font-semibold tabular-nums">{{ item.quantity }}</td>
                  <td class="px-3.5 py-2.5 text-right tabular-nums">{{ formatPHP(item.estimatedUnitCost) }}</td>
                  <td class="px-3.5 py-2.5 text-right font-bold text-slate-900 tabular-nums">{{ formatPHP(item.estimatedTotalCost) }}</td>
                </tr>
              </tbody>
              <tfoot class="border-t border-slate-300 bg-slate-50 font-bold">
                <tr>
                  <td colspan="5" class="px-3.5 py-3 text-right uppercase text-slate-700">Total Estimated Cost</td>
                  <td class="px-3.5 py-3 text-right text-sm text-brand-800 tabular-nums">{{ formatPHP(detail.totalEstimatedCost) }}</td>
                </tr>
              </tfoot>
            </table>
          </div>

          <!-- Purpose & Signatories -->
          <div class="rounded-xl border border-slate-200 p-4 text-xs">
            <span class="font-bold uppercase tracking-wider text-slate-500">Purpose / Remarks:</span>
            <p class="mt-1 text-sm text-slate-800">{{ detail.purpose }}</p>
            <p v-if="detail.alobsRemarks" class="mt-2 text-xs text-slate-600">
              <strong>Budget / ALOBS Remarks:</strong> {{ detail.alobsRemarks }}
            </p>
          </div>

          <div class="grid grid-cols-1 gap-4 pt-2 text-xs sm:grid-cols-3">
            <div class="rounded-xl border border-slate-200 p-4">
              <p class="font-semibold uppercase tracking-wider text-slate-500">Requested By</p>
              <p class="mt-3 text-sm font-bold text-slate-900">{{ detail.requestedByName }}</p>
              <p class="text-slate-500">{{ detail.requestedByPosition || 'End-User' }}</p>
              <p v-if="detail.unitHeadApprovedByName" class="mt-2 border-t border-slate-100 pt-2 text-[11px] text-emerald-700">
                Unit Head: {{ detail.unitHeadApprovedByName }} ({{ detail.unitHeadApprovedAt ? formatDatePH(detail.unitHeadApprovedAt) : '' }})
              </p>
            </div>

            <div class="rounded-xl border border-slate-200 p-4">
              <p class="font-semibold uppercase tracking-wider text-slate-500">Funds Available (ALOBS)</p>
              <p class="mt-3 text-sm font-bold text-slate-900">{{ detail.alobsCertifiedByName || 'Pending Certification' }}</p>
              <p class="text-slate-500">{{ detail.alobsCertifiedByPosition || 'Budget / PBDC' }}</p>
              <p v-if="detail.alobsCertifiedAt" class="mt-1 text-[11px] text-emerald-700">
                Certified {{ formatDatePH(detail.alobsCertifiedAt) }}
              </p>
            </div>

            <div class="rounded-xl border border-slate-200 p-4">
              <p class="font-semibold uppercase tracking-wider text-slate-500">Approved By</p>
              <p class="mt-3 text-sm font-bold text-slate-900">
                {{ detail.approvedByName || 'Pending HoPE Approval' }}
              </p>
              <p class="text-slate-500">{{ detail.approvedByPosition || 'Medical Center Chief II' }}</p>
              <p v-if="detail.approvedAt" class="mt-1 text-[11px] text-emerald-700">
                Approved {{ formatDatePH(detail.approvedAt) }}
              </p>
            </div>
          </div>
        </div>
      </template>
    </template>

    <!-- Create PR Modal -->
    <CreatePurchaseRequestModal
      :open="showCreateModal"
      @close="showCreateModal = false"
      @created="handlePRCreated"
    />

    <!-- Edit PR Modal (Draft / Returned) -->
    <div
      v-if="showEditPRModal"
      class="print:hidden fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs"
      @click.self="showEditPRModal = false"
    >
      <div class="flex max-h-[90vh] w-full max-w-2xl flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-2xl">
        <div class="flex items-center justify-between border-b border-slate-200 px-6 py-4">
          <div>
            <h3 class="text-lg font-bold text-slate-900">Edit Purchase Request</h3>
            <p class="text-xs text-slate-500">Update the Purpose or adjust item quantities within the Approved APP balance.</p>
          </div>
          <button type="button" class="rounded-lg p-1 text-slate-400 hover:bg-slate-100" @click="showEditPRModal = false">
            <X :size="18" />
          </button>
        </div>

        <div class="flex-1 space-y-4 overflow-y-auto p-6 text-sm">
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Purpose / Remarks <span class="text-red-500">*</span></label>
            <textarea v-model="editPurpose" rows="2" maxlength="1000" class="drmc-input text-sm" />
          </div>

          <div class="space-y-2">
            <div class="flex items-center justify-between">
              <label class="text-xs font-semibold text-slate-700">Requested Items</label>
              <span v-if="isLoadingEditBalances" class="text-[11px] text-slate-400">Checking APP balances...</span>
            </div>

            <div
              v-for="row in editItems"
              :key="row.appItemId"
              class="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-slate-200 p-3"
            >
              <div class="min-w-0 flex-1">
                <p class="font-semibold text-slate-900">{{ row.itemDescription }}</p>
                <p class="text-[11px] text-slate-500">
                  {{ formatPHP(row.estimatedUnitCost) }} / {{ row.unit }} · Max available in APP: <strong>{{ row.maxAllowed }} {{ row.unit }}</strong>
                </p>
              </div>
              <div class="flex items-center gap-2">
                <input
                  v-model.number="row.quantity"
                  type="number"
                  min="0"
                  :max="row.maxAllowed"
                  step="1"
                  class="drmc-input w-24 text-right text-sm font-semibold tabular-nums"
                />
                <span class="text-xs text-slate-500">{{ row.unit }}</span>
              </div>
            </div>
            <p class="text-[11px] text-slate-500">Set an item's quantity to 0 to remove it from this Purchase Request.</p>
          </div>
        </div>

        <div class="flex justify-end gap-2 border-t border-slate-200 bg-slate-50 px-6 py-4">
          <button type="button" class="drmc-btn-secondary" @click="showEditPRModal = false">Cancel</button>
          <button type="button" class="drmc-btn-primary" @click="requestSaveEditPR">Save Changes</button>
        </div>
      </div>
    </div>

    <!-- ALOBS Certification Modal -->
    <div
      v-if="showALOBSModal"
      class="print:hidden fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs"
      @click.self="showALOBSModal = false"
    >
      <div class="w-full max-w-md space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <div class="flex items-center justify-between">
          <h3 class="text-lg font-bold text-slate-900">Certify ALOBS / Fund Availability</h3>
          <button type="button" class="rounded-lg p-1 text-slate-400 hover:bg-slate-100" @click="showALOBSModal = false">
            <X :size="18" />
          </button>
        </div>

        <div class="space-y-3">
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">ALOBS Number <span class="text-red-500">*</span></label>
            <input v-model="alobsNumber" type="text" maxlength="100" placeholder="e.g., ALOBS-2027-0001" class="drmc-input text-sm" />
            <p class="mt-1 text-[11px] text-slate-500">
              Auto-suggested next control number. You may edit it to match Budget / FMO's official ALOBS or ORS number.
            </p>
          </div>
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">ALOBS Date <span class="text-red-500">*</span></label>
            <input v-model="alobsDate" type="date" class="drmc-input text-sm" />
          </div>
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Source of Funds <span class="text-red-500">*</span></label>
            <select v-model="alobsFundSource" class="drmc-input bg-white text-sm">
              <option v-for="fund in fundSources" :key="fund" :value="fund">{{ fund }}</option>
            </select>
          </div>
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Remarks (Optional)</label>
            <textarea v-model="alobsRemarks" rows="2" maxlength="1000" class="drmc-input text-sm" />
          </div>
        </div>

        <div class="flex justify-end gap-2 pt-2">
          <button type="button" class="drmc-btn-secondary" @click="showALOBSModal = false">Cancel</button>
          <button type="button" class="drmc-btn-primary" @click="requestCertifyALOBS">Continue to Confirm</button>
        </div>
      </div>
    </div>

    <!-- Return / Cancel Reason Modal -->
    <div
      v-if="reasonModal"
      class="print:hidden fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs"
      @click.self="reasonModal = null"
    >
      <div class="w-full max-w-md space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <h3 class="text-lg font-bold text-slate-900">{{ reasonModal.title }}</h3>
        <p class="text-xs text-slate-600">{{ reasonModal.description }}</p>
        <textarea
          v-model="reasonInput"
          rows="3"
          maxlength="1000"
          placeholder="Enter reason..."
          class="drmc-input text-sm"
        />
        <div class="flex justify-end gap-2">
          <button type="button" class="drmc-btn-secondary" @click="reasonModal = null">Cancel</button>
          <button type="button" class="drmc-btn-primary" :disabled="isActing" @click="submitReasonModal">
            {{ reasonModal.confirmLabel }}
          </button>
        </div>
      </div>
    </div>

    <!-- Confirmation Modal -->
    <PPMPConfirmModal
      :open="pendingConfirm !== null"
      :title="pendingConfirm?.title ?? ''"
      :description="pendingConfirm?.description ?? ''"
      :confirm-label="isActing ? 'Processing...' : (pendingConfirm?.confirmLabel ?? 'Confirm')"
      :busy="isActing"
      @cancel="pendingConfirm = null"
      @confirm="executeConfirmedAction"
    />
  </div>
</template>
