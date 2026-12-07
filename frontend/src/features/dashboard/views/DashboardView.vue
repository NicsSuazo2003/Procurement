<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { RouterLink, useRouter, type RouteLocationRaw } from 'vue-router'
import {
  ClipboardList,
  Clock3,
  CheckCircle2,
  AlertCircle,
  RefreshCw,
  ArrowUpRight,
  ChevronRight,
  Calendar,
  Building2,
  FileText,
  FileEdit,
  Layers,
} from '@lucide/vue'

import { useAuthStore } from '@/stores/auth'
import { useAppApprovalsStore } from '@/stores/app-approvals'
import { ppmpApiService } from '@/features/ppmp-app/services/ppmpApiService'
import { countStatuses } from '@/shared/utilities/ppmpUiHelpers'
import type { PPMPListApi } from '@/features/ppmp-app/models/ppmp-api.types'

const router = useRouter()
const authStore = useAuthStore()
const appApprovals = useAppApprovalsStore()

const ppmpRecords = ref<PPMPListApi[]>([])
const summary = ref({
  total: 0,
  awaitingAction: 0,
  completedReview: 0,
  byStatus: {} as Record<string, number>,
})

const isLoading = ref(true)
const isRefreshing = ref(false)
const errorMessage = ref('')
const lastUpdated = ref<Date | null>(null)

function normalizeStatus(status: string): string {
  return status.trim().toLowerCase()
}

const isProcurementOrAdmin = computed(() =>
  authStore.hasAnyRole(['Procurement Staff', 'System Administrator']),
)
const isUnitHead = computed(() => authStore.hasRole('Unit Head'))
const isPBDC = computed(() => authStore.hasRole('PBDC'))
const isExecutiveOversight = computed(() =>
  authStore.hasAnyRole([
    'Bids and Awards Committee Secretariat',
    'Chief Administrative Officer',
    'Bids and Awards Committee Chairperson',
    'BAC',
    'Head of the Procuring Entity',
    'Medical Center Chief',
  ]),
)

interface DashboardSummaryCard {
  title: string
  value: number
  subtitle: string
  badge: string | null
  badgeColor?: string
  icon: typeof ClipboardList
  iconBg: string
  accentBorder: string
  to: RouteLocationRaw
}

