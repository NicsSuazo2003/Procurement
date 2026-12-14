<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { RouterLink, useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import PPMPConfirmModal from '@/features/ppmp-app/components/PPMPConfirmModal.vue'
import { ppmpApiService, type PBDCReconciliationRequest } from '@/features/ppmp-app/services/ppmpApiService'
import type { PPMPDetailApi, PPMPListApi } from '@/features/ppmp-app/models/ppmp-api.types'
import { formatPHP, getPPMPStatusStyle } from '@/shared/utilities/ppmpUiHelpers'

const ppmpList = ref<PPMPListApi[]>([])
const selectedPPMPId = ref<number | null>(null)
const selectedPPMP = ref<PPMPDetailApi | null>(null)
const isLoading = ref(false)
const isSaving = ref(false)
const message = ref('')
const error = ref('')

const reconciliation = ref<PBDCReconciliationRequest>({
  ppmpNumber: null,
  isAddendum: false,
  planType: 'Indicative',
  pbdcRecordNumber: null,
  approvedWFPBudget: 0,
  pbdcStatus: 'Submitted',
  remarks: null,
})

const route = useRoute()
const authStore = useAuthStore()
const canReconcile = computed(() =>
  authStore.hasRole('PBDC'),
)

const eligiblePPMPs = computed(() =>
  ppmpList.value.filter(ppmp =>
    ppmp.status === 'Reviewed' ||
    ppmp.status === 'Approved by PBDC' ||
    ppmp.status === 'Returned by PBDC'),
)

function validPBDCStatus(status: string): PBDCReconciliationRequest['pbdcStatus'] {
  switch (status) {
    case 'Reviewed':
    case 'Approved':
    case 'Returned':
      return status
    default:
      return 'Submitted'
  }
}

async function load(): Promise<void> {
  isLoading.value = true
  error.value = ''
  try {
    const firstPage = await ppmpApiService.getPaged({ page: 1, pageSize: 100 })
    ppmpList.value = firstPage.items
    for (let page = 2; page <= firstPage.totalPages; page++) {
      const nextPage = await ppmpApiService.getPaged({ page, pageSize: 100 })
      ppmpList.value.push(...nextPage.items)
    }
  } catch (err) {
    error.value = err instanceof Error ? err.message : 'Unable to load planning records.'
  } finally {
    isLoading.value = false
  }
}

async function selectPPMP(id: number): Promise<void> {
  error.value = ''
  try {
    selectedPPMPId.value = id
    selectedPPMP.value = await ppmpApiService.getById(id)
    reconciliation.value = {
      ppmpNumber: selectedPPMP.value.ppmpNumber,
      isAddendum: selectedPPMP.value.isAddendum ?? false,
      planType: selectedPPMP.value.planType,
      pbdcRecordNumber: selectedPPMP.value.pbdcRecordNumber,
      approvedWFPBudget:
        selectedPPMP.value.approvedWFPBudget != null &&
        selectedPPMP.value.approvedWFPBudget > 0
          ? selectedPPMP.value.approvedWFPBudget
          : selectedPPMP.value.estimatedBudget,
      pbdcStatus:
        selectedPPMP.value.status === 'Reviewed' &&
        (selectedPPMP.value.pbdcStatus === 'Not Submitted' ||
          selectedPPMP.value.pbdcStatus === 'Submitted')
          ? 'Approved'
          : validPBDCStatus(selectedPPMP.value.pbdcStatus),
      remarks: selectedPPMP.value.pbdcRemarks,
    }
  } catch (err) {
    error.value = err instanceof Error ? err.message : 'Unable to load PPMP details.'
  }
}

const pendingConfirm = ref<{
  title: string
  description: string
  confirmLabel: string
  details?: string[]
  run: () => Promise<void>
} | null>(null)

function requestReconcile(): void {
  if (!selectedPPMPId.value || !selectedPPMP.value || isSaving.value) return
  const statusLabel = reconciliation.value.pbdcStatus
  pendingConfirm.value = {
    title:
      statusLabel === 'Approved'
        ? 'Approve WFP Reconciliation'
        : 'Save PBDC / WFP Reconciliation',
    description:
      statusLabel === 'Approved'
        ? `Approve ${selectedPPMP.value.ppmpReference} against WFP so it becomes ready for APP consolidation?`
        : `Save PBDC reconciliation status (${statusLabel}) for ${selectedPPMP.value.ppmpReference}?`,
    confirmLabel: statusLabel === 'Approved' ? 'Confirm & Approve' : 'Confirm & Save',
    details: [
      `PPMP: ${selectedPPMP.value.ppmpReference}`,
      `Unit: ${selectedPPMP.value.endUserUnitName || selectedPPMP.value.departmentName}`,
      `Approved WFP Budget: ${formatPHP(Number(reconciliation.value.approvedWFPBudget || 0))}`,
      `PBDC Decision: ${statusLabel}`,
    ],
    run: executeReconcile,
  }
}

async function executeReconcile(): Promise<void> {
  if (!selectedPPMPId.value) return
  isSaving.value = true
  error.value = ''
  message.value = ''
  try {
    selectedPPMP.value = await ppmpApiService.reconcilePBDC(selectedPPMPId.value, reconciliation.value)
    await load()
    message.value = reconciliation.value.pbdcStatus === 'Approved'
      ? 'WFP reconciliation approved; PPMP advanced to Approved by PBDC.'
      : 'PBDC/WFP reconciliation saved.'
  } catch (err) {
    error.value = err instanceof Error ? err.message : 'Unable to save reconciliation.'
  } finally {
    isSaving.value = false
  }
}

function requestQuickApproveWFP(ppmp: PPMPListApi): void {
  if (!canReconcile.value || isSaving.value) return
  pendingConfirm.value = {
    title: 'Approve WFP Match',
    description: `Approve ${ppmp.ppmpReference} matching its full estimated budget against WFP and advance it for APP consolidation?`,
    confirmLabel: 'Confirm & Approve WFP',
    details: [
      `PPMP: ${ppmp.ppmpReference}`,
      `Unit: ${ppmp.endUserUnitName || ppmp.departmentName}`,
      `Approved WFP Budget: ${formatPHP(ppmp.estimatedBudget)}`,
    ],
    run: () => executeQuickApproveWFP(ppmp),
  }
}

async function executeQuickApproveWFP(ppmp: PPMPListApi): Promise<void> {
  if (!canReconcile.value || isSaving.value) return
  isSaving.value = true
  error.value = ''
  message.value = ''
  try {
    selectedPPMPId.value = ppmp.ppmpId
    selectedPPMP.value = await ppmpApiService.reconcilePBDC(ppmp.ppmpId, {
      ppmpNumber: ppmp.ppmpNumber,
      isAddendum: ppmp.isAddendum ?? false,
      planType: ppmp.planType,
      pbdcRecordNumber: ppmp.pbdcRecordNumber,
      approvedWFPBudget: ppmp.estimatedBudget,
      pbdcStatus: 'Approved',
      remarks: null,
    })
    await load()
    message.value = `${ppmp.ppmpReference} approved against WFP (${formatPHP(ppmp.estimatedBudget)}) and ready for APP consolidation.`
  } catch (err) {
    error.value = err instanceof Error ? err.message : 'Unable to approve WFP reconciliation.'
  } finally {
    isSaving.value = false
  }
}

async function confirmPendingReconciliation(): Promise<void> {
  if (!pendingConfirm.value) return
  const action = pendingConfirm.value
  pendingConfirm.value = null
  await action.run()
}

onMounted(async () => {
  await load()
  const requestedId = Number(route.query.ppmpId)
  if (
    Number.isInteger(requestedId) &&
    requestedId > 0 &&
    eligiblePPMPs.value.some(ppmp => ppmp.ppmpId === requestedId)
  ) {
    await selectPPMP(requestedId)
  }
})
</script>

<template>
  <main class="mx-auto max-w-5xl space-y-6">
    <div class="flex flex-wrap items-start justify-between gap-4">
      <div>
        <h1 class="text-2xl font-bold tracking-tight text-slate-900">PBDC / WFP Reconciliation</h1>
        <p class="mt-1 text-sm text-slate-500">
          Verify reviewed PPMPs against the official Work and Financial Plan (WFP) before APP consolidation.
        </p>
      </div>
      <RouterLink
        v-if="authStore.hasAnyRole(['Procurement Staff', 'System Administrator'])"
        to="/app"
        class="drmc-btn-secondary px-4 py-2 text-xs"
      >
        Go to Annual Procurement Plans
      </RouterLink>
    </div>

    <div v-if="message" role="status" aria-live="polite" class="rounded-xl border border-emerald-200 bg-emerald-50 p-4 text-sm font-medium text-emerald-900">{{ message }}</div>
    <div v-if="error" role="alert" aria-live="assertive" class="rounded-xl border border-red-200 bg-red-50 p-4 text-sm font-medium text-red-900">{{ error }}</div>

    <div class="rounded-xl border border-blue-200/80 bg-blue-50/70 px-4 py-3 text-xs text-blue-950">
      <p class="font-semibold">How to complete PBDC / WFP Reconciliation:</p>
      <p class="mt-1 text-blue-900">
        1. Click <strong>Reconcile</strong> on a <strong>Reviewed</strong> PPMP below.
        2. Confirm the <strong>Approved WFP Budget (PhP)</strong>.
        3. Click <strong>Approve PBDC</strong> — Procurement Staff can then add it to the Annual Procurement Plan (APP).
      </p>
    </div>

    <!-- PBDC QUEUE TABLE -->
    <section class="drmc-card overflow-hidden">
      <div class="flex flex-wrap items-center justify-between gap-2 border-b border-slate-200/80 bg-slate-50/70 px-6 py-4">
        <div>
          <h2 class="text-base font-semibold text-slate-900">PBDC Reconciliation Queue</h2>
          <p class="mt-0.5 text-xs text-slate-500">
            {{ eligiblePPMPs.length }} reviewed or PBDC-reconciled PPMP(s) available
          </p>
        </div>
        <button
          type="button"
          :disabled="isLoading"
          class="drmc-btn-secondary px-3.5 py-2 text-xs"
          @click="load"
        >
          {{ isLoading ? 'Refreshing...' : 'Refresh Queue' }}
        </button>
      </div>

      <div v-if="eligiblePPMPs.length === 0" class="p-10 text-center text-sm text-slate-500">
        No PPMPs have completed Procurement Review yet. Reviewed PPMPs will appear here for WFP deliberation.
      </div>

      <div v-else class="overflow-x-auto">
        <table class="w-full text-left text-xs">
          <thead class="border-b border-slate-200 bg-slate-50/80 text-[11px] font-semibold uppercase tracking-wider text-slate-600">
            <tr>
              <th class="px-5 py-3">PPMP Reference</th>
              <th class="px-5 py-3">Unit</th>
              <th class="px-5 py-3">Plan Type</th>
              <th class="px-5 py-3 text-right">Estimated Budget</th>
              <th class="px-5 py-3">Status</th>
              <th class="px-5 py-3 text-right">Actions</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100">
            <tr
              v-for="item in eligiblePPMPs"
              :key="item.ppmpId"
              :class="selectedPPMPId === item.ppmpId ? 'bg-brand-50/40' : 'hover:bg-slate-50/70'"
            >
              <td class="whitespace-nowrap px-5 py-3.5 font-semibold text-brand-700">
                <RouterLink :to="{ name: 'ppmp-details', params: { id: item.ppmpId } }" class="hover:underline">
                  {{ item.ppmpReference }}
                </RouterLink>
                <p v-if="item.ppmpNumber" class="mt-0.5 font-mono text-[11px] font-normal text-slate-500">
                  {{ item.ppmpNumber }}
                </p>
              </td>
              <td class="px-5 py-3.5 font-medium text-slate-800">
                {{ item.endUserUnitName || item.departmentName }}
              </td>
              <td class="whitespace-nowrap px-5 py-3.5 text-slate-600">
                {{ item.planType }}
                <span v-if="item.isAddendum" class="ml-1 rounded bg-slate-100 px-1.5 py-0.5 text-[10px] font-semibold text-slate-700">Addendum</span>
              </td>
              <td class="whitespace-nowrap px-5 py-3.5 text-right font-bold text-slate-900 tabular-nums">
                {{ formatPHP(item.estimatedBudget) }}
              </td>
              <td class="whitespace-nowrap px-5 py-3.5">
                <span
                  :class="[
                    'inline-flex items-center gap-1.5 rounded-full px-2.5 py-0.5 text-[11px] font-medium ring-1 ring-inset',
                    getPPMPStatusStyle(item.status).pill,
                  ]"
                >
                  <span :class="['h-1.5 w-1.5 rounded-full', getPPMPStatusStyle(item.status).dot]" />
                  {{ item.status }}
                </span>
              </td>
              <td class="whitespace-nowrap px-5 py-3.5 text-right">
                <div class="inline-flex items-center gap-2">
                  <button
                    type="button"
                    class="drmc-btn-secondary px-2.5 py-1.5 text-xs"
                    @click="selectPPMP(item.ppmpId)"
                  >
                    {{ selectedPPMPId === item.ppmpId ? 'Selected' : 'Inspect / Return' }}
                  </button>
                  <button
                    v-if="canReconcile && (item.status === 'Reviewed' || item.status === 'Returned by PBDC')"
                    type="button"
                    :disabled="isSaving"
                    class="drmc-btn-primary px-2.5 py-1.5 text-xs"
                    @click="requestQuickApproveWFP(item)"
                  >
                    Approve WFP Match
                  </button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>

    <section class="drmc-card p-6">
      <div class="flex flex-wrap items-center justify-between gap-2 border-b border-slate-200/80 pb-4">
        <div>
          <h2 class="text-base font-semibold text-slate-900">PPMP Budget Deliberation</h2>
          <p class="mt-0.5 text-xs text-slate-500">
            {{ eligiblePPMPs.length }} reviewed or PBDC-reconciled PPMP(s) available
          </p>
        </div>
        <div v-if="selectedPPMP" class="text-right">
          <p class="text-[11px] font-semibold uppercase tracking-wider text-slate-600">PPMP Estimated Budget</p>
          <p class="text-sm font-bold text-slate-900 tabular-nums">{{ formatPHP(selectedPPMP.estimatedBudget) }}</p>
        </div>
      </div>

      <div class="mt-5 grid gap-4 md:grid-cols-2">
        <label class="text-xs font-semibold text-slate-700">PPMP
          <select
            v-model="selectedPPMPId"
            :disabled="isLoading"
            class="drmc-input mt-1.5"
            @change="selectedPPMPId && selectPPMP(selectedPPMPId)"
          >
            <option :value="null">Select PPMP</option>
            <option v-for="ppmp in eligiblePPMPs" :key="ppmp.ppmpId" :value="ppmp.ppmpId">
              {{ ppmp.ppmpReference }} - {{ ppmp.endUserUnitName || ppmp.departmentName }} ({{ ppmp.status }})
            </option>
          </select>
        </label>

        <label class="text-xs font-semibold text-slate-700">PPMP Number (HOP-QR-PRO-001)
          <input
            v-model="reconciliation.ppmpNumber"
            :disabled="!selectedPPMP"
            placeholder="Auto-generated on approval if blank"
            class="drmc-input mt-1.5 disabled:cursor-not-allowed disabled:bg-slate-50"
          />
        </label>

        <label class="text-xs font-semibold text-slate-700">Plan Type
          <select
            v-model="reconciliation.planType"
            :disabled="!selectedPPMP"
            class="drmc-input mt-1.5 disabled:cursor-not-allowed disabled:bg-slate-50"
          >
            <option>Indicative</option>
            <option>Final</option>
          </select>
        </label>

        <label class="flex items-center gap-2 pt-6 text-xs font-semibold text-slate-700">
          <input
            v-model="reconciliation.isAddendum"
            type="checkbox"
            :disabled="!selectedPPMP"
            class="h-4 w-4 rounded border-slate-300"
          />
          Mark as PPMP Addendum (HOP-QR-PRO-001)
        </label>

        <label class="text-xs font-semibold text-slate-700">PBDC Record Number
          <input
            v-model="reconciliation.pbdcRecordNumber"
            :disabled="!selectedPPMP"
            placeholder="Auto-generated on approval if blank"
            class="drmc-input mt-1.5 disabled:cursor-not-allowed disabled:bg-slate-50"
          />
        </label>

        <label class="text-xs font-semibold text-slate-700">Approved WFP Budget (PhP)
          <input
            v-model.number="reconciliation.approvedWFPBudget"
            type="number"
            step="0.01"
            min="0"
            :disabled="!selectedPPMP"
            class="drmc-input mt-1.5 disabled:cursor-not-allowed disabled:bg-slate-50"
          />
        </label>

        <label class="text-xs font-semibold text-slate-700">PBDC Status
          <select
            v-model="reconciliation.pbdcStatus"
            :disabled="!selectedPPMP"
            class="drmc-input mt-1.5 disabled:cursor-not-allowed disabled:bg-slate-50"
          >
            <option>Submitted</option>
            <option>Reviewed</option>
            <option>Approved</option>
            <option>Returned</option>
          </select>
        </label>

        <label class="text-xs font-semibold text-slate-700 md:col-span-2">Remarks
          <textarea
            v-model="reconciliation.remarks"
            :disabled="!selectedPPMP"
            class="drmc-input mt-1.5 disabled:cursor-not-allowed disabled:bg-slate-50"
            rows="3"
          />
        </label>
      </div>

      <div class="mt-5 flex flex-wrap items-center justify-between gap-3">
        <RouterLink
          v-if="selectedPPMPId"
          :to="{ name: 'ppmp-details', params: { id: selectedPPMPId } }"
          class="drmc-btn-secondary px-4 py-2 text-xs"
        >
          View PPMP Details
        </RouterLink>
        <span v-else />

        <button
          v-if="canReconcile"
          type="button"
          class="drmc-btn-primary px-5 py-2.5 text-sm"
          :disabled="!selectedPPMPId || isSaving"
          @click="requestReconcile"
        >
          {{
            isSaving
              ? 'Saving...'
              : reconciliation.pbdcStatus === 'Approved'
                ? 'Approve WFP Reconciliation'
                : 'Save PBDC / WFP Reconciliation'
          }}
        </button>
      </div>
    </section>

    <PPMPConfirmModal
      :open="pendingConfirm !== null"
      :title="pendingConfirm?.title ?? ''"
      :description="pendingConfirm?.description ?? ''"
      :confirm-label="isSaving ? 'Saving...' : (pendingConfirm?.confirmLabel ?? 'Confirm')"
      :busy="isSaving"
      @cancel="pendingConfirm = null"
      @confirm="confirmPendingReconciliation"
    >
      <template v-if="pendingConfirm?.details?.length" #details>
        <div class="space-y-1">
          <p v-for="line in pendingConfirm.details" :key="line">{{ line }}</p>
        </div>
      </template>
    </PPMPConfirmModal>
  </main>
</template>
