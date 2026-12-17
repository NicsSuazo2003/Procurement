<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { AlertTriangle, CheckCircle2, FolderKanban, Info, X } from '@lucide/vue'

import { procurementProjectApiService } from '../services/procurementProjectApiService'
import type {
  EligiblePurchaseRequest,
  ProcurementProjectDetail,
} from '../models/procurement-project.types'
import { usePlanningOptions } from '@/features/ppmp-app/composables/usePlanningOptions'
import { formatPHP } from '@/shared/utilities/ppmpUiHelpers'

const props = defineProps<{
  open: boolean
}>()

const emit = defineEmits<{
  close: []
  created: [project: ProcurementProjectDetail]
}>()

const isLoading = ref(false)
const isSubmitting = ref(false)
const errorMessage = ref('')
const eligiblePRs = ref<EligiblePurchaseRequest[]>([])
const selectedPRIds = ref<number[]>([])
const projectTitle = ref('')
const projectClassification = ref<'Goods' | 'Infrastructure' | 'Consulting Services'>('Goods')
const modeOfProcurement = ref('Public Bidding')
const forcePreProcurement = ref(false)
const showConfirmStep = ref(false)

const { procurementModes } = usePlanningOptions()

const selectedPRs = computed(() =>
  eligiblePRs.value.filter(pr => selectedPRIds.value.includes(pr.purchaseRequestId)),
)

const totalABC = computed(() =>
  selectedPRs.value.reduce((sum, pr) => sum + pr.totalEstimatedCost, 0),
)

const preProcThreshold = computed(() => {
  if (projectClassification.value === 'Infrastructure') return 10_000_000
  if (projectClassification.value === 'Consulting Services') return 2_000_000
  return 5_000_000
})

const executionTrack = computed<'Competitive Bidding' | 'Alternative Mode'>(() => {
  const lower = modeOfProcurement.value.toLowerCase()
  return lower.includes('public bidding') || lower.includes('competitive bidding')
    ? 'Competitive Bidding'
    : 'Alternative Mode'
})

const isMandatoryPreProc = computed(
  () => executionTrack.value === 'Competitive Bidding' && totalABC.value > preProcThreshold.value,
)

const willRequirePreProc = computed(
  () => isMandatoryPreProc.value || forcePreProcurement.value,
)

function togglePR(pr: EligiblePurchaseRequest): void {
  errorMessage.value = ''
  const idx = selectedPRIds.value.indexOf(pr.purchaseRequestId)
  if (idx >= 0) {
    selectedPRIds.value.splice(idx, 1)
    return
  }

  // Enforce same planning year across linked PRs
  const firstSelected = selectedPRs.value[0]
  if (firstSelected && firstSelected.planningYearId !== pr.planningYearId) {
    errorMessage.value = `All selected PRs must belong to FY ${firstSelected.planningYear}.`
    return
  }

  selectedPRIds.value.push(pr.purchaseRequestId)

  if (!projectTitle.value.trim()) {
    projectTitle.value = `Procurement of ${pr.purpose}`.slice(0, 280)
  }
  if (selectedPRIds.value.length === 1 && pr.primaryModeOfProcurement) {
    modeOfProcurement.value = pr.primaryModeOfProcurement
  }
}

async function loadOptions(): Promise<void> {
  isLoading.value = true
  errorMessage.value = ''
  try {
    eligiblePRs.value = await procurementProjectApiService.getEligiblePRs()
  } catch (err) {
    errorMessage.value =
      err instanceof Error ? err.message : 'Unable to load eligible Approved Purchase Requests.'
  } finally {
    isLoading.value = false
  }
}

function requestCreate(): void {
  errorMessage.value = ''
  if (selectedPRIds.value.length === 0) {
    errorMessage.value = 'Please select at least one HoPE-Approved Purchase Request.'
    return
  }
  if (!projectTitle.value.trim()) {
    errorMessage.value = 'Please enter a clear Project Title.'
    return
  }
  showConfirmStep.value = true
}