const summaryCards = computed<DashboardSummaryCard[]>(() => {
  const byStatus = summary.value.byStatus
  const total = summary.value.total
  const consolidatedCount = countStatuses(byStatus, ['Reviewed', 'Approved by PBDC', 'Included in APP'])
  const consolidatedRate = total > 0 ? Math.round((consolidatedCount / total) * 100) : 0

  if (isProcurementOrAdmin.value) {
    const awaitingProcurement = countStatuses(byStatus, [
      'Approved by Unit Head',
      'Under Review',
      'Updated',
    ])
    const returnedCount = countStatuses(byStatus, ['Returned by Unit Head', 'Returned by PBDC'])
    return [
      {
        title: 'Total PPMPs',
        value: total,
        subtitle: 'Across all accessible planning years',
        badge: null,
        icon: ClipboardList,
        iconBg: 'bg-blue-50 text-blue-600 ring-blue-600/10',
        accentBorder: 'hover:border-blue-300',
        to: '/ppmp',
      },
      {
        title: 'Awaiting Procurement Review',
        value: awaitingProcurement,
        subtitle: 'Endorsed by Unit Heads or currently under review',
        badge: awaitingProcurement > 0 ? 'Action needed' : null,
        badgeColor: 'bg-amber-50 text-amber-800 ring-amber-600/20',
        icon: Clock3,
        iconBg: 'bg-amber-50 text-amber-600 ring-amber-600/10',
        accentBorder: 'hover:border-amber-300',
        to: '/procurement-review',
      },
      {
        title: 'Returned for Revision',
        value: returnedCount,
        subtitle: 'Returned by Unit Head or PBDC for adjustments',
        badge: returnedCount > 0 ? 'Needs revision' : null,
        badgeColor: 'bg-rose-50 text-rose-800 ring-rose-600/20',
        icon: AlertCircle,
        iconBg: 'bg-rose-50 text-rose-600 ring-rose-600/10',
        accentBorder: 'hover:border-rose-300',
        to: '/ppmp',
      },
      {
        title: 'Reviewed / Consolidated',
        value: consolidatedCount,
        subtitle: `${consolidatedRate}% reviewed or consolidated into APP`,
        badge: null,
        icon: CheckCircle2,
        iconBg: 'bg-emerald-50 text-emerald-600 ring-emerald-600/10',
        accentBorder: 'hover:border-emerald-300',
        to: '/app',
      },
    ]
  }

  if (isUnitHead.value) {
    const awaitingApproval = countStatuses(byStatus, ['For Unit Head Approval'])
    const returnedByUnitHead = countStatuses(byStatus, ['Returned by Unit Head'])
    const endorsedCount = countStatuses(byStatus, [
      'Approved by Unit Head',
      'Under Review',
      'Updated',
      'Reviewed',
      'Approved by PBDC',
      'Included in APP',
    ])
    return [
      {
        title: 'Unit PPMPs',
        value: total,
        subtitle: 'Submissions within your department',
        badge: null,
        icon: ClipboardList,
        iconBg: 'bg-blue-50 text-blue-600 ring-blue-600/10',
        accentBorder: 'hover:border-blue-300',
        to: '/ppmp',
      },
      {
        title: 'Awaiting Your Approval',
        value: awaitingApproval,
        subtitle: 'Submitted by end-users for Unit Head sign-off',
        badge: awaitingApproval > 0 ? 'Action needed' : null,
        badgeColor: 'bg-amber-50 text-amber-800 ring-amber-600/20',
        icon: Clock3,
        iconBg: 'bg-amber-50 text-amber-600 ring-amber-600/10',
        accentBorder: 'hover:border-amber-300',
        to: '/unit-head/ppmp-approvals',
      },
      {
        title: 'Returned by Unit Head',
        value: returnedByUnitHead,
        subtitle: 'Awaiting corrections from submitting end-users',
        badge: null,
        icon: AlertCircle,
        iconBg: 'bg-rose-50 text-rose-600 ring-rose-600/10',
        accentBorder: 'hover:border-rose-300',
        to: '/ppmp',
      },
      {
        title: 'Approved & Endorsed',
        value: endorsedCount,
        subtitle: 'Cleared for Procurement review and APP consolidation',
        badge: null,
        icon: CheckCircle2,
        iconBg: 'bg-emerald-50 text-emerald-600 ring-emerald-600/10',
        accentBorder: 'hover:border-emerald-300',
        to: '/ppmp',
      },
    ]
  }

  if (isPBDC.value) {
    const awaitingPbdc = countStatuses(byStatus, ['Reviewed'])
    const returnedPbdc = countStatuses(byStatus, ['Returned by PBDC'])
    const approvedPbdc = countStatuses(byStatus, ['Approved by PBDC', 'Included in APP'])
    return [
      {
        title: 'Total PPMPs',
        value: total,
        subtitle: 'Across accessible planning years',
        badge: null,
        icon: ClipboardList,
        iconBg: 'bg-blue-50 text-blue-600 ring-blue-600/10',
        accentBorder: 'hover:border-blue-300',
        to: '/ppmp',
      },
      {
        title: 'Awaiting PBDC Reconciliation',
        value: awaitingPbdc,
        subtitle: 'Reviewed PPMPs ready for WFP budget alignment',
        badge: awaitingPbdc > 0 ? 'Action needed' : null,
        badgeColor: 'bg-amber-50 text-amber-800 ring-amber-600/20',
        icon: Clock3,
        iconBg: 'bg-amber-50 text-amber-600 ring-amber-600/10',
        accentBorder: 'hover:border-amber-300',
        to: '/planning-lifecycle',
      },
      {
        title: 'Returned by PBDC',
        value: returnedPbdc,
        subtitle: 'Returned for budget or item revisions',
        badge: null,
        icon: AlertCircle,
        iconBg: 'bg-rose-50 text-rose-600 ring-rose-600/10',
        accentBorder: 'hover:border-rose-300',
        to: '/planning-lifecycle',
      },
      {
        title: 'PBDC Approved / In APP',
        value: approvedPbdc,
        subtitle: 'Reconciled with WFP and ready for or in APP',
        badge: null,
        icon: CheckCircle2,
        iconBg: 'bg-emerald-50 text-emerald-600 ring-emerald-600/10',
        accentBorder: 'hover:border-emerald-300',
        to: '/ppmp',
      },
    ]
  }

  if (isExecutiveOversight.value) {
    const pbdcApproved = countStatuses(byStatus, ['Approved by PBDC'])
    const inApp = countStatuses(byStatus, ['Included in APP'])
    const pendingAppSignOff = appApprovals.pendingAppCount
    const appActionSubtitle = authStore.hasRole('Chief Administrative Officer')
      ? 'Prepared APPs awaiting your CAO recommendation'
      : authStore.hasRole('Bids and Awards Committee Secretariat')
        ? 'Draft APPs awaiting BAC Secretariat preparation'
        : authStore.hasAnyRole(['Bids and Awards Committee Chairperson', 'BAC'])
          ? 'CAO-recommended APPs awaiting BAC Chair endorsement'
          : 'Recommended APPs awaiting HoPE / MCC final approval'
    return [
      {
        title: 'Awaiting Your APP Sign-off',
        value: pendingAppSignOff,
        subtitle: appActionSubtitle,
        badge: pendingAppSignOff > 0 ? 'Action needed' : null,
        badgeColor: 'bg-amber-50 text-amber-800 ring-amber-600/20',
        icon: Clock3,
        iconBg: 'bg-amber-50 text-amber-600 ring-amber-600/10',
        accentBorder: 'hover:border-amber-300',
        to: '/app',
      },
      {
        title: 'Total PPMPs',
        value: total,
        subtitle: 'Across accessible planning years',
        badge: null,
        icon: ClipboardList,
        iconBg: 'bg-blue-50 text-blue-600 ring-blue-600/10',
        accentBorder: 'hover:border-blue-300',
        to: '/ppmp',
      },
      {
        title: 'PBDC Approved',
        value: pbdcApproved,
        subtitle: 'Budget-aligned PPMPs ready for APP inclusion',
        badge: null,
        icon: CheckCircle2,
        iconBg: 'bg-emerald-50 text-emerald-600 ring-emerald-600/10',
        accentBorder: 'hover:border-emerald-300',
        to: '/app',
      },
      {
        title: 'Included in APP',
        value: inApp,
        subtitle: 'Consolidated into Annual Procurement Plans',
        badge: null,
        icon: Layers,
        iconBg: 'bg-teal-50 text-teal-700 ring-teal-600/10',
        accentBorder: 'hover:border-teal-300',
        to: '/app',
      },
    ]
  }

  // End-user / Unit Coordinator: only cards relevant to their own unit's PPMPs.
  const draftsCount = countStatuses(byStatus, ['Draft'])
  const returnedForUnit = countStatuses(byStatus, ['Returned by Unit Head', 'Returned by PBDC'])
  const inReviewPipeline = countStatuses(byStatus, [
    'For Unit Head Approval',
    'Approved by Unit Head',
    'Under Review',
    'Updated',
  ])

  const endUserCards: DashboardSummaryCard[] = [
    {
      title: 'My Unit PPMPs',
      value: total,
      subtitle: 'Total PPMPs created by your unit',
      badge: null,
      icon: ClipboardList,
      iconBg: 'bg-blue-50 text-blue-600 ring-blue-600/10',
      accentBorder: 'hover:border-blue-300',
      to: '/ppmp',
    },
    {
      title: 'Drafts',
      value: draftsCount,
      subtitle: 'Not yet submitted to your Unit Head',
      badge: null,
      icon: FileEdit,
      iconBg: 'bg-slate-100 text-slate-600 ring-slate-600/10',
      accentBorder: 'hover:border-slate-300',
      to: '/ppmp',
    },
    ...(returnedForUnit > 0
      ? [
          {
            title: 'Needs Your Revision',
            value: returnedForUnit,
            subtitle: 'Returned by your Unit Head or PBDC for corrections',
            badge: 'Action needed',
            badgeColor: 'bg-rose-50 text-rose-800 ring-rose-600/20',
            icon: AlertCircle,
            iconBg: 'bg-rose-50 text-rose-600 ring-rose-600/10',
            accentBorder: 'hover:border-rose-300',
            to: '/ppmp',
          },
        ]
      : [
          {
            title: 'In Approval & Review',
            value: inReviewPipeline,
            subtitle: 'Submitted and progressing through sign-off & review',
            badge: null,
            icon: Clock3,
            iconBg: 'bg-amber-50 text-amber-600 ring-amber-600/10',
            accentBorder: 'hover:border-amber-300',
            to: '/ppmp',
          },
        ]),
    {
      title: 'Reviewed / Included in APP',
      value: consolidatedCount,
      subtitle: `${consolidatedRate}% of your unit submissions cleared`,
      badge: null,
      icon: CheckCircle2,
      iconBg: 'bg-emerald-50 text-emerald-600 ring-emerald-600/10',
      accentBorder: 'hover:border-emerald-300',
      to: '/ppmp',
    },
  ]

  return endUserCards
})

