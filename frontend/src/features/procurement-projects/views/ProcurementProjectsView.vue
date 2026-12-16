<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import {
  AlertTriangle,
  ArrowLeft,
  CheckCircle2,
  ClipboardCheck,
  FolderKanban,
  Gavel,
  Plus,
  Printer,
  RefreshCw,
  RotateCcw,
  Search,
  ShieldAlert,
  X,
  XCircle,
} from '@lucide/vue'

import { useAuthStore } from '@/stores/auth'
import { useProcurementProjectApprovalsStore } from '@/stores/procurement-project-approvals'
import PPMPConfirmModal from '@/features/ppmp-app/components/PPMPConfirmModal.vue'
import CreateProcurementProjectModal from '../components/CreateProcurementProjectModal.vue'
import { procurementProjectApiService } from '../services/procurementProjectApiService'
import type {
  ProcurementProjectDetail,
  ProcurementProjectListRecord,
  ProcurementProjectStatus,
} from '../models/procurement-project.types'
import { formatDatePH, formatPHP } from '@/shared/utilities/ppmpUiHelpers'

const route = useRoute()
const router = useRouter()
const authStore = useAuthStore()
const projectApprovals = useProcurementProjectApprovalsStore()

const isLoading = ref(false)
const isActing = ref(false)
const errorMessage = ref('')
const successMessage = ref('')

const records = ref<ProcurementProjectListRecord[]>([])
const detail = ref<ProcurementProjectDetail | null>(null)
const statusFilter = ref<string>('ALL')
const trackFilter = ref<string>('ALL')
const searchQuery = ref('')

const showCreateModal = ref(false)

// Pre-Procurement Conference modal
const showPreProcModal = ref(false)
const preProcDate = ref('')
const preProcVenue = ref('')
const preProcAttendees = ref('')
const preProcSpecsConfirmed = ref(false)
const preProcABCVerified = ref(false)
const preProcBiddingDocsReady = ref(false)
const preProcScheduleConfirmed = ref(false)
const preProcNotes = ref('')
const preProcOutcome = ref<'Proceed' | 'NeedsRevision'>('Proceed')

// Failed Bidding modal
const showFailedModal = ref(false)
const failedDate = ref('')
const failedReason = ref('')

// Mandatory Review modal
const showMandatoryReviewModal = ref(false)
const reviewDate = ref('')
const reviewFindings = ref('')
const reviewAction = ref<'RebidSameTerms' | 'ReviseSpecsOrABC' | 'ShiftToNegotiatedTwoFailed'>(
  'ShiftToNegotiatedTwoFailed',
)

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

const canCreate = computed(() =>
  authStore.hasAnyRole([
    'Procurement Staff',
    'Bids and Awards Committee Secretariat',
    'System Administrator',
  ]),
)

const canBacAct = computed(() =>
  authStore.hasAnyRole([
    'Procurement Staff',
    'Bids and Awards Committee Secretariat',
    'Bids and Awards Committee Chairperson',
    'BAC',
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
      r.projectCode.toLowerCase().includes(q) ||
      r.projectTitle.toLowerCase().includes(q) ||
      r.modeOfProcurement.toLowerCase().includes(q) ||
      r.linkedPRNumbers.some(n => n.toLowerCase().includes(q))
    return matchesStatus && matchesTrack && matchesQuery
  })
})

const summaryCounts = computed(() => ({
  total: records.value.length,
  forPreProc: records.value.filter(r => r.status === 'For Pre-Procurement').length,
  mandatoryReview: records.value.filter(r => r.status === 'Mandatory Review').length,
  needsRevision: records.value.filter(
    r => r.status === 'Needs Revision' || r.status === 'Bidding Failed',
  ).length,
  readyForExecution: records.value.filter(r => r.status === 'Ready for Execution').length,
}))

function getStatusBadge(status: ProcurementProjectStatus): string {
  switch (status) {
    case 'Ready for Execution':
      return 'bg-emerald-50 text-emerald-800 ring-1 ring-inset ring-emerald-600/20'
    case 'For Pre-Procurement':
      return 'bg-amber-50 text-amber-800 ring-1 ring-inset ring-amber-600/20'
    case 'Mandatory Review':
      return 'bg-rose-50 text-rose-800 ring-1 ring-inset ring-rose-600/20'
    case 'Bidding Failed':
    case 'Needs Revision':
      return 'bg-orange-50 text-orange-800 ring-1 ring-inset ring-orange-600/20'
    default:
      return 'bg-slate-100 text-slate-600 ring-1 ring-inset ring-slate-300'
  }
}

async function loadData(): Promise<void> {
  isLoading.value = true
  errorMessage.value = ''
  try {
    if (isDetailView.value && detailId.value) {
      detail.value = await procurementProjectApiService.getById(detailId.value)
    } else {
      detail.value = null
      records.value = await procurementProjectApiService.getAll()
    }
  } catch (err) {
    errorMessage.value =
      err instanceof Error ? err.message : 'Unable to load Procurement Projects.'
  } finally {
    isLoading.value = false
  }
}

function openDetail(id: number): void {
  void router.push({ name: 'procurement-project-detail', params: { id } })
}

function backToList(): void {
  void router.push({ name: 'procurement-projects' })
}

function handleProjectCreated(created: ProcurementProjectDetail): void {
  showCreateModal.value = false
  successMessage.value = `Project ${created.projectCode} created successfully.`
  void projectApprovals.refresh()
  void router.push({
    name: 'procurement-project-detail',
    params: { id: created.procurementProjectId },
  })
}

