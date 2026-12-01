<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useAuthStore } from '@/stores/auth'
import { ppmpApiService, type PBDCReconciliationRequest } from '@/features/ppmp-app/services/ppmpApiService'
import type { PPMPDetailApi, PPMPListApi } from '@/features/ppmp-app/models/ppmp-api.types'
import { planningLifecycleApiService, type APPDetailApi, type APPListApi } from '../services/planningLifecycleApiService'

const ppmpList = ref<PPMPListApi[]>([])
const apps = ref<APPListApi[]>([])
const appDetails = ref<Record<number, APPDetailApi>>({})
const selectedPPMPId = ref<number | null>(null)
const selectedPPMP = ref<PPMPDetailApi | null>(null)
const isLoading = ref(false)
const message = ref('')
const error = ref('')

const reconciliation = ref<PBDCReconciliationRequest>({
  ppmpNumber: null,
  planType: 'Indicative',
  pbdcRecordNumber: null,
  approvedWFPBudget: 0,
  pbdcStatus: 'Submitted',
  remarks: null,
})

const appRemarks = ref('')
const recipientUnit = ref('')
const authStore = useAuthStore()
const canReconcile = computed(() =>
  authStore.hasAnyRole(['PBDC', 'Procurement Staff']),
)
const canPrepare = computed(() =>
  authStore.hasAnyRole([
    'Procurement Staff',
    'Bids and Awards Committee Secretariat',
  ]),
)
const canRecommend = computed(() =>
  authStore.hasAnyRole(['BAC', 'Bids and Awards Committee Chairperson']),
)
const canApprove = computed(() =>
  authStore.hasAnyRole(['Medical Center Chief', 'Head of the Procuring Entity']),
)
const canManageAPP = computed(() =>
  authStore.hasRole('Procurement Staff'),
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
    apps.value = await planningLifecycleApiService.getApps()
    appDetails.value = Object.fromEntries(
      await Promise.all(apps.value.map(async app => [
        app.appId,
        await planningLifecycleApiService.getApp(app.appId),
      ] as const)),
    )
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
      planType: selectedPPMP.value.planType,
      pbdcRecordNumber: selectedPPMP.value.pbdcRecordNumber,
      approvedWFPBudget: selectedPPMP.value.approvedWFPBudget ?? 0,
      pbdcStatus: validPBDCStatus(selectedPPMP.value.pbdcStatus),
      remarks: selectedPPMP.value.pbdcRemarks,
    }
  } catch (err) {
    error.value = err instanceof Error ? err.message : 'Unable to load PPMP details.'
  }
}

async function reconcile(): Promise<void> {
  if (!selectedPPMPId.value) return
  error.value = ''
  message.value = ''
  try {
    selectedPPMP.value = await ppmpApiService.reconcilePBDC(selectedPPMPId.value, reconciliation.value)
    await load()
    message.value = 'PBDC/WFP reconciliation saved.'
  } catch (err) {
    error.value = err instanceof Error ? err.message : 'Unable to save reconciliation.'
  }
}

async function performAPPAction(
  action: () => Promise<unknown>,
  successMessage: string,
): Promise<void> {
  error.value = ''
  message.value = ''
  try {
    await action()
    await load()
    message.value = successMessage
  } catch (err) {
    error.value = err instanceof Error ? err.message : 'Unable to update APP.'
  }
}

async function prepare(app: APPListApi): Promise<void> {
  await performAPPAction(
    () => planningLifecycleApiService.prepareAPP(app.appId),
    'APP prepared for BAC recommendation.',
  )
}

async function recommend(app: APPListApi): Promise<void> {
  await performAPPAction(
    () => planningLifecycleApiService.recommendAPP(app.appId),
    'APP recommended by BAC.',
  )
}

async function approve(app: APPListApi): Promise<void> {
  await performAPPAction(
    () => planningLifecycleApiService.approveAPP(app.appId),
    'APP approved by the Medical Center Chief.',
  )
}

async function revise(app: APPListApi): Promise<void> {
  await performAPPAction(
    () => planningLifecycleApiService.reviseAPP(app.appId, appRemarks.value),
    'APP marked for revision.',
  )
}

async function distribute(app: APPListApi): Promise<void> {
  if (!recipientUnit.value.trim()) {
    error.value = 'Recipient unit is required.'
    return
  }
  await performAPPAction(
    () => planningLifecycleApiService.distributeAPP(app.appId, recipientUnit.value, appRemarks.value),
    'APP distribution recorded.',
  )
}

async function acknowledge(distributionId: number): Promise<void> {
  await performAPPAction(
    () => planningLifecycleApiService.acknowledgeDistribution(distributionId),
    'APP distribution acknowledgment recorded.',
  )
}

onMounted(load)
</script>

