<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { Check, ListPlus, Pencil, Plus, Power, Search, X } from '@lucide/vue'

import PPMPConfirmModal from '@/features/ppmp-app/components/PPMPConfirmModal.vue'
import { usePlanningOptions } from '@/features/ppmp-app/composables/usePlanningOptions'
import {
  PPMP_FUND_SOURCES,
  PPMP_PROCUREMENT_MODES,
} from '@/features/ppmp-app/models/ppmp-template.defaults'
import { masterDataApiService } from '@/features/ppmp-app/services/masterDataApiService'
import type {
  PlanningOptionDto,
  PlanningOptionType,
} from '@/features/ppmp-app/models/master-data.types'

const props = defineProps<{
  open: boolean
}>()

const emit = defineEmits<{
  close: []
}>()

const { allOptions, reloadPlanningOptions } = usePlanningOptions()

const activeTab = ref<PlanningOptionType>('ProcurementMode')
const searchQuery = ref('')
const newChoiceValue = ref('')
const saving = ref(false)
const errorMessage = ref('')
const successMessage = ref('')

// Rename state
const editingOptionId = ref<number | null>(null)
const editingValue = ref('')

// Confirmation state
const pendingAction = ref<
  | { type: 'add'; optionType: PlanningOptionType; value: string }
  | { type: 'rename'; option: PlanningOptionDto; value: string }
  | { type: 'toggle'; option: PlanningOptionDto; nextActive: boolean }
  | null
>(null)

const usingFallback = computed(() => allOptions.value.length === 0)

const filteredOptions = computed(() => {
  const query = searchQuery.value.trim().toLowerCase()
  const baseList = usingFallback.value
    ? (activeTab.value === 'ProcurementMode' ? PPMP_PROCUREMENT_MODES : PPMP_FUND_SOURCES).map(
        (value, idx) => ({
          planningOptionId: -(idx + 1),
          optionType: activeTab.value,
          value,
          isActive: true,
          sortOrder: idx + 1,
        }),
      )
    : allOptions.value.filter((o) => o.optionType === activeTab.value)

  if (!query) return baseList
  return baseList.filter((o) => o.value.toLowerCase().includes(query))
})

const modeCount = computed(() =>
  usingFallback.value
    ? PPMP_PROCUREMENT_MODES.length
    : allOptions.value.filter((o) => o.optionType === 'ProcurementMode').length,
)

const fundCount = computed(() =>
  usingFallback.value
    ? PPMP_FUND_SOURCES.length
    : allOptions.value.filter((o) => o.optionType === 'FundSource').length,
)

function requestAddChoice(): void {
  const cleaned = newChoiceValue.value.trim()
  if (!cleaned) return
  errorMessage.value = ''
  successMessage.value = ''
  pendingAction.value = {
    type: 'add',
    optionType: activeTab.value,
    value: cleaned,
  }
}

function startRename(option: PlanningOptionDto): void {
  editingOptionId.value = option.planningOptionId
  editingValue.value = option.value
  errorMessage.value = ''
}

function requestRename(option: PlanningOptionDto): void {
  const cleaned = editingValue.value.trim()
  if (!cleaned || cleaned === option.value) {
    editingOptionId.value = null
    return
  }
  errorMessage.value = ''
  successMessage.value = ''
  pendingAction.value = {
    type: 'rename',
    option,
    value: cleaned,
  }
}

function requestToggle(option: PlanningOptionDto): void {
  errorMessage.value = ''
  successMessage.value = ''
  pendingAction.value = {
    type: 'toggle',
    option,
    nextActive: !option.isActive,
  }
}

async function executePendingAction(): Promise<void> {
  if (!pendingAction.value || saving.value) return
  const action = pendingAction.value
  pendingAction.value = null
  saving.value = true
  errorMessage.value = ''
  successMessage.value = ''

  try {
    if (action.type === 'add') {
      await masterDataApiService.createPlanningOption(action.optionType, action.value)
      newChoiceValue.value = ''
      successMessage.value = `Added "${action.value}".`
    } else if (action.type === 'rename') {
      await masterDataApiService.updatePlanningOption(
        action.option.planningOptionId,
        action.value,
      )
      editingOptionId.value = null
      successMessage.value = `Updated to "${action.value}".`
    } else {
      await masterDataApiService.setPlanningOptionActiveStatus(
        action.option.planningOptionId,
        action.nextActive,
      )
      successMessage.value = `${action.option.value} is now ${action.nextActive ? 'Active' : 'Inactive'}.`
    }
    await reloadPlanningOptions()
  } catch (error) {
    errorMessage.value =
      error instanceof Error ? error.message : 'Unable to update planning choices.'
  } finally {
    saving.value = false
  }
}

