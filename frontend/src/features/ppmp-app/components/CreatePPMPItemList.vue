<script setup lang="ts">
import { computed, ref } from 'vue'
import { FileText, Pencil, ChevronDown, X, Trash2, Plus, Layers } from '@lucide/vue'

import PPMPConfirmModal from './PPMPConfirmModal.vue'
import PPMPSupportingDocumentsField from './PPMPSupportingDocumentsField.vue'
import PPMPProjectTypeField from './PPMPProjectTypeField.vue'
import type { PlanningYearCategoryDto } from '../models/master-data.types'
import type { CreatePPMPViewModel } from '../viewmodels/useCreatePPMPViewModel'

type ItemListViewModel = Pick<
  CreatePPMPViewModel,
  | 'addItemSection'
  | 'addItemTeamAllocation'
  | 'allocationTotal'
  | 'availableTeams'
  | 'cancelEditingItem'
  | 'editingLineId'
  | 'expandedAllocationRows'
  | 'formatCurrency'
  | 'getAvailableSections'
  | 'getAvailableTeamsForAllocations'
  | 'getDescription'
  | 'getItemTeamAllocations'
  | 'getItemEntryLabel'
  | 'getItemsForCategory'
  | 'getProjectType'
  | 'isAllocationBalanced'
  | 'isSaving'
  | 'isSectionScopedUser'
  | 'loadAvailableTeams'
  | 'removeItem'
  | 'removeItemSection'
  | 'removeItemTeamAllocation'
  | 'removeItemUploadedDocument'
  | 'startEditingItem'
  | 'toggleAllocationRow'
  | 'updateItemField'
  | 'updateItemPlanningFields'
  | 'updateQuantityFromAllocations'
>

const props = defineProps<{
  viewModel: ItemListViewModel
  activeCategory: PlanningYearCategoryDto
}>()

const emit = defineEmits<{
  (e: 'open-add-modal'): void
}>()

const {
  addItemSection,
  addItemTeamAllocation,
  allocationTotal,
  availableTeams,
  cancelEditingItem,
  editingLineId,
  expandedAllocationRows,
  formatCurrency,
  getAvailableSections,
  getAvailableTeamsForAllocations,
  getDescription,
  getItemTeamAllocations,
  getItemEntryLabel,
  getItemsForCategory,
  getProjectType,
  isAllocationBalanced,
  isSaving,
  isSectionScopedUser,
  loadAvailableTeams,
  removeItem,
  removeItemSection,
  removeItemTeamAllocation,
  startEditingItem,
  toggleAllocationRow,
  updateItemField,
  updateItemPlanningFields,
  updateQuantityFromAllocations,
} = props.viewModel

const categoryItems = computed(() =>
  getItemsForCategory(props.activeCategory.categoryId),
)

const editingItem = computed(() => {
  if (editingLineId.value === null) return null
  return (
    categoryItems.value.find((entry) => entry.lineId === editingLineId.value) ?? null
  )
})

function getTeamName(teamId: number | null): string {
  return availableTeams.value.find((team) => team.teamId === teamId)?.teamName ?? 'Select a team'
}

const availableTeamsForEditingItem = computed(() =>
  editingItem.value
    ? getAvailableTeamsForAllocations(getItemTeamAllocations(editingItem.value))
    : [],
)

const pendingRemoveItemId = ref<number | null>(null)
const showEditDoneConfirm = ref(false)
const pendingRemoveAllocation = ref<
  | { type: 'team'; teamId: number; label: string; quantity: number }
  | { type: 'section'; sectionId: string; label: string; quantity: number }
  | null
>(null)

const pendingRemoveItem = computed(() =>
  pendingRemoveItemId.value !== null
    ? categoryItems.value.find((entry) => entry.lineId === pendingRemoveItemId.value) ?? null
    : null,
)

function confirmRemoveItem(): void {
  if (pendingRemoveItemId.value !== null) {
    removeItem(pendingRemoveItemId.value)
  }
  pendingRemoveItemId.value = null
}

function confirmEditDone(): void {
  showEditDoneConfirm.value = false
  cancelEditingItem()
}

function confirmRemoveAllocation(): void {
  if (!editingItem.value || !pendingRemoveAllocation.value) {
    pendingRemoveAllocation.value = null
    return
  }
  if (pendingRemoveAllocation.value.type === 'team') {
    removeItemTeamAllocation(editingItem.value, pendingRemoveAllocation.value.teamId)
  } else {
    removeItemSection(editingItem.value, pendingRemoveAllocation.value.sectionId)
  }
  pendingRemoveAllocation.value = null
}
</script>