const recentPPMPs = computed(() => ppmpRecords.value)

function formatDate(date: string | null): string {
  if (!date) return '—'
  const parsedDate = new Date(date)
  if (Number.isNaN(parsedDate.getTime())) return '—'

  return parsedDate.toLocaleDateString('en-PH', {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
  })
}

function formatTime(date: Date | null): string {
  if (!date) return ''
  return date.toLocaleTimeString('en-PH', {
    hour: 'numeric',
    minute: '2-digit',
  })
}

function formatCurrency(amount: number): string {
  return new Intl.NumberFormat('en-PH', {
    style: 'currency',
    currency: 'PHP',
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  }).format(amount)
}

function getStatusMeta(status: string): { pill: string; dot: string } {
  switch (normalizeStatus(status)) {
    case 'draft':
      return {
        pill: 'bg-slate-50 text-slate-700 ring-slate-600/20',
        dot: 'bg-slate-400',
      }
    case 'for unit head approval':
      return {
        pill: 'bg-amber-50 text-amber-800 ring-amber-600/20',
        dot: 'bg-amber-500',
      }
    case 'approved by unit head':
      return {
        pill: 'bg-blue-50 text-blue-700 ring-blue-600/20',
        dot: 'bg-blue-500',
      }
    case 'under review':
      return {
        pill: 'bg-purple-50 text-purple-700 ring-purple-600/20',
        dot: 'bg-purple-500',
      }
    case 'updated':
      return {
        pill: 'bg-orange-50 text-orange-700 ring-orange-600/20',
        dot: 'bg-orange-500',
      }
    case 'reviewed':
      return {
        pill: 'bg-emerald-50 text-emerald-700 ring-emerald-600/20',
        dot: 'bg-emerald-500',
      }
    default:
      return {
        pill: 'bg-slate-50 text-slate-700 ring-slate-600/20',
        dot: 'bg-slate-400',
      }
  }
}