function requestAction(
  title: string,
  description: string,
  confirmLabel: string,
  action: () => Promise<ProcurementProjectDetail>,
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
        void projectApprovals.refresh()
      } catch (err) {
        errorMessage.value = err instanceof Error ? err.message : 'Action failed.'
      } finally {
        isActing.value = false
      }
    },
  }
}

function openPreProcModal(): void {
  const d = detail.value
  preProcDate.value = d?.preProcConferenceDate
    ? d.preProcConferenceDate.slice(0, 10)
    : new Date().toISOString().slice(0, 10)
  preProcVenue.value = d?.preProcVenue ?? 'BAC Conference Room, DRMC'
  preProcAttendees.value = d?.preProcAttendees ?? ''
  preProcSpecsConfirmed.value = d?.preProcSpecsConfirmed ?? false
  preProcABCVerified.value = d?.preProcABCVerified ?? false
  preProcBiddingDocsReady.value = d?.preProcBiddingDocsReady ?? false
  preProcScheduleConfirmed.value = d?.preProcScheduleConfirmed ?? false
  preProcNotes.value = d?.preProcNotes ?? ''
  preProcOutcome.value = 'Proceed'
  showPreProcModal.value = true
}

function requestSavePreProc(): void {
  if (!detail.value) return
  if (!preProcDate.value || !preProcAttendees.value.trim()) {
    errorMessage.value = 'Conference Date and Attendees are required.'
    return
  }
  if (
    preProcOutcome.value === 'Proceed' &&
    (!preProcSpecsConfirmed.value ||
      !preProcABCVerified.value ||
      !preProcBiddingDocsReady.value ||
      !preProcScheduleConfirmed.value)
  ) {
    errorMessage.value =
      'All four readiness checkboxes must be confirmed before proceeding to execution.'
    return
  }

  const id = detail.value.procurementProjectId
  const code = detail.value.projectCode
  showPreProcModal.value = false
  requestAction(
    'Confirm Pre-Procurement Conference Record',
    preProcOutcome.value === 'Proceed'
      ? `Clear ${code} for execution (${detail.value.executionTrack})?`
      : `Mark ${code} as Needs Revision so specs/ABC/APP can be updated?`,
    preProcOutcome.value === 'Proceed' ? 'Confirm & Ready for Execution' : 'Confirm Needs Revision',
    () =>
      procurementProjectApiService.recordPreProcurement(id, {
        conferenceDate: `${preProcDate.value}T00:00:00Z`,
        venue: preProcVenue.value.trim() || null,
        attendees: preProcAttendees.value.trim(),
        specsConfirmed: preProcSpecsConfirmed.value,
        abcVerified: preProcABCVerified.value,
        biddingDocsReady: preProcBiddingDocsReady.value,
        scheduleConfirmed: preProcScheduleConfirmed.value,
        notes: preProcNotes.value.trim() || null,
        outcome: preProcOutcome.value,
      }),
    preProcOutcome.value === 'Proceed'
      ? `${code} cleared Pre-Procurement and is now Ready for Execution.`
      : `${code} flagged as Needs Revision.`,
  )
}

function openFailedModal(): void {
  failedDate.value = new Date().toISOString().slice(0, 10)
  failedReason.value = ''
  showFailedModal.value = true
}

function requestRecordFailedBidding(): void {
  if (!detail.value) return
  if (!failedDate.value || !failedReason.value.trim()) {
    errorMessage.value = 'Failed Bidding Date and Reason are required.'
    return
  }
  const id = detail.value.procurementProjectId
  const code = detail.value.projectCode
  const nextCount = detail.value.failedBiddingCount + 1
  showFailedModal.value = false
  requestAction(
    `Confirm Failed Bidding #${nextCount}`,
    nextCount >= 2
      ? `Recording failure #${nextCount} for ${code} will automatically trigger an RA 12009 Mandatory Review.`
      : `Record 1st Failed Bidding for ${code}? BAC can proceed to Re-bidding afterward.`,
    'Confirm Failed Bidding',
    () =>
      procurementProjectApiService.recordFailedBidding(id, {
        failedDate: `${failedDate.value}T00:00:00Z`,
        reason: failedReason.value.trim(),
      }),
    nextCount >= 2
      ? `${code} reached ${nextCount} failed biddings and now requires RA 12009 Mandatory Review.`
      : `1st failed bidding recorded for ${code}.`,
    'danger',
  )
}

function openMandatoryReviewModal(): void {
  reviewDate.value = new Date().toISOString().slice(0, 10)
  reviewFindings.value = ''
  reviewAction.value = 'ShiftToNegotiatedTwoFailed'
  showMandatoryReviewModal.value = true
}