const confirmTitle = computed(() => {
  if (!pendingAction.value) return ''
  if (pendingAction.value.type === 'add') return 'Add Choice'
  if (pendingAction.value.type === 'rename') return 'Rename Choice'
  return pendingAction.value.nextActive ? 'Activate Choice' : 'Deactivate Choice'
})

const confirmDescription = computed(() => {
  if (!pendingAction.value) return ''
  if (pendingAction.value.type === 'add') {
    const label =
      pendingAction.value.optionType === 'ProcurementMode'
        ? 'Mode of Procurement'
        : 'Source of Funds'
    return `Add "${pendingAction.value.value}" to ${label} choices?`
  }
  if (pendingAction.value.type === 'rename') {
    return `Rename "${pendingAction.value.option.value}" to "${pendingAction.value.value}"?`
  }
  return pendingAction.value.nextActive
    ? `Make "${pendingAction.value.option.value}" available in dropdowns again?`
    : `Hide "${pendingAction.value.option.value}" from dropdowns? Existing PPMPs will keep their saved value.`
})

watch(
  () => props.open,
  (isOpen) => {
    if (isOpen) {
      errorMessage.value = ''
      successMessage.value = ''
      editingOptionId.value = null
      void reloadPlanningOptions()
    }
  },
)
</script>