async function loadDashboardData(isManualRefresh = false): Promise<void> {
  if (isManualRefresh) {
    isRefreshing.value = true
  } else {
    isLoading.value = true
  }
  errorMessage.value = ''

  try {
    const [summaryData, recentPage] = await Promise.all([
      ppmpApiService.getSummary(),
      ppmpApiService.getPaged({ page: 1, pageSize: 5 }),
      appApprovals.refresh(),
    ])

    summary.value = {
      total: summaryData.total,
      awaitingAction: summaryData.awaitingAction,
      completedReview: summaryData.completedReview,
      byStatus: summaryData.byStatus,
    }

    ppmpRecords.value = recentPage.items.filter(
      ppmp => ppmp.submittedAt !== null,
    )
    lastUpdated.value = new Date()
  } catch (error) {
    console.error('Failed to load dashboard PPMP records:', error)
    errorMessage.value =
      error instanceof Error
        ? error.message
        : 'Unable to load PPMP records. Please try again.'
    ppmpRecords.value = []
  } finally {
    isLoading.value = false
    isRefreshing.value = false
  }
}

function handleRowClick(ppmpId: string | number) {
  void router.push({ name: 'ppmp-details', params: { id: ppmpId } })
}

function handleViewAll() {
  void router.push({ name: 'ppmp' })
}