<template>
  <main class="space-y-6 p-6">
    <h1 class="text-2xl font-bold text-slate-900">Planning Lifecycle</h1>

    <div v-if="message" class="rounded-lg border border-emerald-200 bg-emerald-50 p-3 text-sm text-emerald-800">{{ message }}</div>
    <div v-if="error" class="rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-800">{{ error }}</div>

    <section class="rounded-xl border border-slate-200 bg-white p-5">
      <h2 class="font-semibold">PBDC / WFP Reconciliation</h2>
      <div class="mt-4 grid gap-4 md:grid-cols-2">
        <label class="text-sm">PPMP
          <select v-model="selectedPPMPId" @change="selectedPPMPId && selectPPMP(selectedPPMPId)" class="mt-1 w-full rounded border p-2">
            <option :value="null">Select PPMP</option>
            <option v-for="ppmp in eligiblePPMPs" :key="ppmp.ppmpId" :value="ppmp.ppmpId">
              {{ ppmp.ppmpReference }} - {{ ppmp.departmentName }}
            </option>
          </select>
        </label>
        <label class="text-sm">PPMP Number
          <input v-model="reconciliation.ppmpNumber" class="mt-1 w-full rounded border p-2" />
        </label>
        <label class="text-sm">Plan Type
          <select v-model="reconciliation.planType" class="mt-1 w-full rounded border p-2">
            <option>Indicative</option>
            <option>Final</option>
          </select>
        </label>
        <label class="text-sm">PBDC Record Number
          <input v-model="reconciliation.pbdcRecordNumber" class="mt-1 w-full rounded border p-2" />
        </label>
        <label class="text-sm">Approved WFP Budget
          <input v-model.number="reconciliation.approvedWFPBudget" type="number" min="0" step="0.01" class="mt-1 w-full rounded border p-2" />
        </label>
        <label class="text-sm">PBDC Status
          <select v-model="reconciliation.pbdcStatus" class="mt-1 w-full rounded border p-2">
            <option>Submitted</option>
            <option>Reviewed</option>
            <option>Approved</option>
            <option>Returned</option>
          </select>
        </label>
        <label class="text-sm md:col-span-2">Remarks
          <textarea v-model="reconciliation.remarks" class="mt-1 w-full rounded border p-2" rows="3"></textarea>
        </label>
      </div>
      <button v-if="canReconcile" type="button" class="mt-4 rounded-lg bg-emerald-700 px-4 py-2 text-sm font-medium text-white" :disabled="!selectedPPMPId" @click="reconcile">
        Save PBDC / WFP Reconciliation
      </button>
    </section>

    <section class="rounded-xl border border-slate-200 bg-white p-5">
      <h2 class="font-semibold">APP Approval and Distribution</h2>
      <div class="mt-3 grid gap-3 md:grid-cols-2">
        <input v-model="appRemarks" class="rounded border p-2 text-sm" placeholder="APP remarks" />
        <input v-model="recipientUnit" class="rounded border p-2 text-sm" placeholder="Recipient unit (MMS, FMO, Accounting, Budget)" />
      </div>
      <div v-if="apps.length === 0" class="mt-4 text-sm text-slate-500">No APP records.</div>
      <div v-for="app in apps" :key="app.appId" class="mt-4 rounded-lg border p-4">
        <div class="font-medium">{{ app.appReference }}</div>
        <div class="mt-1 text-sm text-slate-600">{{ app.appType }} (Revision {{ app.revisionNo }}) / {{ app.status }} / ₱{{ app.totalEstimatedBudget.toLocaleString() }}</div>
        <div class="mt-3 flex flex-wrap gap-2">
          <button v-if="canPrepare && app.status === 'Draft'" class="rounded border px-3 py-2 text-sm" @click="prepare(app)">Prepare APP</button>
          <button v-if="canRecommend && app.status === 'Prepared'" class="rounded border px-3 py-2 text-sm" @click="recommend(app)">BAC Recommend</button>
          <button v-if="canApprove && app.status === 'Recommended'" class="rounded border px-3 py-2 text-sm" @click="approve(app)">MCC Approve</button>
          <button v-if="canManageAPP && app.status === 'Approved'" class="rounded border px-3 py-2 text-sm" @click="revise(app)">Start Revision</button>
          <button v-if="canManageAPP && app.status === 'Approved'" class="rounded border px-3 py-2 text-sm" @click="distribute(app)">Record Distribution</button>
        </div>
        <ul v-if="appDetails[app.appId]?.distributions.length" class="mt-3 space-y-2 text-sm">
          <li v-for="distribution in (appDetails[app.appId]?.distributions ?? [])" :key="distribution.appDistributionId" class="flex items-center justify-between gap-2">
            <span>{{ distribution.recipientUnit }} — {{ distribution.acknowledgedAt ? 'Acknowledged' : 'Awaiting acknowledgment' }}</span>
            <button v-if="!distribution.acknowledgedAt" class="rounded border px-2 py-1" @click="acknowledge(distribution.appDistributionId)">Acknowledge</button>
          </li>
        </ul>
      </div>
    </section>
  </main>
</template>