function requestCompleteMandatoryReview(): void {
  if (!detail.value) return
  if (!reviewDate.value || !reviewFindings.value.trim()) {
    errorMessage.value = 'Review Date and Mandatory Review Findings are required.'
    return
  }
  const id = detail.value.procurementProjectId
  const code = detail.value.projectCode
  const actionLabel =
    reviewAction.value === 'ShiftToNegotiatedTwoFailed'
      ? 'shift mode to Negotiated Procurement (Two Failed Biddings) and move to Ready for Execution'
      : reviewAction.value === 'ReviseSpecsOrABC'
        ? 'mark project as Needs Revision (update specs/ABC/APP)'
        : 're-bid under the same terms'

  showMandatoryReviewModal.value = false
  requestAction(
    'Confirm RA 12009 Mandatory Review Decision',
    `Complete Mandatory Review for ${code} and ${actionLabel}?`,
    'Confirm Review Decision',
    () =>
      procurementProjectApiService.completeMandatoryReview(id, {
        reviewDate: `${reviewDate.value}T00:00:00Z`,
        findings: reviewFindings.value.trim(),
        action: reviewAction.value,
      }),
    `Mandatory Review completed for ${code}.`,
  )
}

async function executeConfirmedAction(): Promise<void> {
  if (!pendingConfirm.value) return
  const action = pendingConfirm.value
  pendingConfirm.value = null
  await action.run()
}