onMounted(() => loadDashboardData(false))
</script>

<template>
  <div class="mx-auto max-w-7xl space-y-8 pb-8">
    <!-- PAGE HEADER -->
    <header class="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
      <div>
        <h1 class="text-2xl font-bold tracking-tight text-slate-900">
          Procurement Planning Dashboard
        </h1>
        <p class="mt-1 text-sm text-slate-500">
          Monitor Project Procurement Management Plan (PPMP) submissions and review progress.
        </p>
      </div>

      <div class="flex items-center gap-3">
        <span
          v-if="lastUpdated && !isLoading"
          class="hidden text-xs text-slate-400 md:inline"
        >
          Updated {{ formatTime(lastUpdated) }}
        </span>

        <button
          type="button"
          :disabled="isLoading || isRefreshing"
          class="inline-flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-3.5 py-2 text-sm font-medium text-slate-700 shadow-xs transition hover:bg-slate-50 hover:text-slate-900 disabled:cursor-not-allowed disabled:opacity-50"
          @click="loadDashboardData(true)"
        >
          <RefreshCw
            :size="15"
            :class="{ 'animate-spin text-blue-600': isRefreshing }"
          />
          <span>Refresh</span>
        </button>

        <button
          type="button"
          class="inline-flex items-center gap-1.5 rounded-lg bg-slate-900 px-4 py-2 text-sm font-medium text-white shadow-xs transition hover:bg-slate-800"
          @click="handleViewAll"
        >
          <span>All PPMPs</span>
          <ArrowUpRight :size="16" />
        </button>
      </div>
    </header>

    <!-- SUMMARY KPI CARDS -->
    <section aria-label="PPMP Summary Metrics">
      <!-- Skeleton State -->
      <div
        v-if="isLoading"
        class="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4"
      >
        <div
          v-for="n in 4"
          :key="n"
          class="animate-pulse rounded-xl border border-slate-200 bg-white p-5 shadow-xs"
        >
          <div class="flex items-start justify-between">
            <div class="space-y-3">
              <div class="h-4 w-24 rounded bg-slate-200" />
              <div class="h-8 w-16 rounded bg-slate-200" />
            </div>
            <div class="h-11 w-11 rounded-xl bg-slate-100" />
          </div>
          <div class="mt-4 h-3 w-40 rounded bg-slate-100" />
        </div>
      </div>

      <!-- Loaded State -->
      <div
        v-else
        :class="[
          'grid grid-cols-1 gap-4 sm:grid-cols-2',
          summaryCards.length === 3 ? 'xl:grid-cols-3' : 'xl:grid-cols-4',
        ]"
      >
        <RouterLink
          v-for="card in summaryCards"
          :key="card.title"
          :to="card.to"
          :class="[
            'group relative flex flex-col justify-between rounded-xl border border-slate-200/90 bg-white p-5 shadow-xs transition-all duration-150 hover:-translate-y-0.5 hover:shadow-md focus:outline-none focus:ring-2 focus:ring-brand-600',
            card.accentBorder,
          ]"
        >
          <div class="flex items-start justify-between gap-3">
            <div>
              <div class="flex items-center gap-2">
                <p class="text-sm font-medium text-slate-600">
                  {{ card.title }}
                </p>
              </div>

              <div class="mt-2.5 flex items-baseline gap-2.5">
                <p class="text-3xl font-bold tracking-tight text-slate-900 tabular-nums">
                  {{ card.value.toLocaleString('en-PH') }}
                </p>

                <span
                  v-if="card.badge"
                  :class="[
                    'inline-flex items-center rounded-full px-2 py-0.5 text-[11px] font-medium ring-1 ring-inset',
                    card.badgeColor,
                  ]"
                >
                  {{ card.badge }}
                </span>
              </div>
            </div>

            <div
              :class="[
                'flex h-11 w-11 shrink-0 items-center justify-center rounded-xl ring-1 ring-inset transition-transform group-hover:scale-105',
                card.iconBg,
              ]"
            >
              <component :is="card.icon" :size="20" aria-hidden="true" />
            </div>
          </div>

          <p class="mt-4 flex items-center justify-between border-t border-slate-100 pt-3 text-xs text-slate-500">
            <span>{{ card.subtitle }}</span>
            <ArrowUpRight :size="14" aria-hidden="true" class="shrink-0 text-slate-400 transition-transform group-hover:translate-x-0.5 group-hover:-translate-y-0.5 group-hover:text-brand-700" />
          </p>
        </RouterLink>
      </div>
    </section>

    <!-- RECENT PPMP SUBMISSIONS -->
    <section class="overflow-hidden rounded-xl border border-slate-200/90 bg-white shadow-xs">
      <!-- Table Card Header -->
      <div class="flex flex-col gap-2 border-b border-slate-200/80 px-6 py-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div class="flex items-center gap-2.5">
            <h2 class="text-base font-semibold text-slate-900">
              Recent PPMP Submissions
            </h2>
            <span
              v-if="!isLoading && recentPPMPs.length > 0"
              class="rounded-full bg-slate-100 px-2.5 py-0.5 text-xs font-medium text-slate-600"
            >
              Latest {{ recentPPMPs.length }}
            </span>
          </div>
          <p class="mt-0.5 text-xs text-slate-500">
            Click any submission row to inspect line items and review history.
          </p>
        </div>

        <button
          v-if="!isLoading && recentPPMPs.length > 0"
          type="button"
          class="inline-flex items-center gap-1 self-start text-xs font-semibold text-blue-600 transition hover:text-blue-700 sm:self-auto"
          @click="handleViewAll"
        >
          <span>View full directory</span>
          <ChevronRight :size="14" />
        </button>
      </div>

      <!-- Loading Skeleton Table -->
      <div v-if="isLoading" class="divide-y divide-slate-100">
        <div
          v-for="row in 5"
          :key="row"
          class="flex animate-pulse items-center justify-between gap-4 px-6 py-4"
        >
          <div class="flex items-center gap-4">
            <div class="h-9 w-9 rounded-lg bg-slate-100" />
            <div class="space-y-2">
              <div class="h-4 w-36 rounded bg-slate-200" />
              <div class="h-3 w-24 rounded bg-slate-100" />
            </div>
          </div>
          <div class="hidden h-4 w-28 rounded bg-slate-100 md:block" />
          <div class="hidden h-4 w-24 rounded bg-slate-200 sm:block" />
          <div class="h-6 w-28 rounded-full bg-slate-100" />
        </div>
      </div>

      <!-- Error State -->
      <div
        v-else-if="errorMessage"
        class="flex flex-col items-center justify-center px-6 py-14 text-center"
      >
        <div class="flex h-12 w-12 items-center justify-center rounded-full bg-red-50 text-red-600">
          <AlertCircle :size="24" />
        </div>

        <h3 class="mt-3 text-sm font-semibold text-slate-900">
          Unable to load dashboard records
        </h3>

        <p class="mt-1 max-w-md text-sm text-slate-500">
          {{ errorMessage }}
        </p>

        <button
          type="button"
          class="mt-5 inline-flex items-center gap-2 rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white shadow-xs transition hover:bg-blue-700"
          @click="loadDashboardData(false)"
        >
          <RefreshCw :size="15" />
          <span>Try Again</span>
        </button>
      </div>

      <!-- Empty State -->
      <div
        v-else-if="recentPPMPs.length === 0"
        class="flex flex-col items-center justify-center px-6 py-16 text-center"
      >
        <div class="flex h-14 w-14 items-center justify-center rounded-2xl bg-slate-50 text-slate-400 ring-1 ring-inset ring-slate-200/80">
          <ClipboardList :size="28" />
        </div>

        <h3 class="mt-4 text-sm font-semibold text-slate-900">
          No submitted PPMP records yet
        </h3>

        <p class="mt-1 max-w-sm text-sm text-slate-500">
          Once units finalize and submit their procurement plans, the latest submissions will appear here.
        </p>
      </div>

      <!-- Data Table -->
      <div v-else class="overflow-x-auto">
        <table class="w-full border-collapse text-left text-sm">
          <thead>
            <tr class="border-b border-slate-200/80 bg-slate-50/70 text-[11px] font-semibold uppercase tracking-wider text-slate-500">
              <th class="px-6 py-3.5">PPMP Reference & Unit</th>
              <th class="px-4 py-3.5">Planning Year</th>
              <th class="px-4 py-3.5 text-right">Items</th>
              <th class="px-4 py-3.5 text-right">Estimated Budget</th>
              <th class="px-4 py-3.5">Status</th>
              <th class="px-4 py-3.5">Submitted</th>
              <th class="w-10 px-4 py-3.5"><span class="sr-only">Open</span></th>
            </tr>
          </thead>

          <tbody class="divide-y divide-slate-100">
            <tr
              v-for="ppmp in recentPPMPs"
              :key="ppmp.ppmpId"
              tabindex="0"
              role="button"
              class="group cursor-pointer transition-colors hover:bg-blue-50/40 focus:bg-blue-50/40 focus:outline-none"
              @click="handleRowClick(ppmp.ppmpId)"
              @keydown.enter="handleRowClick(ppmp.ppmpId)"
            >
              <!-- Reference + Unit grouped for stronger scannability -->
              <td class="px-6 py-4">
                <div class="flex items-center gap-3">
                  <div class="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-slate-100 text-slate-500 transition-colors group-hover:bg-blue-100/70 group-hover:text-blue-600">
                    <FileText :size="17" />
                  </div>
                  <div class="min-w-0">
                    <p class="truncate font-semibold text-slate-900 group-hover:text-blue-700">
                      {{ ppmp.ppmpReference }}
                    </p>
                    <p class="mt-0.5 flex items-center gap-1 truncate text-xs text-slate-500">
                      <Building2 :size="12" class="shrink-0 text-slate-400" />
                      <span class="truncate">{{ ppmp.departmentName }}</span>
                    </p>
                  </div>
                </div>
              </td>

              <!-- Planning Year -->
              <td class="whitespace-nowrap px-4 py-4">
                <span class="inline-flex items-center gap-1.5 rounded-md bg-slate-100/80 px-2.5 py-1 text-xs font-medium text-slate-700 tabular-nums">
                  <Calendar :size="12" class="text-slate-400" />
                  FY {{ ppmp.planningYear }}
                </span>
              </td>

              <!-- Item Count (Right-aligned tabular) -->
              <td class="whitespace-nowrap px-4 py-4 text-right font-medium text-slate-700 tabular-nums">
                {{ ppmp.itemCount.toLocaleString('en-PH') }}
              </td>

              <!-- Estimated Budget (Right-aligned tabular) -->
              <td class="whitespace-nowrap px-4 py-4 text-right font-semibold text-slate-900 tabular-nums">
                {{ formatCurrency(ppmp.estimatedBudget) }}
              </td>

              <!-- Status Pill with Dot -->
              <td class="whitespace-nowrap px-4 py-4">
                <span
                  :class="[
                    'inline-flex items-center gap-1.5 rounded-full px-2.5 py-1 text-xs font-medium ring-1 ring-inset',
                    getStatusMeta(ppmp.status).pill,
                  ]"
                >
                  <span
                    :class="[
                      'h-1.5 w-1.5 rounded-full',
                      getStatusMeta(ppmp.status).dot,
                    ]"
                  />
                  {{ ppmp.status }}
                </span>
              </td>

              <!-- Submitted Date -->
              <td class="whitespace-nowrap px-4 py-4 text-xs text-slate-500 tabular-nums">
                {{ formatDate(ppmp.submittedAt) }}
              </td>

              <!-- Row Action Chevron -->
              <td class="whitespace-nowrap px-4 py-4 text-right text-slate-400">
                <ChevronRight
                  :size="16"
                  class="inline-block transition-transform group-hover:translate-x-0.5 group-hover:text-blue-600"
                />
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>
  </div>
</template>