<template>
  <!-- ITEM LIST -->
  <div class="divide-y divide-slate-200/80">
    <!-- EMPTY STATE -->
    <div
      v-if="categoryItems.length === 0"
      class="flex flex-col items-center justify-center px-6 py-14 pb-24 text-center"
    >
      <div class="mb-3 flex h-12 w-12 items-center justify-center rounded-2xl border border-slate-200/80 bg-slate-50 text-slate-400">
        <FileText :size="24" />
      </div>
      <p class="text-base font-semibold text-slate-800">
        No items added to this category yet.
      </p>
      <p class="mt-1 max-w-md text-sm text-slate-500">
        Select from Procurement's default items or add an unlisted requirement for {{ activeCategory.categoryName }}.
      </p>
      <button
        type="button"
        class="drmc-btn-primary mt-5 inline-flex items-center gap-2 px-4 py-2.5 text-xs font-semibold sm:text-sm"
        @click="emit('open-add-modal')"
      >
        <Plus :size="16" />
        <span>Add Item to {{ activeCategory.categoryName }}</span>
      </button>
    </div>

    <!-- ITEM ROWS -->
    <div
      v-for="item in categoryItems"
      :key="item.lineId"
      class="px-5 py-5 transition-colors hover:bg-slate-50/70 sm:px-6"
    >
      <div class="flex flex-col gap-4 xl:flex-row xl:items-start xl:justify-between xl:gap-6">
        <!-- LEFT: BADGES, DESCRIPTION & SECTION PILLS -->
        <div class="min-w-0 flex-1">
          <div class="flex flex-wrap items-center gap-2">
            <span
              class="inline-flex items-center rounded-full px-2.5 py-0.5 text-[11px] font-bold uppercase tracking-wider ring-1 ring-inset"
              :class="
                item.catalogItemId === null
                  ? 'bg-blue-50 text-blue-700 ring-blue-600/20'
                  : 'bg-brand-50 text-brand-700 ring-brand-600/20'
              "
            >
              {{ getItemEntryLabel(item) }}
            </span>

            <span
              class="inline-flex items-center rounded-full px-2.5 py-0.5 text-[11px] font-semibold ring-1 ring-inset"
              :class="
                item.preProcurementConference === true
                  ? 'bg-amber-50 text-amber-800 ring-amber-600/20'
                  : 'bg-slate-100 text-slate-600 ring-slate-300/70'
              "
            >
              Pre-Proc Conference: {{ item.preProcurementConference === true ? 'Yes' : 'No' }}
            </span>
          </div>

          <p class="mt-2.5 text-base font-semibold leading-snug text-slate-900">
            {{ getDescription(item) }}
          </p>

          <p class="mt-1 text-xs font-medium text-slate-500 sm:text-sm">
            {{ getProjectType(item) }}
            <span class="mx-1.5 text-slate-300">•</span>
            Unit: <span class="text-slate-700">{{ item.unit }}</span>
          </p>

          <p v-if="isSectionScopedUser" class="mt-1 text-xs font-medium text-slate-500">
            Teams:
            <span
              v-for="(allocation, index) in getItemTeamAllocations(item)"
              :key="allocation.teamId"
              class="text-slate-700"
            >
              {{ getTeamName(allocation.teamId) }} — {{ allocation.quantity }} {{ item.unit }}<span
                v-if="index < getItemTeamAllocations(item).length - 1"
                class="text-slate-400"
              >; </span>
            </span>
          </p>

          <div v-if="item.sectionAllocations?.length && !isSectionScopedUser" class="mt-3 flex flex-wrap gap-1.5">
            <span
              v-for="allocation in item.sectionAllocations"
              :key="allocation.sectionId"
              class="inline-flex items-center gap-1.5 rounded-full border border-slate-200/90 bg-white px-2.5 py-1 text-xs text-slate-600 tabular-nums shadow-2xs"
            >
              <span class="max-w-[180px] truncate">{{ allocation.sectionName }}</span>
              <strong class="font-bold text-slate-900">{{ allocation.quantity }}</strong>
            </span>
          </div>
        </div>

        <!-- RIGHT: METRICS + ACTIONS -->
        <div class="flex flex-col gap-4 border-t border-slate-100 pt-3.5 sm:flex-row sm:items-center sm:justify-between xl:justify-end xl:gap-6 xl:border-t-0 xl:pt-0">
          <!-- FINANCIAL & QUANTITY METRICS -->
          <div class="grid grid-cols-3 gap-4 sm:gap-6 xl:w-[390px] xl:shrink-0">
            <div class="sm:text-right">
              <p class="text-[10px] font-bold uppercase tracking-wider text-slate-400">
                {{ isSectionScopedUser ? 'Team Quantity' : 'Quantity' }}
              </p>
              <p class="mt-1 text-sm font-semibold text-slate-800 tabular-nums">
                {{ item.quantity }}
                <span class="text-xs font-normal text-slate-500">{{ item.unit }}</span>
              </p>
            </div>

            <div class="sm:text-right">
              <p class="text-[10px] font-bold uppercase tracking-wider text-slate-400">
                ABC / Unit
              </p>
              <p class="mt-1 text-sm font-semibold text-slate-800 tabular-nums">
                {{ formatCurrency(item.unitPrice) }}
              </p>
            </div>

            <div class="sm:text-right">
              <p class="text-[10px] font-bold uppercase tracking-wider text-slate-400">
                Est. Budget
              </p>
              <p class="mt-1 text-sm font-bold text-brand-700 tabular-nums sm:text-base">
                {{ formatCurrency(item.quantity * item.unitPrice) }}
              </p>
            </div>
          </div>

          <!-- ROW ACTIONS -->
          <div class="flex items-center justify-end gap-2 xl:shrink-0">
            <button
              type="button"
              class="drmc-btn-secondary inline-flex items-center gap-1.5 px-3 py-2 text-xs font-semibold"
              @click="startEditingItem(item)"
            >
              <Pencil :size="14" />
              <span>Edit</span>
            </button>

            <button
              type="button"
              class="drmc-btn-secondary inline-flex items-center gap-1.5 px-3 py-2 text-xs font-semibold"
              :aria-expanded="expandedAllocationRows.includes(item.lineId)"
              @click="toggleAllocationRow(item.lineId)"
            >
              <ChevronDown
                :size="14"
                class="transition-transform duration-150"
                :class="{ '-rotate-90': !expandedAllocationRows.includes(item.lineId) }"
              />
              <span>{{ isSectionScopedUser ? 'Team Qty' : 'Sub-Units' }}</span>
            </button>

            <button
              type="button"
              class="inline-flex h-8 w-8 items-center justify-center rounded-lg border border-red-200/90 bg-white text-red-500 transition hover:border-red-300 hover:bg-red-50 hover:text-red-600"
              title="Remove item"
              aria-label="Remove item"
              @click="pendingRemoveItemId = item.lineId"
            >
              <Trash2 :size="14" />
            </button>
          </div>
        </div>
      </div>

      <!-- EXPANDABLE SUB-UNIT ALLOCATION DRAWER -->
      <div
        v-if="expandedAllocationRows.includes(item.lineId)"
        class="mt-4 rounded-xl border border-slate-200/90 bg-slate-50/80 p-4 sm:p-5"
      >
        <div class="mb-3.5 flex flex-col gap-1.5 sm:flex-row sm:items-center sm:justify-between">
          <div class="flex items-center gap-2">
            <Layers :size="15" class="text-brand-600" />
            <p class="text-sm font-bold text-slate-900">
              {{ isSectionScopedUser ? 'Team Quantity Breakdown' : 'Sub-Unit Allocation Breakdown' }}
            </p>
          </div>

          <span
            class="inline-flex items-center gap-1 text-xs font-semibold tabular-nums"
            :class="isAllocationBalanced(item) ? 'text-brand-700' : 'text-red-600'"
          >
            <span>
              Allocated: {{ allocationTotal(item) }} / {{ item.quantity }} {{ item.unit }}
            </span>
            <span v-if="!isAllocationBalanced(item)">(Mismatch)</span>
          </span>
        </div>

        <div
          v-if="
            isSectionScopedUser
              ? !getItemTeamAllocations(item).length
              : !item.sectionAllocations?.length
          "
          class="rounded-xl border border-dashed border-slate-300 bg-white px-4 py-5 text-center text-sm text-slate-500"
        >
          {{ isSectionScopedUser ? 'No team quantity recorded for this item.' : 'No sub-unit allocations recorded for this item.' }}
        </div>

        <div v-else-if="isSectionScopedUser" class="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-4">
          <div
            v-for="allocation in getItemTeamAllocations(item)"
            :key="allocation.teamId"
            class="rounded-xl border border-slate-200/80 bg-white p-3.5 shadow-2xs"
          >
            <p class="truncate text-xs font-semibold text-slate-600">
              {{ getTeamName(allocation.teamId) }}
            </p>
            <p class="mt-1.5 text-lg font-bold text-slate-900 tabular-nums">
              {{ allocation.quantity }}
              <span class="text-xs font-normal text-slate-500">{{ item.unit }}</span>
            </p>
          </div>
        </div>

        <div v-else class="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-4">
          <div
            v-for="allocation in item.sectionAllocations"
            :key="allocation.sectionId"
            class="rounded-xl border border-slate-200/80 bg-white p-3.5 shadow-2xs"
          >
            <p class="truncate text-xs font-semibold text-slate-600" :title="allocation.sectionName">
              {{ allocation.sectionName }}
            </p>
            <p class="mt-1.5 text-lg font-bold text-slate-900 tabular-nums">
              {{ allocation.quantity }}
              <span class="text-xs font-normal text-slate-500">{{ item.unit }}</span>
            </p>
          </div>
        </div>
      </div>
    </div>
  </div>

  <!-- EDIT ITEM DETAILS MODAL -->
  <Teleport to="body">
    <div
      v-if="editingItem"
      class="fixed inset-0 z-50 flex items-center justify-center overflow-y-auto bg-slate-900/55 p-4 backdrop-blur-2xs print:hidden"
      @click.self="cancelEditingItem"
    >
      <div
        role="dialog"
        aria-modal="true"
        aria-label="Edit Procurement Project"
        class="my-auto flex max-h-[90vh] w-full max-w-4xl flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-2xl"
      >
        <!-- MODAL HEADER -->
        <div class="flex items-start justify-between gap-4 border-b border-slate-200/80 bg-slate-50/80 px-6 py-4">
          <div>
            <span class="inline-flex items-center rounded-full bg-brand-50 px-2.5 py-0.5 text-[11px] font-bold uppercase tracking-wider text-brand-700 ring-1 ring-inset ring-brand-600/20">
              {{ activeCategory.categoryName }}
            </span>
            <h4 class="mt-1.5 text-lg font-bold tracking-tight text-slate-900">
              Edit Procurement Project
            </h4>
            <p class="mt-0.5 text-xs text-slate-500">
              {{
                isSectionScopedUser
                  ? 'Update item details, the requesting team, and its quantity.'
                  : 'Update item details, procurement schedule, and sub-unit quantity allocations.'
              }}
            </p>
          </div>

          <button
            type="button"
            class="rounded-lg p-2 text-slate-400 transition hover:bg-slate-200/70 hover:text-slate-700"
            title="Close modal"
            aria-label="Close modal"
            @click="cancelEditingItem"
          >
            <X :size="20" />
          </button>
        </div>

        <!-- SCROLLABLE MODAL BODY -->
        <div class="space-y-5 overflow-y-auto p-6">
          <div class="grid grid-cols-1 gap-3.5 md:grid-cols-2 xl:grid-cols-4">
            <div class="md:col-span-2 xl:col-span-4">
              <label class="mb-1.5 block text-xs font-semibold text-slate-700">
                General Description and Objective of the Project to be Procured
              </label>
              <textarea
                :value="getDescription(editingItem)"
                rows="3"
                maxlength="2000"
                class="drmc-input resize-y"
                @input="
                  updateItemField(
                    editingItem,
                    'generalDescriptionAndObjective',
                    ($event.target as HTMLTextAreaElement).value,
                  )
                "
              ></textarea>
            </div>

            <div>
              <label class="mb-1.5 block text-xs font-semibold text-slate-700">
                Type of the Project to be Procured
              </label>
              <PPMPProjectTypeField
                :model-value="getProjectType(editingItem)"
                @update:model-value="updateItemField(editingItem, 'projectType', $event)"
              />
            </div>

            <div>
              <label class="mb-1.5 block text-xs font-semibold text-slate-700">Unit of Issue</label>
              <input
                :value="editingItem.unit"
                type="text"
                maxlength="50"
                class="drmc-input"
                @input="
                  updateItemField(editingItem, 'unit', ($event.target as HTMLInputElement).value)
                "
              />
            </div>

            <div>
              <label class="mb-1.5 block text-xs font-semibold text-slate-700">ABC / Unit</label>
              <input
                :value="editingItem.unitPrice"
                type="number"
                min="0"
                step="0.01"
                class="drmc-input tabular-nums"
                @input="
                  updateItemField(
                    editingItem,
                    'unitPrice',
                    Number(($event.target as HTMLInputElement).value),
                  )
                "
              />
            </div>

            <div>
              <label class="mb-1.5 block text-xs font-semibold text-slate-700">
                Pre-Procurement Conference
              </label>
              <select
                :value="
                  editingItem.preProcurementConference === true
                    ? 'true'
                    : editingItem.preProcurementConference === false
                      ? 'false'
                      : ''
                "
                class="drmc-input"
                @change="
                  updateItemField(
                    editingItem,
                    'preProcurementConference',
                    ($event.target as HTMLSelectElement).value === 'true',
                  )
                "
              >
                <option value="" disabled>Select Yes or No</option>
                <option value="true">Yes</option>
                <option value="false">No</option>
              </select>
            </div>
          </div>

          <PPMPSupportingDocumentsField
            v-if="editingItem.catalogItemId === null"
            :model-value="editingItem.attachedSupportingDocuments"
            :pending-attachments="editingItem.pendingAttachments ?? []"
            :uploaded-documents="editingItem.uploadedDocuments ?? []"
            :disabled="isSaving"
            required
            @update:model-value="
              updateItemPlanningFields(editingItem, {
                recommendedModeOfProcurement: editingItem.recommendedModeOfProcurement,
                startOfProcurementActivity: editingItem.startOfProcurementActivity,
                endOfProcurementActivity: editingItem.endOfProcurementActivity,
                expectedDeliveryImplementationPeriod: editingItem.expectedDeliveryImplementationPeriod,
                sourceOfFunds: editingItem.sourceOfFunds,
                attachedSupportingDocuments: $event,
              })
            "
            @update:pending-attachments="editingItem.pendingAttachments = $event"
            @remove-uploaded="viewModel.removeItemUploadedDocument(editingItem, $event)"
          />

          <div class="rounded-xl border border-slate-200 bg-slate-50/60 p-4">
            <div class="mb-3 flex items-center justify-between">
              <div>
                <h6 class="text-sm font-bold text-slate-900">
                  {{ isSectionScopedUser ? 'Team Requirement' : 'Sub-Unit Requirements' }}
                </h6>
                <p class="text-xs text-slate-500">
                  {{
                    isSectionScopedUser
                      ? 'Choose the team requesting this item and enter its quantity.'
                      : 'The total quantity is calculated from these section quantities.'
                  }}
                </p>
              </div>
              <div class="text-right">
                <p class="text-[11px] font-semibold uppercase tracking-wider text-slate-400">
                  {{ isSectionScopedUser ? 'Team Quantity' : 'Total Quantity' }}
                </p>
                <p class="text-lg font-extrabold text-brand-700 tabular-nums">
                  {{ editingItem.quantity }} {{ editingItem.unit }}
                </p>
              </div>
            </div>

            <div v-if="isSectionScopedUser" class="mb-3">
              <label class="mb-1.5 block text-xs font-semibold text-slate-600">
                Teams Requiring This Item <span class="text-red-500">*</span>
              </label>
              <select
                class="drmc-input bg-white"
                :disabled="isSaving || availableTeamsForEditingItem.length === 0"
                @change="addItemTeamAllocation(editingItem, $event)"
              >
                <option value="">
                  {{
                    availableTeamsForEditingItem.length
                      ? 'Select a team...'
                      : 'All available teams have been added'
                  }}
                </option>
                <option
                  v-for="team in availableTeamsForEditingItem"
                  :key="team.teamId"
                  :value="team.teamId"
                >
                  {{ team.teamCode }} — {{ team.teamName }}
                </option>
              </select>
              <p v-if="availableTeams.length === 0" class="mt-2 text-xs text-amber-700">
                No teams have been created for your unit yet.
                <a href="/ppmp/teams" target="_blank" rel="noopener" class="font-semibold underline">
                  Manage your unit teams
                </a>.
                <button type="button" class="ml-2 font-semibold underline" @click="loadAvailableTeams">
                  Refresh teams
                </button>
              </p>
            </div>

            <select
              v-if="!isSectionScopedUser"
              class="drmc-input bg-white"
              :disabled="isSaving || getAvailableSections(editingItem.sectionAllocations ?? []).length === 0"
              @change="addItemSection(editingItem, $event)"
            >
              <option value="">
                {{
                  getAvailableSections(editingItem.sectionAllocations ?? []).length
                    ? 'Add another sub-unit'
                    : 'All available sub-units have been added'
                }}
              </option>
              <option
                v-for="section in getAvailableSections(editingItem.sectionAllocations ?? [])"
                :key="section.sectionId"
                :value="section.sectionId"
              >
                {{ section.sectionCode }} — {{ section.sectionName }}
              </option>
            </select>

            <div
              v-if="
                isSectionScopedUser
                  ? !getItemTeamAllocations(editingItem).length
                  : !editingItem.sectionAllocations?.length
              "
              class="mt-3 rounded-xl border border-dashed border-slate-300 bg-white p-4 text-center text-sm text-slate-500"
            >
              {{ isSectionScopedUser ? 'No team quantity set.' : 'No sub-units allocated.' }}
            </div>

            <div v-else-if="isSectionScopedUser" class="mt-3 space-y-2.5">
              <div
                v-for="allocation in getItemTeamAllocations(editingItem)"
                :key="allocation.teamId"
                class="grid grid-cols-1 items-center gap-3 rounded-xl border border-slate-200 bg-white p-3 sm:grid-cols-[1fr_140px_auto]"
              >
                <p class="text-sm font-semibold text-slate-700">
                  {{ getTeamName(allocation.teamId) }}
                </p>

                <div>
                  <label class="mb-1 block text-xs font-semibold text-slate-500">
                    Quantity for this team
                  </label>
                  <input
                    v-model.number="allocation.quantity"
                    type="number"
                    min="0"
                    step="0.01"
                    class="drmc-input text-center font-semibold tabular-nums"
                    @input="updateQuantityFromAllocations(editingItem)"
                  />
                </div>

                <button
                  type="button"
                  class="inline-flex items-center justify-center gap-1.5 rounded-lg border border-red-200 px-3 py-2 text-xs font-semibold text-red-600 transition hover:bg-red-50"
                  @click="
                    pendingRemoveAllocation = {
                      type: 'team',
                      teamId: allocation.teamId,
                      label: getTeamName(allocation.teamId),
                      quantity: allocation.quantity,
                    }
                  "
                >
                  <Trash2 :size="14" />
                  <span>Remove</span>
                </button>
              </div>
            </div>

            <div v-else class="mt-3 space-y-2.5">
              <div
                v-for="allocation in editingItem.sectionAllocations"
                :key="allocation.sectionId"
                class="grid grid-cols-1 items-center gap-3 rounded-xl border border-slate-200 bg-white p-3 sm:grid-cols-[1fr_140px_auto]"
              >
                <p class="text-sm font-semibold text-slate-700">
                  {{ allocation.sectionName }}
                </p>

                <div>
                  <label class="mb-1 block text-xs font-semibold text-slate-500">
                    Quantity
                  </label>
                  <input
                    v-model.number="allocation.quantity"
                    type="number"
                    min="0"
                    step="0.01"
                    class="drmc-input text-center font-semibold tabular-nums"
                    @input="updateQuantityFromAllocations(editingItem)"
                  />
                </div>

                <button
                  v-if="!isSectionScopedUser"
                  type="button"
                  class="inline-flex items-center justify-center gap-1.5 rounded-lg border border-red-200 px-3 py-2 text-xs font-semibold text-red-600 transition hover:bg-red-50"
                  @click="
                    pendingRemoveAllocation = {
                      type: 'section',
                      sectionId: allocation.sectionId,
                      label: allocation.sectionName,
                      quantity: allocation.quantity,
                    }
                  "
                >
                  <Trash2 :size="14" />
                  <span>Remove</span>
                </button>
              </div>
            </div>

            <div class="mt-3 flex justify-between border-t border-slate-200/80 pt-3 text-sm">
              <span class="font-semibold text-slate-700">
                {{ isSectionScopedUser ? 'Total Team Quantity' : 'Calculated Total Quantity' }}
              </span>
              <span class="font-extrabold text-brand-700 tabular-nums">
                {{ editingItem.quantity }} {{ editingItem.unit }}
              </span>
            </div>
          </div>
        </div>

        <!-- MODAL FOOTER -->
        <div class="flex items-center justify-between border-t border-slate-200/80 bg-slate-50/80 px-6 py-4">
          <div class="text-xs text-slate-500 tabular-nums">
            Estimated Budget:
            <strong class="ml-1 text-sm font-bold text-brand-700">
              {{ formatCurrency(editingItem.quantity * editingItem.unitPrice) }}
            </strong>
          </div>

          <button
            type="button"
            class="drmc-btn-primary px-5 py-2 text-xs font-semibold sm:text-sm"
            @click="showEditDoneConfirm = true"
          >
            Done
          </button>
        </div>
      </div>
    </div>

    <PPMPConfirmModal
      :open="pendingRemoveItem !== null"
      title="Remove Procurement Item"
      description="Are you sure you want to remove this item from your PPMP?"
      confirm-label="Yes, Remove Item"
      @cancel="pendingRemoveItemId = null"
      @confirm="confirmRemoveItem"
    >
      <template v-if="pendingRemoveItem" #details>
        <div class="space-y-1.5">
          <p><span class="font-semibold text-slate-900">Item:</span> {{ getDescription(pendingRemoveItem) }}</p>
          <p><span class="font-semibold text-slate-900">Quantity:</span> {{ pendingRemoveItem.quantity }} {{ pendingRemoveItem.unit }}</p>
          <p><span class="font-semibold text-slate-900">Estimated Budget:</span> {{ formatCurrency(pendingRemoveItem.quantity * pendingRemoveItem.unitPrice) }}</p>
        </div>
      </template>
    </PPMPConfirmModal>

    <PPMPConfirmModal
      :open="showEditDoneConfirm && editingItem !== null"
      title="Confirm Item Changes"
      description="Please review the updated item details and allocations before saving."
      confirm-label="Confirm & Done"
      @cancel="showEditDoneConfirm = false"
      @confirm="confirmEditDone"
    >
      <template v-if="editingItem" #details>
        <div class="space-y-1.5">
          <p><span class="font-semibold text-slate-900">Item:</span> {{ getDescription(editingItem) }}</p>
          <p><span class="font-semibold text-slate-900">Total Quantity:</span> {{ editingItem.quantity }} {{ editingItem.unit }}</p>
          <p><span class="font-semibold text-slate-900">Estimated Budget:</span> {{ formatCurrency(editingItem.quantity * editingItem.unitPrice) }}</p>
          <div>
            <p class="font-semibold text-slate-900">
              {{ isSectionScopedUser ? 'Teams:' : 'Sub-Units:' }}
            </p>
            <ul class="mt-1 list-disc space-y-0.5 pl-4 text-slate-700">
              <template v-if="isSectionScopedUser">
                <li v-for="alloc in getItemTeamAllocations(editingItem)" :key="alloc.teamId">
                  {{ getTeamName(alloc.teamId) }} — {{ alloc.quantity }} {{ editingItem.unit }}
                </li>
              </template>
              <template v-else>
                <li v-for="alloc in editingItem.sectionAllocations ?? []" :key="alloc.sectionId">
                  {{ alloc.sectionName }} — {{ alloc.quantity }} {{ editingItem.unit }}
                </li>
              </template>
            </ul>
          </div>
        </div>
      </template>
    </PPMPConfirmModal>

    <PPMPConfirmModal
      :open="pendingRemoveAllocation !== null"
      :title="pendingRemoveAllocation?.type === 'team' ? 'Remove Team Allocation' : 'Remove Sub-Unit Allocation'"
      description="Remove this allocation from the item?"
      confirm-label="Yes, Remove"
      @cancel="pendingRemoveAllocation = null"
      @confirm="confirmRemoveAllocation"
    >
      <template v-if="pendingRemoveAllocation && editingItem" #details>
        <div class="space-y-1">
          <p><span class="font-semibold text-slate-900">Name:</span> {{ pendingRemoveAllocation.label }}</p>
          <p><span class="font-semibold text-slate-900">Quantity:</span> {{ pendingRemoveAllocation.quantity }} {{ editingItem.unit }}</p>
        </div>
      </template>
    </PPMPConfirmModal>
  </Teleport>
</template>