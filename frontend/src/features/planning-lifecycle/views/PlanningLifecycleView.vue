<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { RouterLink, useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { ppmpApiService, type PBDCReconciliationRequest } from '@/features/ppmp-app/services/ppmpApiService'
import type { PPMPDetailApi, PPMPListApi } from '@/features/ppmp-app/models/ppmp-api.types'
import { formatPHP } from '@/shared/utilities/ppmpUiHelpers'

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
      ppmpNumber: selectedPPMP.value.ppmpNumber || selectedPPMP.value.ppmpReference,
      isAddendum: selectedPPMP.value.isAddendum ?? false,
      planType: selectedPPMP.value.planType,
      pbdcRecordNumber: selectedPPMP.value.pbdcRecordNumber,
      approvedWFPBudget:
        selectedPPMP.value.approvedWFPBudget != null &&
        selectedPPMP.value.approvedWFPBudget > 0
          ? selectedPPMP.value.approvedWFPBudget
          : selectedPPMP.value.estimatedBudget,
      pbdcStatus: validPBDCStatus(selectedPPMP.value.pbdcStatus),
      remarks: selectedPPMP.value.pbdcRemarks,
    }
  } catch (err) {
    error.value = err instanceof Error ? err.message : 'Unable to load PPMP details.'
  }
}

async function reconcile(): Promise<void> {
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
            placeholder="Assign PPMP No."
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
            placeholder="Enter the PBDC-assigned record number"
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
          @click="reconcile"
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
  </main>
</template>