function printSummary(): void {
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
            <FolderKanban :size="24" />
          </div>
          <div>
            <h1 class="text-2xl font-bold tracking-tight text-slate-900">
              Procurement Projects &amp; Pre-Procurement
            </h1>
            <p class="mt-0.5 text-sm text-slate-500">
              Convert HoPE-Approved Purchase Requests into tracked Procurement Projects, conduct RA 12009 Pre-Procurement Conferences, and manage Failed-Bidding Mandatory Reviews.
            </p>
          </div>
        </div>

        <div class="flex items-center gap-2.5">
          <button type="button" class="drmc-btn-secondary" :disabled="isLoading" @click="loadData">
            <RefreshCw :size="16" :class="{ 'animate-spin': isLoading }" />
            Refresh
          </button>
          <button
            v-if="canCreate"
            type="button"
            class="drmc-btn-primary"
            @click="showCreateModal = true"
          >
            <Plus :size="16" />
            New Project from Approved PR
          </button>
        </div>
      </div>

      <!-- 3-Step Plain-English Guide -->
      <div class="grid grid-cols-1 gap-3 rounded-2xl border border-brand-200/80 bg-brand-50/40 p-4 sm:grid-cols-3">
        <div class="flex items-start gap-3">
          <span class="flex h-6 w-6 shrink-0 items-center justify-center rounded-full bg-brand-700 text-xs font-bold text-white">1</span>
          <div class="text-xs">
            <p class="font-bold text-slate-900">Link Approved PR(s)</p>
            <p class="mt-0.5 text-slate-600">Select HoPE-Approved PRs (with ALOBS). The system checks RA 12009 Pre-Procurement thresholds automatically.</p>
          </div>
        </div>
        <div class="flex items-start gap-3">
          <span class="flex h-6 w-6 shrink-0 items-center justify-center rounded-full bg-brand-700 text-xs font-bold text-white">2</span>
          <div class="text-xs">
            <p class="font-bold text-slate-900">Pre-Procurement Conference</p>
            <p class="mt-0.5 text-slate-600">BAC confirms Technical Specs, ABC/ALOBS, Bidding Docs, and Schedule before posting.</p>
          </div>
        </div>
        <div class="flex items-start gap-3">
          <span class="flex h-6 w-6 shrink-0 items-center justify-center rounded-full bg-brand-700 text-xs font-bold text-white">3</span>
          <div class="text-xs">
            <p class="font-bold text-slate-900">Ready for Execution (or Mandatory Review)</p>
            <p class="mt-0.5 text-slate-600">Routes into Competitive Bidding or Alternative Mode; 2nd failed bidding triggers Mandatory Review.</p>
          </div>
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
          <p class="text-[11px] font-semibold uppercase tracking-wider text-slate-500">Total Projects</p>
          <p class="mt-1 text-2xl font-bold text-slate-900 tabular-nums">{{ summaryCounts.total }}</p>
        </div>
        <div class="drmc-card p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wider text-amber-700">For Pre-Procurement</p>
          <p class="mt-1 text-2xl font-bold text-amber-700 tabular-nums">{{ summaryCounts.forPreProc }}</p>
        </div>
        <div class="drmc-card p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wider text-rose-700">Mandatory Review</p>
          <p class="mt-1 text-2xl font-bold text-rose-700 tabular-nums">{{ summaryCounts.mandatoryReview }}</p>
        </div>
        <div class="drmc-card p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wider text-orange-700">Revision / Failed</p>
          <p class="mt-1 text-2xl font-bold text-orange-700 tabular-nums">{{ summaryCounts.needsRevision }}</p>
        </div>
        <div class="drmc-card p-4">
          <p class="text-[11px] font-semibold uppercase tracking-wider text-emerald-700">Ready for Execution</p>
          <p class="mt-1 text-2xl font-bold text-emerald-700 tabular-nums">{{ summaryCounts.readyForExecution }}</p>
        </div>
      </div>

      <!-- Filters & Table -->
      <div class="drmc-card overflow-hidden">
        <div class="flex flex-wrap items-center gap-3 border-b border-slate-200 bg-slate-50/70 px-5 py-3.5">
          <div class="relative min-w-[220px] flex-1">
            <Search :size="16" class="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-slate-400" />
            <input
              v-model="searchQuery"
              type="text"
              placeholder="Search project code, title, PR number, or mode..."
              class="drmc-input pl-9 text-sm"
            />
          </div>
          <select v-model="statusFilter" class="drmc-input w-auto bg-white text-sm">
            <option value="ALL">All Statuses</option>
            <option value="For Pre-Procurement">For Pre-Procurement</option>
            <option value="Mandatory Review">Mandatory Review</option>
            <option value="Needs Revision">Needs Revision</option>
            <option value="Bidding Failed">Bidding Failed (1st)</option>
            <option value="Ready for Execution">Ready for Execution</option>
            <option value="Cancelled">Cancelled</option>
          </select>
          <select v-model="trackFilter" class="drmc-input w-auto bg-white text-sm">
            <option value="ALL">All Execution Tracks</option>
            <option value="Competitive Bidding">Competitive Bidding</option>
            <option value="Alternative Mode">Alternative Mode</option>
          </select>
        </div>

        <div v-if="isLoading" class="p-12 text-center text-sm text-slate-500">
          Loading Procurement Projects...
        </div>
        <div v-else-if="filteredRecords.length === 0" class="p-12 text-center">
          <FolderKanban :size="32" class="mx-auto mb-2 text-slate-300" />
          <p class="text-sm font-semibold text-slate-700">No Procurement Projects found.</p>
          <p class="mt-1 text-xs text-slate-500">
            Click <strong>New Project from Approved PR</strong> once a Purchase Request has been approved by the HoPE.
          </p>
        </div>
        <div v-else class="overflow-x-auto">
          <table class="w-full text-left text-sm">
            <thead class="border-b border-slate-200 bg-slate-50 text-[11px] font-semibold uppercase tracking-wider text-slate-500">
              <tr>
                <th class="px-5 py-3">Project Code &amp; Title</th>
                <th class="px-4 py-3">Linked PR(s)</th>
                <th class="px-4 py-3">Mode &amp; Track</th>
                <th class="px-4 py-3 text-right">Approved Budget (ABC)</th>
                <th class="px-4 py-3">Status</th>
                <th class="px-5 py-3 text-right">Action</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              <tr
                v-for="row in filteredRecords"
                :key="row.procurementProjectId"
                class="cursor-pointer transition hover:bg-slate-50/80"
                @click="openDetail(row.procurementProjectId)"
              >
                <td class="px-5 py-3.5">
                  <p class="font-bold text-slate-900">{{ row.projectCode }}</p>
                  <p class="max-w-xs truncate text-xs text-slate-600">{{ row.projectTitle }}</p>
                  <p class="text-[11px] text-slate-400">FY {{ row.planningYear }} · {{ row.projectClassification }}</p>
                </td>
                <td class="px-4 py-3.5">
                  <div class="flex flex-wrap gap-1">
                    <span
                      v-for="prNo in row.linkedPRNumbers"
                      :key="prNo"
                      class="rounded bg-slate-100 px-2 py-0.5 text-[11px] font-semibold text-slate-700"
                    >
                      {{ prNo }}
                    </span>
                  </div>
                </td>
                <td class="px-4 py-3.5">
                  <p class="text-xs font-semibold text-slate-800">{{ row.modeOfProcurement }}</p>
                  <span
                    class="mt-0.5 inline-block rounded-full px-2 py-0.5 text-[10px] font-semibold"
                    :class="
                      row.executionTrack === 'Competitive Bidding'
                        ? 'bg-indigo-50 text-indigo-700'
                        : 'bg-teal-50 text-teal-700'
                    "
                  >
                    {{ row.executionTrack }}
                  </span>
                </td>
                <td class="px-4 py-3.5 text-right font-bold text-brand-700 tabular-nums">
                  {{ formatPHP(row.approvedBudget) }}
                </td>
                <td class="px-4 py-3.5">
                  <span :class="['inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-semibold', getStatusBadge(row.status)]">
                    {{ row.status }}
                  </span>
                  <p v-if="row.failedBiddingCount > 0" class="mt-1 text-[11px] font-semibold text-rose-700">
                    Failed Biddings: {{ row.failedBiddingCount }}
                  </p>
                </td>
                <td class="px-5 py-3.5 text-right">
                  <button
                    type="button"
                    class="drmc-btn-secondary text-xs"
                    @click.stop="openDetail(row.procurementProjectId)"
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
        <button type="button" class="drmc-btn-secondary" @click="backToList">
          <ArrowLeft :size="16" />
          Back to Procurement Projects
        </button>

        <div v-if="detail" class="flex flex-wrap items-center gap-2">
          <button type="button" class="drmc-btn-secondary" @click="printSummary">
            <Printer :size="16" />
            Print Project Summary
          </button>

          <!-- Pre-Procurement Conference -->
          <button
            v-if="canBacAct && (detail.status === 'For Pre-Procurement' || detail.status === 'Needs Revision')"
            type="button"
            class="drmc-btn-primary"
            :disabled="isActing"
            @click="openPreProcModal"
          >
            <ClipboardCheck :size="16" />
            Record Pre-Procurement Conference
          </button>

          <!-- Waive Pre-Procurement (below threshold only) -->
          <button
            v-if="canBacAct && detail.status === 'For Pre-Procurement' && !(detail.executionTrack === 'Competitive Bidding' && detail.approvedBudget > detail.preProcurementThreshold)"
            type="button"
            class="drmc-btn-secondary"
            :disabled="isActing"
            @click="
              requestAction(
                'Waive Pre-Procurement Conference',
                `Proceed ${detail.projectCode} directly to Ready for Execution (below RA 12009 mandatory threshold)?`,
                'Confirm & Waive',
                () => procurementProjectApiService.waivePreProcurement(detail!.procurementProjectId),
                `${detail.projectCode} waived Pre-Procurement and is now Ready for Execution.`,
              )
            "
          >
            Waive (Below Threshold)
          </button>

          <!-- Resubmit after revision -->
          <button
            v-if="canBacAct && detail.status === 'Needs Revision'"
            type="button"
            class="drmc-btn-secondary"
            :disabled="isActing"
            @click="
              requestAction(
                'Resubmit for Pre-Procurement',
                `Move ${detail.projectCode} back to For Pre-Procurement after completing revisions?`,
                'Confirm Resubmit',
                () => procurementProjectApiService.resubmitForPreProcurement(detail!.procurementProjectId),
                `${detail.projectCode} returned to For Pre-Procurement.`,
              )
            "
          >
            <RotateCcw :size="16" />
            Resubmit for Pre-Procurement
          </button>

          <!-- Start Bidding / Canvassing (Part 3) -->
          <RouterLink
            v-if="canBacAct && detail.status === 'Ready for Execution'"
            :to="{ name: 'procurement-execution' }"
            class="drmc-btn-primary"
          >
            <Gavel :size="16" />
            Proceed to Bidding / Canvassing
          </RouterLink>

          <!-- Record Failed Bidding -->
          <button
            v-if="canBacAct && (detail.status === 'Ready for Execution' || detail.status === 'Bidding Failed')"
            type="button"
            class="inline-flex items-center gap-1.5 rounded-xl border border-rose-300 bg-rose-50 px-3.5 py-2 text-xs font-semibold text-rose-800 hover:bg-rose-100"
            :disabled="isActing"
            @click="openFailedModal"
          >
            <ShieldAlert :size="15" />
            Record Failed Bidding
          </button>

          <!-- Start Re-bidding (1st failure) -->
          <button
            v-if="canBacAct && detail.status === 'Bidding Failed'"
            type="button"
            class="drmc-btn-primary"
            :disabled="isActing"
            @click="
              requestAction(
                'Proceed to Re-bidding',
                `Move ${detail.projectCode} back to Ready for Execution for 2nd bidding attempt?`,
                'Confirm Re-bidding',
                () => procurementProjectApiService.startRebidding(detail!.procurementProjectId),
                `${detail.projectCode} is now Ready for Re-bidding.`,
              )
            "
          >
            <Gavel :size="16" />
            Proceed to Re-bidding
          </button>

          <!-- Complete RA 12009 Mandatory Review (2nd+ failure) -->
          <button
            v-if="canBacAct && detail.status === 'Mandatory Review'"
            type="button"
            class="drmc-btn-primary"
            :disabled="isActing"
            @click="openMandatoryReviewModal"
          >
            <Gavel :size="16" />
            Complete Mandatory Review
          </button>

          <!-- Cancel -->
          <button
            v-if="canCreate && detail.status !== 'Cancelled'"
            type="button"
            class="inline-flex items-center gap-1.5 rounded-xl border border-slate-300 bg-white px-3 py-2 text-xs font-semibold text-slate-600 hover:bg-slate-50"
            :disabled="isActing"
            @click="
              requestAction(
                'Cancel Procurement Project',
                `Cancel ${detail.projectCode}? Its linked Approved PR(s) will be released back to the eligible pool.`,
                'Yes, Cancel Project',
                () => procurementProjectApiService.cancel(detail!.procurementProjectId, 'Cancelled by user'),
                `${detail.projectCode} has been cancelled and linked PRs released.`,
                'danger',
              )
            "
          >
            <XCircle :size="15" />
            Cancel Project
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
        Loading Procurement Project details...
      </div>

      <template v-else>
        <!-- Mandatory Review Alert Banner -->
        <div
          v-if="detail.status === 'Mandatory Review'"
          class="flex items-start gap-3 rounded-xl border border-rose-300 bg-rose-50 p-4 text-sm text-rose-950"
        >
          <AlertTriangle :size="20" class="mt-0.5 shrink-0 text-rose-700" />
          <div>
            <p class="font-bold">RA 12009 Mandatory Review Required ({{ detail.failedBiddingCount }} Failed Biddings)</p>
            <p class="mt-0.5 text-xs text-rose-900">
              Last Failure ({{ detail.lastFailedBiddingDate ? formatDatePH(detail.lastFailedBiddingDate) : '—' }}):
              <strong>{{ detail.lastFailedBiddingReason }}</strong>.
              BAC, TWG, and End-User must review the Specs, ABC, and Mode before re-bidding or shifting to Negotiated Procurement (Two Failed Biddings).
            </p>
          </div>
        </div>

        <!-- Needs Revision Shortcut Banner -->
        <div
          v-if="detail.status === 'Needs Revision'"
          class="print:hidden flex flex-wrap items-center justify-between gap-3 rounded-xl border border-amber-300 bg-amber-50 p-4 text-sm text-amber-950"
        >
          <div class="flex items-start gap-2.5">
            <AlertTriangle :size="18" class="mt-0.5 shrink-0 text-amber-700" />
            <div>
              <p class="font-bold">Project Flagged for Revision (Specs / ABC / Updated PPMP-APP)</p>
              <p class="mt-0.5 text-xs text-amber-900">
                Apply any needed Supplemental / Revised PPMP or Updated APP changes, then click <strong>Resubmit for Pre-Procurement</strong>.
              </p>
            </div>
          </div>
          <div class="flex flex-wrap items-center gap-2">
            <RouterLink :to="{ name: 'ppmp' }" class="drmc-btn-secondary text-xs">
              Open PPMP Submissions
            </RouterLink>
            <RouterLink :to="{ name: 'app-management' }" class="drmc-btn-primary text-xs">
              Open APP Management
            </RouterLink>
          </div>
        </div>

        <!-- Project Header Card -->
        <div class="drmc-card space-y-5 p-6">
          <div class="flex flex-wrap items-start justify-between gap-4 border-b border-slate-200 pb-4">
            <div>
              <div class="flex flex-wrap items-center gap-2">
                <h1 class="text-xl font-bold text-slate-900">{{ detail.projectCode }}</h1>
                <span :class="['inline-flex items-center rounded-full px-3 py-0.5 text-xs font-semibold', getStatusBadge(detail.status)]">
                  {{ detail.status }}
                </span>
                <span class="rounded-full bg-indigo-50 px-2.5 py-0.5 text-xs font-semibold text-indigo-700">
                  {{ detail.executionTrack }}
                </span>
              </div>
              <p class="mt-1 text-base font-semibold text-slate-800">{{ detail.projectTitle }}</p>
              <p class="mt-0.5 text-xs text-slate-500">
                FY {{ detail.planningYear }} · {{ detail.projectClassification }} · Created by {{ detail.createdByName }} on {{ formatDatePH(detail.createdAt) }}
              </p>
            </div>
            <div class="text-right">
              <p class="text-[11px] font-semibold uppercase tracking-wider text-slate-500">Approved Budget (ABC)</p>
              <p class="text-2xl font-extrabold text-brand-700 tabular-nums">{{ formatPHP(detail.approvedBudget) }}</p>
              <p class="text-xs text-slate-500">Fund: {{ detail.fundSource }}</p>
            </div>
          </div>

          <div class="grid grid-cols-1 gap-4 text-sm sm:grid-cols-3">
            <div class="rounded-xl bg-slate-50 p-3.5">
              <p class="text-[11px] font-semibold uppercase text-slate-500">Mode of Procurement</p>
              <p class="mt-1 font-bold text-slate-900">{{ detail.modeOfProcurement }}</p>
            </div>
            <div class="rounded-xl bg-slate-50 p-3.5">
              <p class="text-[11px] font-semibold uppercase text-slate-500">Pre-Procurement Requirement</p>
              <p class="mt-1 font-bold text-slate-900">
                {{ detail.isPreProcurementRequired ? 'Required' : 'Optional / Waived' }}
              </p>
              <p class="text-[11px] text-slate-500">
                RA 12009 Threshold ({{ detail.projectClassification }}): {{ formatPHP(detail.preProcurementThreshold) }}
              </p>
            </div>
            <div class="rounded-xl bg-slate-50 p-3.5">
              <p class="text-[11px] font-semibold uppercase text-slate-500">Failed Bidding Counter</p>
              <p class="mt-1 font-bold" :class="detail.failedBiddingCount >= 2 ? 'text-rose-700' : 'text-slate-900'">
                {{ detail.failedBiddingCount }} failure(s)
              </p>
              <p v-if="detail.mandatoryReviewAction" class="text-[11px] text-emerald-700">
                Mandatory Review: {{ detail.mandatoryReviewAction }}
              </p>
            </div>
          </div>
        </div>

        <!-- Pre-Procurement Conference Record -->
        <div class="drmc-card space-y-4 p-6">
          <h2 class="text-base font-bold text-slate-900">Pre-Procurement Conference Readiness &amp; Minutes</h2>
          <div v-if="!detail.preProcCompletedAt" class="rounded-xl border border-slate-200 bg-slate-50 p-4 text-sm text-slate-600">
            No Pre-Procurement Conference record saved yet.
          </div>
          <div v-else class="space-y-4 text-sm">
            <div class="grid grid-cols-1 gap-3 sm:grid-cols-4">
              <div class="flex items-center gap-2 rounded-lg border p-3" :class="detail.preProcSpecsConfirmed ? 'border-emerald-200 bg-emerald-50 text-emerald-900' : 'border-slate-200 text-slate-500'">
                <CheckCircle2 :size="16" /> Technical Specs Confirmed
              </div>
              <div class="flex items-center gap-2 rounded-lg border p-3" :class="detail.preProcABCVerified ? 'border-emerald-200 bg-emerald-50 text-emerald-900' : 'border-slate-200 text-slate-500'">
                <CheckCircle2 :size="16" /> ABC &amp; ALOBS Verified
              </div>
              <div class="flex items-center gap-2 rounded-lg border p-3" :class="detail.preProcBiddingDocsReady ? 'border-emerald-200 bg-emerald-50 text-emerald-900' : 'border-slate-200 text-slate-500'">
                <CheckCircle2 :size="16" /> Bidding Docs / RFQ Ready
              </div>
              <div class="flex items-center gap-2 rounded-lg border p-3" :class="detail.preProcScheduleConfirmed ? 'border-emerald-200 bg-emerald-50 text-emerald-900' : 'border-slate-200 text-slate-500'">
                <CheckCircle2 :size="16" /> Schedule Confirmed
              </div>
            </div>

            <div class="grid grid-cols-1 gap-3 sm:grid-cols-3">
              <div>
                <p class="text-[11px] font-semibold uppercase text-slate-500">Conference Date</p>
                <p class="font-medium text-slate-900">{{ detail.preProcConferenceDate ? formatDatePH(detail.preProcConferenceDate) : '—' }}</p>
              </div>
              <div>
                <p class="text-[11px] font-semibold uppercase text-slate-500">Venue</p>
                <p class="font-medium text-slate-900">{{ detail.preProcVenue || '—' }}</p>
              </div>
              <div>
                <p class="text-[11px] font-semibold uppercase text-slate-500">Outcome &amp; Recorded By</p>
                <p class="font-semibold text-slate-900">{{ detail.preProcOutcome }} · {{ detail.preProcCompletedByName }}</p>
              </div>
            </div>
            <div v-if="detail.preProcAttendees">
              <p class="text-[11px] font-semibold uppercase text-slate-500">Attendees</p>
              <p class="mt-0.5 text-slate-700">{{ detail.preProcAttendees }}</p>
            </div>
            <div v-if="detail.preProcNotes">
              <p class="text-[11px] font-semibold uppercase text-slate-500">Minutes / Notes</p>
              <p class="mt-0.5 whitespace-pre-line text-slate-700">{{ detail.preProcNotes }}</p>
            </div>
          </div>
        </div>

        <!-- Mandatory Review History (if completed) -->
        <div v-if="detail.mandatoryReviewCompletedAt" class="drmc-card space-y-2 p-6 text-sm">
          <h2 class="text-base font-bold text-slate-900">RA 12009 Mandatory Review Record</h2>
          <p class="text-xs text-slate-500">
            Completed by {{ detail.mandatoryReviewCompletedByName }} on {{ formatDatePH(detail.mandatoryReviewCompletedAt) }} · Decision: <strong>{{ detail.mandatoryReviewAction }}</strong>
          </p>
          <p class="whitespace-pre-line text-slate-700">{{ detail.mandatoryReviewFindings }}</p>
        </div>

        <!-- Linked Approved PRs & Consolidated Items -->
        <div class="drmc-card overflow-hidden">
          <div class="border-b border-slate-200 bg-slate-50 px-6 py-4">
            <h2 class="text-base font-bold text-slate-900">
              Linked HoPE-Approved Purchase Requests ({{ detail.linkedPurchaseRequests.length }}) &amp; Consolidated Items ({{ detail.items.length }})
            </h2>
          </div>

          <div class="divide-y divide-slate-100 px-6 py-3">
            <div
              v-for="pr in detail.linkedPurchaseRequests"
              :key="pr.purchaseRequestId"
              class="flex flex-wrap items-center justify-between gap-2 py-2 text-sm"
            >
              <div>
                <span class="font-bold text-slate-900">{{ pr.prNumber }}</span>
                <span class="ml-2 text-xs text-slate-600">{{ pr.departmentName }} · {{ pr.purpose }}</span>
              </div>
              <div class="flex items-center gap-3 text-xs">
                <span v-if="pr.alobsNumber" class="rounded bg-emerald-50 px-2 py-0.5 font-semibold text-emerald-700">
                  ALOBS: {{ pr.alobsNumber }}
                </span>
                <span class="font-bold text-brand-700 tabular-nums">{{ formatPHP(pr.totalEstimatedCost) }}</span>
              </div>
            </div>
          </div>

          <div class="overflow-x-auto border-t border-slate-200">
            <table class="w-full text-left text-xs">
              <thead class="bg-slate-50 font-semibold uppercase text-slate-500">
                <tr>
                  <th class="px-4 py-2.5">PR No.</th>
                  <th class="px-4 py-2.5">Stock No.</th>
                  <th class="px-4 py-2.5">Item Description</th>
                  <th class="px-4 py-2.5 text-right">Qty</th>
                  <th class="px-4 py-2.5">Unit</th>
                  <th class="px-4 py-2.5 text-right">Unit Cost</th>
                  <th class="px-4 py-2.5 text-right">Total Cost</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-slate-100">
                <tr v-for="item in detail.items" :key="item.purchaseRequestItemId">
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

    <!-- Create Project Modal -->
    <CreateProcurementProjectModal
      :open="showCreateModal"
      @close="showCreateModal = false"
      @created="handleProjectCreated"
    />

    <!-- Pre-Procurement Conference Modal -->
    <div
      v-if="showPreProcModal"
      class="print:hidden fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs"
      @click.self="showPreProcModal = false"
    >
      <div class="w-full max-w-lg space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <div class="flex items-center justify-between">
          <h3 class="text-lg font-bold text-slate-900">Record Pre-Procurement Conference</h3>
          <button type="button" class="rounded-lg p-1 text-slate-400 hover:bg-slate-100" @click="showPreProcModal = false">
            <X :size="18" />
          </button>
        </div>

        <div class="space-y-3 text-sm">
          <div class="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <div>
              <label class="mb-1 block text-xs font-semibold text-slate-700">Conference Date <span class="text-red-500">*</span></label>
              <input v-model="preProcDate" type="date" class="drmc-input text-sm" />
            </div>
            <div>
              <label class="mb-1 block text-xs font-semibold text-slate-700">Venue</label>
              <input v-model="preProcVenue" type="text" maxlength="200" class="drmc-input text-sm" />
            </div>
          </div>

          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Attendees (BAC, TWG, Secretariat, End-User) <span class="text-red-500">*</span></label>
            <textarea v-model="preProcAttendees" rows="2" maxlength="1000" placeholder="e.g., BAC Chair, BAC Secretariat, TWG Lead, End-User Rep" class="drmc-input text-sm" />
          </div>

          <div class="space-y-2 rounded-xl border border-slate-200 bg-slate-50 p-3.5 text-xs">
            <p class="font-bold uppercase tracking-wider text-slate-600">RA 12009 Readiness Checklist</p>
            <label class="flex items-center gap-2 font-medium text-slate-800">
              <input v-model="preProcSpecsConfirmed" type="checkbox" class="h-4 w-4 rounded border-slate-300" />
              Technical Specifications / Scope of Work confirmed
            </label>
            <label class="flex items-center gap-2 font-medium text-slate-800">
              <input v-model="preProcABCVerified" type="checkbox" class="h-4 w-4 rounded border-slate-300" />
              ABC verified against Approved APP &amp; ALOBS
            </label>
            <label class="flex items-center gap-2 font-medium text-slate-800">
              <input v-model="preProcBiddingDocsReady" type="checkbox" class="h-4 w-4 rounded border-slate-300" />
              Bidding Documents / RFQ ready for posting
            </label>
            <label class="flex items-center gap-2 font-medium text-slate-800">
              <input v-model="preProcScheduleConfirmed" type="checkbox" class="h-4 w-4 rounded border-slate-300" />
              Procurement Schedule &amp; PhilGEPS posting dates confirmed
            </label>
          </div>

          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Decision / Outcome</label>
            <select v-model="preProcOutcome" class="drmc-input bg-white text-sm">
              <option value="Proceed">Ready to Proceed to Execution</option>
              <option value="NeedsRevision">Needs Revision (Return for Specs / ABC / APP Update)</option>
            </select>
          </div>

          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Conference Notes / Minutes (Optional)</label>
            <textarea v-model="preProcNotes" rows="2" maxlength="2000" class="drmc-input text-sm" />
          </div>
        </div>

        <div class="flex justify-end gap-2 pt-2">
          <button type="button" class="drmc-btn-secondary" @click="showPreProcModal = false">Cancel</button>
          <button type="button" class="drmc-btn-primary" @click="requestSavePreProc">Save Conference Record</button>
        </div>
      </div>
    </div>

    <!-- Failed Bidding Modal -->
    <div
      v-if="showFailedModal"
      class="print:hidden fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs"
      @click.self="showFailedModal = false"
    >
      <div class="w-full max-w-md space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <div class="flex items-center justify-between">
          <h3 class="text-lg font-bold text-slate-900">Record Failed Bidding</h3>
          <button type="button" class="rounded-lg p-1 text-slate-400 hover:bg-slate-100" @click="showFailedModal = false">
            <X :size="18" />
          </button>
        </div>

        <div class="space-y-3 text-sm">
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Date of Failed Bidding <span class="text-red-500">*</span></label>
            <input v-model="failedDate" type="date" class="drmc-input text-sm" />
          </div>
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Reason <span class="text-red-500">*</span></label>
            <textarea v-model="failedReason" rows="3" maxlength="1000" placeholder="e.g., No bids received, all bids declared non-complying, or all bids exceeded ABC" class="drmc-input text-sm" />
          </div>
        </div>

        <div class="flex justify-end gap-2 pt-2">
          <button type="button" class="drmc-btn-secondary" @click="showFailedModal = false">Cancel</button>
          <button type="button" class="drmc-btn-primary" @click="requestRecordFailedBidding">Continue</button>
        </div>
      </div>
    </div>

    <!-- Mandatory Review Modal -->
    <div
      v-if="showMandatoryReviewModal"
      class="print:hidden fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs"
      @click.self="showMandatoryReviewModal = false"
    >
      <div class="w-full max-w-lg space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <div class="flex items-center justify-between">
          <h3 class="text-lg font-bold text-slate-900">RA 12009 Mandatory Review (Two Failed Biddings)</h3>
          <button type="button" class="rounded-lg p-1 text-slate-400 hover:bg-slate-100" @click="showMandatoryReviewModal = false">
            <X :size="18" />
          </button>
        </div>

        <div class="space-y-3 text-sm">
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Review Date <span class="text-red-500">*</span></label>
            <input v-model="reviewDate" type="date" class="drmc-input text-sm" />
          </div>
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">Review Findings (Specs / ABC / Market) <span class="text-red-500">*</span></label>
            <textarea v-model="reviewFindings" rows="3" maxlength="2000" placeholder="Document BAC, TWG, and End-User review of technical specs, ABC, and market conditions..." class="drmc-input text-sm" />
          </div>
          <div>
            <label class="mb-1 block text-xs font-semibold text-slate-700">BAC Decision <span class="text-red-500">*</span></label>
            <select v-model="reviewAction" class="drmc-input bg-white text-sm">
              <option value="ShiftToNegotiatedTwoFailed">Shift to Negotiated Procurement — Two Failed Biddings</option>
              <option value="ReviseSpecsOrABC">Revise Specs / ABC (Flag for Updated PPMP / APP)</option>
              <option value="RebidSameTerms">Re-bid Under Same Terms &amp; ABC</option>
            </select>
          </div>
        </div>

        <div class="flex justify-end gap-2 pt-2">
          <button type="button" class="drmc-btn-secondary" @click="showMandatoryReviewModal = false">Cancel</button>
          <button type="button" class="drmc-btn-primary" @click="requestCompleteMandatoryReview">Continue</button>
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
