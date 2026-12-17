<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { AlertCircle, CheckCircle2, FilePlus2, Plus, Search, Trash2, X } from '@lucide/vue'

import PPMPConfirmModal from '@/features/ppmp-app/components/PPMPConfirmModal.vue'
import { appApiService } from '@/features/app-planning/services/appApiService'
import type { APPListRecord } from '@/features/app-planning/models/app.types'
import { formatPHP } from '@/shared/utilities/ppmpUiHelpers'
import { purchaseRequestApiService } from '../services/purchaseRequestApiService'
import type {
  ApprovedAPPItemBalance,
  PurchaseRequestDetail,
} from '../models/purchase-request.types'

const props = defineProps<{
  open: boolean
}>()

const emit = defineEmits<{
  close: []
  created: [pr: PurchaseRequestDetail]
}>()

const approvedAPPs = ref<APPListRecord[]>([])
const selectedAPPId = ref<number | null>(null)
const appItems = ref<ApprovedAPPItemBalance[]>([])
const itemSearch = ref('')
const purpose = ref('')

const selectedLines = ref<Array<{ item: ApprovedAPPItemBalance; quantity: number }>>([])
const isLoadingAPPs = ref(false)
const isLoadingItems = ref(false)
const isSaving = ref(false)
const errorMessage = ref('')
const pendingSubmitMode = ref<'draft' | 'submit' | null>(null)

const filteredAPPItems = computed(() => {
  const q = itemSearch.value.trim().toLowerCase()
  return appItems.value.filter((item) => {
    if (item.remainingQuantity <= 0) return false
    if (!q) return true
    return (
      item.itemDescription.toLowerCase().includes(q) ||
      item.stockNo.toLowerCase().includes(q) ||
      item.categoryName.toLowerCase().includes(q)
    )
  })
})

const selectedItemIds = computed(() => new Set(selectedLines.value.map((l) => l.item.appItemId)))

const totalEstimatedCost = computed(() =>
  selectedLines.value.reduce(
    (sum, line) => sum + Number(line.quantity || 0) * Number(line.item.estimatedUnitCost || 0),
    0,
  ),
)

const missingHints = computed<string[]>(() => {
  const missing: string[] = []
  if (!selectedAPPId.value) missing.push('Choose an Approved APP')
  if (selectedLines.value.length === 0) missing.push('Add at least 1 APP item')
  if (
    selectedLines.value.some(
      (l) => !Number.isFinite(Number(l.quantity)) || Number(l.quantity) <= 0 || Number(l.quantity) > l.item.remainingQuantity,
    )
  ) {
    missing.push('Enter valid quantities within Remaining APP Balance')
  }
  if (!purpose.value.trim()) missing.push('Enter Purpose / Remarks')
  return missing
})

async function loadApprovedAPPs(): Promise<void> {
  isLoadingAPPs.value = true
  errorMessage.value = ''
  try {
    const all = await appApiService.getAll()
    approvedAPPs.value = all.filter((a) => a.status === 'Approved')
    if (approvedAPPs.value.length > 0 && !selectedAPPId.value) {
      selectedAPPId.value = approvedAPPs.value[0]!.appId
      await loadAPPItems(selectedAPPId.value)
    }
  } catch (err) {
    errorMessage.value = err instanceof Error ? err.message : 'Unable to load Approved APPs.'
  } finally {
    isLoadingAPPs.value = false
  }
}

async function loadAPPItems(appId: number): Promise<void> {
  isLoadingItems.value = true
  errorMessage.value = ''
  selectedLines.value = []
  try {
    appItems.value = await purchaseRequestApiService.getApprovedAPPItems(appId)
  } catch (err) {
    errorMessage.value = err instanceof Error ? err.message : 'Unable to load APP items.'
    appItems.value = []
  } finally {
    isLoadingItems.value = false
  }
}

function addLine(item: ApprovedAPPItemBalance): void {
  if (selectedItemIds.value.has(item.appItemId)) return
  selectedLines.value.push({
    item,
    quantity: Math.min(1, item.remainingQuantity),
  })
}

function removeLine(appItemId: number): void {
  selectedLines.value = selectedLines.value.filter((l) => l.item.appItemId !== appItemId)
}

async function executeCreate(): Promise<void> {
  if (!selectedAPPId.value || !pendingSubmitMode.value || isSaving.value) return
  const submitImmediately = pendingSubmitMode.value === 'submit'
  pendingSubmitMode.value = null
  isSaving.value = true
  errorMessage.value = ''

  try {
    const created = await purchaseRequestApiService.create({
      appId: selectedAPPId.value,
      purpose: purpose.value.trim(),
      submitImmediately,
      items: selectedLines.value.map((l) => ({
        appItemId: l.item.appItemId,
        quantity: Number(l.quantity),
      })),
    })
    emit('created', created)
  } catch (err) {
    errorMessage.value = err instanceof Error ? err.message : 'Unable to create Purchase Request.'
  } finally {
    isSaving.value = false
  }
}

watch(
  () => props.open,
  (isOpen) => {
    if (isOpen) {
      errorMessage.value = ''
      purpose.value = ''
      itemSearch.value = ''
      selectedLines.value = []
      selectedAPPId.value = null
      void loadApprovedAPPs()
    }
  },
)
</script>