<template>
  <div
    v-if="open"
    class="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs"
    @click.self="!saving && emit('close')"
  >
    <div class="flex max-h-[90vh] w-full max-w-2xl flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-2xl">
      <!-- Header -->
      <div class="flex items-center justify-between gap-3 border-b border-slate-200 px-6 py-4">
        <div class="flex items-center gap-3">
          <div class="flex h-10 w-10 items-center justify-center rounded-xl bg-brand-50 text-brand-700 ring-1 ring-inset ring-brand-600/20">
            <ListPlus :size="19" />
          </div>
          <div>
            <h2 class="text-lg font-bold text-slate-900">Manage Planning Choices</h2>
            <p class="text-xs text-slate-500">
              Add, rename, or deactivate Mode of Procurement and Source of Funds choices.
            </p>
          </div>
        </div>

        <button
          type="button"
          class="rounded-lg p-1.5 text-slate-400 hover:bg-slate-100 hover:text-slate-600"
          :disabled="saving"
          @click="emit('close')"
        >
          <X :size="18" />
        </button>
      </div>

      <!-- Tabs -->
      <div class="flex gap-2 border-b border-slate-200 bg-slate-50/70 px-6 py-2.5">
        <button
          type="button"
          class="rounded-lg px-3.5 py-1.5 text-xs font-semibold transition"
          :class="
            activeTab === 'ProcurementMode'
              ? 'bg-brand-700 text-white shadow-2xs'
              : 'bg-white text-slate-600 hover:bg-slate-100'
          "
          @click="activeTab = 'ProcurementMode'"
        >
          Mode of Procurement ({{ modeCount }})
        </button>
        <button
          type="button"
          class="rounded-lg px-3.5 py-1.5 text-xs font-semibold transition"
          :class="
            activeTab === 'FundSource'
              ? 'bg-brand-700 text-white shadow-2xs'
              : 'bg-white text-slate-600 hover:bg-slate-100'
          "
          @click="activeTab = 'FundSource'"
        >
          Source of Funds ({{ fundCount }})
        </button>
      </div>

      <!-- Body -->
      <div class="flex-1 space-y-4 overflow-y-auto p-6">
        <div
          v-if="successMessage"
          class="rounded-xl border border-brand-200 bg-brand-50 px-4 py-2.5 text-xs font-medium text-brand-800"
        >
          {{ successMessage }}
        </div>

        <div
          v-if="errorMessage"
          class="rounded-xl border border-red-200 bg-red-50 px-4 py-2.5 text-xs font-medium text-red-700"
        >
          {{ errorMessage }}
        </div>

        <div
          v-if="usingFallback"
          class="rounded-xl border border-amber-200 bg-amber-50 px-4 py-2.5 text-xs font-medium text-amber-800"
        >
          Showing built-in default choices. Editing choices is currently unavailable — please contact your IT or System Administrator.
        </div>

        <!-- Search & Add Form -->
        <div class="space-y-3">
          <div class="relative">
            <Search :size="15" class="pointer-events-none absolute top-1/2 left-3 -translate-y-1/2 text-slate-400" />
            <input
              v-model="searchQuery"
              type="text"
              placeholder="Search choices..."
              class="drmc-input bg-slate-50/70 py-2 pl-9 text-sm"
            />
          </div>

          <div>
            <p class="mb-1.5 text-xs font-medium text-slate-500">
              Type a new option below and click <strong>Add Choice</strong>.
            </p>
            <div class="flex flex-col gap-2 sm:flex-row">
              <input
                v-model="newChoiceValue"
                type="text"
                maxlength="150"
                :placeholder="
                  activeTab === 'ProcurementMode'
                    ? 'Add new Mode of Procurement...'
                    : 'Add new Source of Funds...'
                "
                class="drmc-input flex-1 text-sm"
                :disabled="saving || usingFallback"
                @keydown.enter.prevent="!usingFallback && requestAddChoice()"
              />
              <button
                type="button"
                class="drmc-btn-primary shrink-0 px-4 py-2 text-xs sm:text-sm"
                :disabled="saving || usingFallback || !newChoiceValue.trim()"
                @click="requestAddChoice"
              >
                <Plus :size="15" />
                Add Choice
              </button>
            </div>
          </div>
        </div>

        <!-- Options List -->
        <div class="divide-y divide-slate-100 rounded-xl border border-slate-200">
          <div
            v-for="opt in filteredOptions"
            :key="opt.planningOptionId"
            class="flex flex-wrap items-center justify-between gap-2 px-4 py-2.5"
          >
            <div v-if="editingOptionId === opt.planningOptionId" class="flex flex-1 items-center gap-2">
              <input
                v-model="editingValue"
                type="text"
                maxlength="150"
                class="drmc-input flex-1 py-1.5 text-xs sm:text-sm"
                @keydown.enter.prevent="requestRename(opt)"
              />
              <button
                type="button"
                class="drmc-btn-primary px-3 py-1.5 text-xs"
                @click="requestRename(opt)"
              >
                <Check :size="13" />
                Save
              </button>
              <button
                type="button"
                class="drmc-btn-secondary px-3 py-1.5 text-xs"
                @click="editingOptionId = null"
              >
                Cancel
              </button>
            </div>

            <template v-else>
              <div class="flex min-w-0 items-center gap-2">
                <span
                  class="truncate text-xs font-semibold sm:text-sm"
                  :class="opt.isActive ? 'text-slate-800' : 'text-slate-400 line-through'"
                >
                  {{ opt.value }}
                </span>
                <span
                  v-if="!opt.isActive"
                  class="rounded-full bg-slate-100 px-2 py-0.5 text-[10px] font-semibold text-slate-500"
                >
                  Inactive
                </span>
              </div>

              <div v-if="!usingFallback" class="flex shrink-0 items-center gap-1.5">
                <button
                  type="button"
                  class="drmc-btn-secondary px-2.5 py-1 text-xs"
                  :disabled="saving"
                  @click="startRename(opt)"
                >
                  <Pencil :size="12" />
                  Rename
                </button>
                <button
                  type="button"
                  class="drmc-btn-secondary px-2.5 py-1 text-xs"
                  :disabled="saving"
                  @click="requestToggle(opt)"
                >
                  <Power :size="12" />
                  {{ opt.isActive ? 'Deactivate' : 'Activate' }}
                </button>
              </div>
            </template>
          </div>
        </div>
      </div>

      <div class="flex justify-end border-t border-slate-200 bg-slate-50/70 px-6 py-3.5">
        <button type="button" class="drmc-btn-secondary px-4 py-2 text-xs sm:text-sm" @click="emit('close')">
          Close
        </button>
      </div>
    </div>

    <PPMPConfirmModal
      :open="pendingAction !== null"
      :title="confirmTitle"
      :description="confirmDescription"
      :busy="saving"
      @cancel="pendingAction = null"
      @confirm="executePendingAction"
    />
  </div>
</template>