async function confirmCreate(): Promise<void> {
  isSubmitting.value = true
  errorMessage.value = ''
  try {
    const created = await procurementProjectApiService.create({
      projectTitle: projectTitle.value.trim(),
      projectClassification: projectClassification.value,
      modeOfProcurement: modeOfProcurement.value,
      forcePreProcurement: forcePreProcurement.value,
      purchaseRequestIds: selectedPRIds.value,
    })
    showConfirmStep.value = false
    emit('created', created)
  } catch (err) {
    showConfirmStep.value = false
    errorMessage.value =
      err instanceof Error ? err.message : 'Unable to create Procurement Project.'
  } finally {
    isSubmitting.value = false
  }
}

watch(
  () => props.open,
  isOpen => {
    if (isOpen) {
      selectedPRIds.value = []
      projectTitle.value = ''
      projectClassification.value = 'Goods'
      modeOfProcurement.value = 'Public Bidding'
      forcePreProcurement.value = false
      showConfirmStep.value = false
      void loadOptions()
    }
  },
)
</script>

<template>
  <div
    v-if="open"
    class="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs"
    @click.self="emit('close')"
  >
    <div class="flex max-h-[92vh] w-full max-w-3xl flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-2xl">
      <!-- Header -->
      <div class="flex items-center justify-between border-b border-slate-200 px-6 py-4">
        <div class="flex items-center gap-3">
          <div class="flex h-10 w-10 items-center justify-center rounded-xl bg-brand-50 text-brand-700">
            <FolderKanban :size="20" />
          </div>
          <div>
            <h2 class="text-lg font-bold text-slate-900">
              Create Procurement Project from Approved PR
            </h2>
            <p class="text-xs text-slate-500">
              Link one or more HoPE-Approved Purchase Requests (with ALOBS) to route into Pre-Procurement &amp; Execution.
            </p>
          </div>
        </div>
        <button
          type="button"
          class="rounded-lg p-1.5 text-slate-400 hover:bg-slate-100 hover:text-slate-700"
          @click="emit('close')"
        >
          <X :size="18" />
        </button>
      </div>

      <!-- Body -->
      <div class="flex-1 space-y-5 overflow-y-auto p-6">
        <div
          v-if="errorMessage"
          class="flex items-start gap-2.5 rounded-xl border border-red-200 bg-red-50 p-3.5 text-sm text-red-800"
        >
          <AlertTriangle :size="18" class="mt-0.5 shrink-0" />
          <span>{{ errorMessage }}</span>
        </div>

        <!-- Confirmation Step -->
        <div v-if="showConfirmStep" class="space-y-4 rounded-xl border border-brand-200 bg-brand-50/50 p-5">
          <h3 class="text-base font-bold text-slate-900">Confirm New Procurement Project</h3>
          <p class="text-sm text-slate-600">
            Please review the project details before creating. Linked PRs will be assigned to this project.
          </p>
          <dl class="grid grid-cols-1 gap-3 rounded-xl bg-white p-4 text-sm sm:grid-cols-2">
            <div class="sm:col-span-2">
              <dt class="text-[11px] font-semibold uppercase text-slate-500">Project Title</dt>
              <dd class="mt-0.5 font-semibold text-slate-900">{{ projectTitle }}</dd>
            </div>
            <div>
              <dt class="text-[11px] font-semibold uppercase text-slate-500">Linked PR(s)</dt>
              <dd class="mt-0.5 font-semibold text-slate-900">
                {{ selectedPRs.map(p => p.prNumber).join(', ') }}
              </dd>
            </div>
            <div>
              <dt class="text-[11px] font-semibold uppercase text-slate-500">Total Approved Budget (ABC)</dt>
              <dd class="mt-0.5 font-bold text-brand-700">{{ formatPHP(totalABC) }}</dd>
            </div>
            <div>
              <dt class="text-[11px] font-semibold uppercase text-slate-500">Mode &amp; Track</dt>
              <dd class="mt-0.5 font-medium text-slate-900">{{ modeOfProcurement }} ({{ executionTrack }})</dd>
            </div>
            <div>
              <dt class="text-[11px] font-semibold uppercase text-slate-500">Initial Stage</dt>
              <dd class="mt-0.5 font-semibold text-amber-800">
                {{ willRequirePreProc ? 'For Pre-Procurement Conference' : 'Ready for Execution (Below Threshold)' }}
              </dd>
            </div>
          </dl>
        </div>

        <!-- Form Step -->
        <template v-else>
          <!-- Step 1: Select Approved PRs -->
          <div class="space-y-2.5">
            <label class="block text-xs font-bold uppercase tracking-wider text-slate-600">
              Step 1 — Select HoPE-Approved Purchase Request(s) <span class="text-red-500">*</span>
            </label>

            <div v-if="isLoading" class="rounded-xl border border-slate-200 p-8 text-center text-sm text-slate-500">
              Loading eligible HoPE-Approved Purchase Requests...
            </div>

            <div
              v-else-if="eligiblePRs.length === 0"
              class="rounded-xl border border-amber-200 bg-amber-50 p-5 text-sm text-amber-900"
            >
              <p class="font-semibold">No eligible HoPE-Approved Purchase Requests found.</p>
              <p class="mt-1 text-xs text-amber-800">
                A Purchase Request must first be certified with an <strong>ALOBS Number</strong> and <strong>Approved by the HoPE (MCC II)</strong> before it can become a Procurement Project.
              </p>
            </div>

            <div v-else class="max-h-56 space-y-2 overflow-y-auto pr-1">
              <button
                v-for="pr in eligiblePRs"
                :key="pr.purchaseRequestId"
                type="button"
                class="flex w-full items-start justify-between gap-3 rounded-xl border p-3.5 text-left transition"
                :class="
                  selectedPRIds.includes(pr.purchaseRequestId)
                    ? 'border-brand-600 bg-brand-50/60 ring-1 ring-brand-600/30'
                    : 'border-slate-200 bg-white hover:border-slate-300 hover:bg-slate-50'
                "
                @click="togglePR(pr)"
              >
                <div class="min-w-0 flex-1 space-y-1">
                  <div class="flex flex-wrap items-center gap-2">
                    <span class="font-bold text-slate-900">{{ pr.prNumber }}</span>
                    <span class="rounded-full bg-slate-100 px-2 py-0.5 text-[11px] font-semibold text-slate-700">
                      FY {{ pr.planningYear }}
                    </span>
                    <span v-if="pr.alobsNumber" class="rounded-full bg-emerald-50 px-2 py-0.5 text-[11px] font-semibold text-emerald-700">
                      ALOBS: {{ pr.alobsNumber }}
                    </span>
                  </div>
                  <p class="truncate text-xs text-slate-600">
                    {{ pr.departmentName }} · {{ pr.purpose }}
                  </p>
                  <p class="text-[11px] text-slate-500">
                    {{ pr.itemCount }} item(s) · Fund: {{ pr.fundSource || 'GAA' }} · Mode: {{ pr.primaryModeOfProcurement || 'Public Bidding' }}
                  </p>
                </div>
                <div class="text-right">
                  <p class="text-sm font-bold text-brand-700 tabular-nums">{{ formatPHP(pr.totalEstimatedCost) }}</p>
                  <span
                    v-if="selectedPRIds.includes(pr.purchaseRequestId)"
                    class="mt-1 inline-flex items-center gap-1 text-[11px] font-semibold text-brand-700"
                  >
                    <CheckCircle2 :size="13" /> Selected
                  </span>
                </div>
              </button>
            </div>
          </div>

          <!-- Step 2: Project Setup -->
          <div class="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <div class="sm:col-span-2">
              <label class="mb-1 block text-xs font-bold uppercase tracking-wider text-slate-600">
                Step 2 — Procurement Project Title <span class="text-red-500">*</span>
              </label>
              <input
                v-model="projectTitle"
                type="text"
                maxlength="300"
                placeholder="e.g., Procurement of FY 2027 Office Supplies for Internal Control Office"
                class="drmc-input text-sm"
              />
            </div>

            <div>
              <label class="mb-1 block text-xs font-semibold text-slate-700">
                Classification (RA 12009 Threshold)
              </label>
              <select v-model="projectClassification" class="drmc-input bg-white text-sm">
                <option value="Goods">Goods (Pre-Proc Mandatory &gt; ₱5,000,000)</option>
                <option value="Infrastructure">Infrastructure (Pre-Proc Mandatory &gt; ₱10,000,000)</option>
                <option value="Consulting Services">Consulting Services (Pre-Proc Mandatory &gt; ₱2,000,000)</option>
              </select>
            </div>

            <div>
              <label class="mb-1 block text-xs font-semibold text-slate-700">
                Mode of Procurement
              </label>
              <select v-model="modeOfProcurement" class="drmc-input bg-white text-sm">
                <option v-for="m in procurementModes" :key="m" :value="m">{{ m }}</option>
              </select>
            </div>
          </div>

          <!-- Live Threshold Check Box -->
          <div
            v-if="selectedPRIds.length > 0"
            class="rounded-xl border p-4 text-xs"
            :class="
              willRequirePreProc
                ? 'border-amber-200 bg-amber-50/80 text-amber-950'
                : 'border-sky-200 bg-sky-50/80 text-sky-950'
            "
          >
            <div class="flex items-start gap-2.5">
              <Info :size="16" class="mt-0.5 shrink-0" />
              <div class="space-y-1.5">
                <p class="font-bold">
                  Combined ABC: {{ formatPHP(totalABC) }} · Track: {{ executionTrack }}
                </p>
                <p v-if="isMandatoryPreProc">
                  <strong>Pre-Procurement Conference is MANDATORY</strong> under RA 12009 (ABC exceeds {{ formatPHP(preProcThreshold) }} for {{ projectClassification }}).
                </p>
                <p v-else>
                  Pre-Procurement Conference is <strong>optional</strong> (below {{ formatPHP(preProcThreshold) }} threshold or Alternative Mode). The project will go straight to <strong>Ready for Execution</strong> unless you check the box below.
                </p>
                <label v-if="!isMandatoryPreProc" class="inline-flex items-center gap-2 pt-1 font-semibold text-slate-800">
                  <input v-model="forcePreProcurement" type="checkbox" class="h-4 w-4 rounded border-slate-300" />
                  Require Pre-Procurement Conference anyway (BAC discretion)
                </label>
              </div>
            </div>
          </div>
        </template>
      </div>

      <!-- Footer -->
      <div class="flex items-center justify-end gap-2.5 border-t border-slate-200 bg-slate-50 px-6 py-4">
        <template v-if="showConfirmStep">
          <button
            type="button"
            class="drmc-btn-secondary"
            :disabled="isSubmitting"
            @click="showConfirmStep = false"
          >
            Back to Edit
          </button>
          <button
            type="button"
            class="drmc-btn-primary"
            :disabled="isSubmitting"
            @click="confirmCreate"
          >
            {{ isSubmitting ? 'Creating Project...' : 'Confirm & Create Project' }}
          </button>
        </template>
        <template v-else>
          <button type="button" class="drmc-btn-secondary" @click="emit('close')">Cancel</button>
          <button
            type="button"
            class="drmc-btn-primary"
            :disabled="selectedPRIds.length === 0 || !projectTitle.trim()"
            @click="requestCreate"
          >
            Review &amp; Create Project
          </button>
        </template>
      </div>
    </div>
  </div>
</template>