<template>
  <div
    v-if="open"
    class="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs"
    @click.self="!isSaving && emit('close')"
  >
    <div class="flex max-h-[92vh] w-full max-w-4xl flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-2xl">
      <!-- Header -->
      <div class="flex items-center justify-between gap-3 border-b border-slate-200 px-6 py-4">
        <div class="flex items-center gap-3">
          <div class="flex h-10 w-10 items-center justify-center rounded-xl bg-brand-50 text-brand-700 ring-1 ring-inset ring-brand-600/20">
            <FilePlus2 :size="20" />
          </div>
          <div>
            <h2 class="text-lg font-bold text-slate-900">Create Purchase Request (PR)</h2>
            <p class="text-xs text-slate-500">
              Select items strictly from an <strong>Approved APP</strong> (RA 12009: No APP, No PR).
            </p>
          </div>
        </div>
        <button
          type="button"
          class="rounded-lg p-1.5 text-slate-400 hover:bg-slate-100 hover:text-slate-600"
          :disabled="isSaving"
          @click="emit('close')"
        >
          <X :size="18" />
        </button>
      </div>

      <!-- Body -->
      <div class="flex-1 space-y-5 overflow-y-auto p-6">
        <div
          v-if="errorMessage"
          class="flex items-start gap-2 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-xs font-medium text-red-700 sm:text-sm"
        >
          <AlertCircle :size="16" class="mt-0.5 shrink-0" />
          <span>{{ errorMessage }}</span>
        </div>

        <!-- Step 1: Select Approved APP -->
        <div class="space-y-2 rounded-xl border border-slate-200 bg-slate-50/70 p-4">
          <label class="block text-xs font-bold uppercase tracking-wider text-slate-700">
            Step 1: Choose an Approved Annual Procurement Plan (APP) <span class="text-red-500">*</span>
          </label>
          <div v-if="isLoadingAPPs" class="text-xs text-slate-500">Loading Approved APPs...</div>
          <div
            v-else-if="approvedAPPs.length === 0"
            class="rounded-lg border border-amber-200 bg-amber-50 px-3.5 py-2.5 text-xs font-medium text-amber-800"
          >
            No Approved APP is available yet. An APP must complete all 4 sign-offs (through HoPE / MCC II) before Purchase Requests can be created.
          </div>
          <select
            v-else
            v-model="selectedAPPId"
            class="drmc-input bg-white text-sm font-semibold"
            :disabled="isSaving"
            @change="selectedAPPId && loadAPPItems(selectedAPPId)"
          >
            <option v-for="a in approvedAPPs" :key="a.appId" :value="a.appId">
              {{ a.appReference }} — {{ a.appType }} APP (Rev. {{ a.revisionNo }} · {{ formatPHP(a.totalEstimatedBudget) }})
            </option>
          </select>
        </div>

        <!-- Step 2: Select APP Items -->
        <div v-if="selectedAPPId" class="space-y-3">
          <div class="flex flex-col justify-between gap-2 sm:flex-row sm:items-center">
            <label class="text-xs font-bold uppercase tracking-wider text-slate-700">
              Step 2: Add Items from Approved APP
            </label>
            <div class="relative w-full sm:w-72">
              <Search :size="14" class="pointer-events-none absolute top-1/2 left-3 -translate-y-1/2 text-slate-400" />
              <input
                v-model="itemSearch"
                type="text"
                placeholder="Search item description or stock no..."
                class="drmc-input py-1.5 pl-8 text-xs"
              />
            </div>
          </div>

          <div v-if="isLoadingItems" class="py-6 text-center text-xs text-slate-500">
            Loading Approved APP items and remaining balances...
          </div>
          <div
            v-else-if="filteredAPPItems.length === 0"
            class="rounded-xl border border-dashed border-slate-300 py-6 text-center text-xs text-slate-500"
          >
            No available APP items with remaining balance match your search.
          </div>
          <div v-else class="max-h-52 divide-y divide-slate-100 overflow-y-auto rounded-xl border border-slate-200">
            <div
              v-for="item in filteredAPPItems"
              :key="item.appItemId"
              class="flex flex-wrap items-center justify-between gap-2 px-3.5 py-2.5 text-xs hover:bg-slate-50"
            >
              <div class="min-w-0 flex-1">
                <p class="truncate font-semibold text-slate-900">{{ item.itemDescription }}</p>
                <p class="mt-0.5 text-[11px] text-slate-500">
                  {{ item.categoryName }} · Stock: {{ item.stockNo || '—' }} ·
                  Unit Cost: <strong class="text-slate-700">{{ formatPHP(item.estimatedUnitCost) }}</strong> ·
                  Remaining: <strong class="text-emerald-700">{{ item.remainingQuantity }} {{ item.unit }}</strong>
                  (of {{ item.approvedQuantity }})
                </p>
              </div>
              <span
                v-if="selectedItemIds.has(item.appItemId)"
                class="inline-flex items-center gap-1 rounded-lg bg-brand-50 px-2.5 py-1 text-[11px] font-semibold text-brand-700"
              >
                <CheckCircle2 :size="13" /> Added
              </span>
              <button
                v-else
                type="button"
                class="drmc-btn-secondary px-2.5 py-1 text-xs"
                @click="addLine(item)"
              >
                <Plus :size="13" /> Add
              </button>
            </div>
          </div>

          <!-- Selected PR Items -->
          <div v-if="selectedLines.length > 0" class="space-y-2 rounded-xl border border-brand-200 bg-brand-50/30 p-4">
            <div class="flex items-center justify-between">
              <h3 class="text-xs font-bold uppercase tracking-wider text-brand-900">
                Requested Items ({{ selectedLines.length }})
              </h3>
              <span class="text-sm font-extrabold text-brand-700 tabular-nums">
                Total: {{ formatPHP(totalEstimatedCost) }}
              </span>
            </div>

            <div
              v-for="line in selectedLines"
              :key="line.item.appItemId"
              class="grid grid-cols-1 items-center gap-3 rounded-xl border border-slate-200 bg-white p-3 sm:grid-cols-[1fr_140px_120px_auto]"
            >
              <div class="min-w-0">
                <p class="truncate text-xs font-bold text-slate-900">{{ line.item.itemDescription }}</p>
                <p class="text-[11px] text-slate-500">
                  Max allowed: {{ line.item.remainingQuantity }} {{ line.item.unit }} · {{ formatPHP(line.item.estimatedUnitCost) }} / {{ line.item.unit }}
                </p>
              </div>
              <div>
                <label class="mb-1 block text-[10px] font-semibold uppercase text-slate-500">
                  Qty ({{ line.item.unit }})
                </label>
                <input
                  v-model.number="line.quantity"
                  type="number"
                  min="0.01"
                  :max="line.item.remainingQuantity"
                  step="0.01"
                  class="drmc-input py-1.5 text-center text-xs font-bold tabular-nums"
                />
              </div>
              <div class="text-right text-xs font-bold text-slate-900 tabular-nums">
                {{ formatPHP(Number(line.quantity || 0) * line.item.estimatedUnitCost) }}
              </div>
              <button
                type="button"
                class="inline-flex items-center justify-center rounded-lg border border-red-200 p-2 text-red-600 hover:bg-red-50"
                @click="removeLine(line.item.appItemId)"
              >
                <Trash2 :size="14" />
              </button>
            </div>
          </div>
        </div>

        <!-- Step 3: Purpose / Remarks -->
        <div class="space-y-1.5">
          <label class="block text-xs font-bold uppercase tracking-wider text-slate-700">
            Step 3: Purpose / Remarks <span class="text-red-500">*</span>
          </label>
          <textarea
            v-model="purpose"
            rows="2"
            maxlength="1000"
            placeholder="State the intended use / justification for this Purchase Request (e.g., For Q1 2027 hospital ward operations)."
            class="drmc-input text-sm"
            :disabled="isSaving"
          />
        </div>
      </div>

      <!-- Footer -->
      <div class="flex flex-wrap items-center justify-between gap-3 border-t border-slate-200 bg-slate-50/80 px-6 py-4">
        <p v-if="missingHints.length > 0" class="text-xs font-medium text-amber-700">
          Still needed: {{ missingHints.join(', ') }}
        </p>
        <p v-else class="text-xs font-medium text-emerald-700">
          Ready to save or submit ({{ formatPHP(totalEstimatedCost) }}).
        </p>

        <div class="flex flex-wrap items-center gap-2">
          <button
            type="button"
            class="drmc-btn-secondary px-4 py-2 text-xs sm:text-sm"
            :disabled="isSaving"
            @click="emit('close')"
          >
            Cancel
          </button>
          <button
            type="button"
            class="drmc-btn-secondary px-4 py-2 text-xs sm:text-sm"
            :disabled="isSaving || missingHints.length > 0"
            @click="pendingSubmitMode = 'draft'"
          >
            Save as Draft
          </button>
          <button
            type="button"
            class="drmc-btn-primary px-5 py-2 text-xs sm:text-sm"
            :disabled="isSaving || missingHints.length > 0"
            @click="pendingSubmitMode = 'submit'"
          >
            Submit to Unit Head
          </button>
        </div>
      </div>
    </div>

    <PPMPConfirmModal
      :open="pendingSubmitMode !== null"
      :title="pendingSubmitMode === 'submit' ? 'Submit Purchase Request' : 'Save Purchase Request Draft'"
      :description="
        pendingSubmitMode === 'submit'
          ? `Create and submit this Purchase Request (${selectedLines.length} item(s), ${formatPHP(totalEstimatedCost)}) for Unit Head approval?`
          : `Save this Purchase Request (${selectedLines.length} item(s), ${formatPHP(totalEstimatedCost)}) as a Draft?`
      "
      :confirm-label="isSaving ? 'Saving...' : pendingSubmitMode === 'submit' ? 'Confirm & Submit' : 'Confirm & Save Draft'"
      :busy="isSaving"
      @cancel="pendingSubmitMode = null"
      @confirm="executeCreate"
    />
  </div>
</template>
