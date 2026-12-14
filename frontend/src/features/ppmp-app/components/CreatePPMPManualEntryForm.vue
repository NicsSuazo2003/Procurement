<script setup lang="ts">
import { computed, ref } from 'vue'
import { Plus, Trash2, ArrowLeft, ArrowRight, Check } from '@lucide/vue'

import PPMPConfirmModal from './PPMPConfirmModal.vue'
import PPMPProjectTypeField from './PPMPProjectTypeField.vue'
import PPMPSupportingDocumentsField from './PPMPSupportingDocumentsField.vue'
import type { PlanningYearCategoryDto } from '../models/master-data.types'
import type { CreatePPMPViewModel } from '../viewmodels/useCreatePPMPViewModel'
import { isPPMPProjectType } from '../models/ppmp-template.defaults'

type EntryViewModel = Pick<
  CreatePPMPViewModel,
  | 'addDraftSection'
  | 'addDraftTeamAllocation'
  | 'addManualItem'
  | 'availableTeams'
  | 'draftTotalQuantity'
  | 'formatCurrency'
  | 'getAvailableSections'
  | 'getAvailableTeamsForAllocations'
  | 'getItemDraft'
  | 'isSectionScopedUser'
  | 'isSaving'
  | 'loadAvailableTeams'
  | 'removeDraftSection'
  | 'removeDraftTeamAllocation'
>

const props = defineProps<{
  viewModel: EntryViewModel
  activeCategory: PlanningYearCategoryDto
}>()

const {
  addDraftSection,
  addDraftTeamAllocation,
  addManualItem,
  availableTeams,
  draftTotalQuantity,
  formatCurrency,
  getAvailableSections,
  getAvailableTeamsForAllocations,
  getItemDraft,
  isSectionScopedUser,
  isSaving,
  loadAvailableTeams,
  removeDraftSection,
  removeDraftTeamAllocation,
} = props.viewModel

const { activeCategory } = props

const currentStep = ref<1 | 2>(1)

const steps = computed(() => [
  { number: 1 as const, title: 'Project & Schedule', subtitle: 'Description, price & procurement plan' },
  {
    number: 2 as const,
    title: isSectionScopedUser.value ? 'Team & Quantity' : 'Sub-Unit Quantities',
    subtitle: isSectionScopedUser.value ? 'Select teams and allocate quantities' : 'Allocate & confirm',
  },
])

const currentDraft = computed(() => getItemDraft(activeCategory.categoryId))
const availableTeamsForCurrentDraft = computed(() =>
  getAvailableTeamsForAllocations(currentDraft.value.teamAllocations),
)
const hasValidTeamQuantities = computed(
  () =>
    currentDraft.value.teamAllocations.length > 0 &&
    currentDraft.value.teamAllocations.every(
      (allocation) => Number(allocation.quantity) > 0,
    ),
)

function getTeamName(teamId: number | null): string {
  return availableTeams.value.find((team) => team.teamId === teamId)?.teamName ?? 'Selected team'
}

const isStep1Valid = computed(() => {
  const d = currentDraft.value
  const monthPattern = /^\d{4}-(0[1-9]|1[0-2])$/
  const hasValidUnitPrice =
    Number.isFinite(Number(d.unitPrice)) &&
    Number(d.unitPrice) >= 0 &&
    Math.abs(Number(d.unitPrice) * 100 - Math.round(Number(d.unitPrice) * 100)) <= 0.000001

  return (
    d.generalDescriptionAndObjective.trim().length > 0 &&
    isPPMPProjectType(d.projectType) &&
    d.unit.trim().length > 0 &&
    hasValidUnitPrice &&
    d.preProcurementConference !== null &&
    d.recommendedModeOfProcurement.trim().length > 0 &&
    monthPattern.test(d.startOfProcurementActivity) &&
    monthPattern.test(d.endOfProcurementActivity) &&
    d.endOfProcurementActivity >= d.startOfProcurementActivity &&
    d.expectedDeliveryImplementationPeriod.trim().length > 0 &&
    d.sourceOfFunds.trim().length > 0 &&
    d.pendingAttachments.length > 0 &&
    d.attachedSupportingDocuments.trim().length > 0
  )
})

const step1MissingFields = computed<string[]>(() => {
  const d = currentDraft.value
  const missing: string[] = []
  if (!d.generalDescriptionAndObjective.trim()) missing.push('General Description')
  if (!isPPMPProjectType(d.projectType)) missing.push('Project Type')
  if (d.preProcurementConference === null) missing.push('Pre-Procurement Conference (Yes/No)')
  if (!d.unit.trim()) missing.push('Unit of Issue')
  const hasValidUnitPrice =
    Number.isFinite(Number(d.unitPrice)) &&
    Number(d.unitPrice) >= 0 &&
    Math.abs(Number(d.unitPrice) * 100 - Math.round(Number(d.unitPrice) * 100)) <= 0.000001
  if (!hasValidUnitPrice) missing.push('ABC / Unit')
  if (d.pendingAttachments.length === 0 || !d.attachedSupportingDocuments.trim()) {
    missing.push('At least 1 Supporting Document file')
  }
  return missing
})

function goToStep(step: 1 | 2): void {
  if (step === 2 && !isStep1Valid.value) return
  currentStep.value = step
}

const showAddConfirm = ref(false)

async function handleAddManualItem(): Promise<void> {
  showAddConfirm.value = false
  await addManualItem(activeCategory)
  if (currentDraft.value.generalDescriptionAndObjective.trim().length === 0) {
    currentStep.value = 1
  }
}
</script>

<template>
  <div class="flex flex-col bg-white">
    <!-- STEPPER BAR -->
    <div class="border-b border-slate-200/80 bg-slate-50/70 px-6 py-4 sm:px-7">
      <ol class="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <li
          v-for="step in steps"
          :key="step.number"
          class="flex items-center gap-3 rounded-xl border px-3.5 py-2.5 transition-all"
          :class="
            currentStep === step.number
              ? 'border-brand-600 bg-white shadow-2xs ring-1 ring-brand-600/20'
              : currentStep > step.number || isStep1Valid
                ? 'cursor-pointer border-brand-200 bg-brand-50/40 hover:bg-brand-50/70'
                : 'border-slate-200/80 bg-slate-100/60 opacity-70'
          "
          @click="goToStep(step.number)"
        >
          <span
            class="flex h-8 w-8 shrink-0 items-center justify-center rounded-full text-xs font-bold tabular-nums"
            :class="
              currentStep === step.number
                ? 'bg-brand-700 text-white'
                : currentStep > step.number
                  ? 'bg-brand-100 text-brand-800'
                  : 'bg-slate-200 text-slate-600'
            "
          >
            <Check v-if="currentStep > step.number" :size="15" />
            <span v-else>{{ step.number }}</span>
          </span>

          <div class="min-w-0">
            <p class="truncate text-xs font-bold text-slate-900 sm:text-sm">
              Step {{ step.number }}: {{ step.title }}
            </p>
            <p class="truncate text-xs text-slate-500">
              {{ step.subtitle }}
            </p>
          </div>
        </li>
      </ol>
    </div>

    <!-- STEP 1: PROJECT & PLANNING DETAILS -->
    <div v-if="currentStep === 1" class="space-y-6 p-6 sm:p-7">
      <div class="flex items-center gap-3">
        <div class="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-brand-50 text-brand-700 ring-1 ring-inset ring-brand-600/20">
          <Plus :size="18" />
        </div>
        <div>
          <h4 class="text-base font-bold text-slate-900">Additional Sheet Requirement</h4>
          <p class="text-xs text-slate-500 sm:text-sm">
            Encode requirements that are not listed in Procurement's default item catalogue.
          </p>
        </div>
      </div>

      <div class="grid grid-cols-1 gap-5 md:grid-cols-2">
        <div class="md:col-span-2">
          <label class="mb-2 block text-sm font-semibold text-slate-700">
            General Description and Objective of the Project to be Procured
            <span class="text-red-500">*</span>
          </label>
          <textarea
            v-model="currentDraft.generalDescriptionAndObjective"
            rows="3"
            maxlength="2000"
            placeholder="Describe the procurement project, its purpose, intended use, and objective."
            class="drmc-input resize-y text-base leading-relaxed"
            :disabled="isSaving"
          ></textarea>
          <p class="mt-1.5 text-xs text-slate-400">Maximum 2,000 characters.</p>
        </div>

        <div>
          <label class="mb-2 block text-sm font-semibold text-slate-700">
            Type of the Project to be Procured
            <span class="text-red-500">*</span>
          </label>
          <PPMPProjectTypeField
            v-model="currentDraft.projectType"
            :disabled="isSaving"
          />
        </div>

        <div>
          <label class="mb-2 block text-sm font-semibold text-slate-700">
            Pre-Procurement Conference
            <span class="text-red-500">*</span>
          </label>
          <select
            v-model="currentDraft.preProcurementConference"
            class="drmc-input"
            :disabled="isSaving"
          >
            <option :value="null" disabled>Select Yes or No</option>
            <option :value="true">Yes</option>
            <option :value="false">No</option>
          </select>
        </div>

        <div>
          <label class="mb-2 block text-sm font-semibold text-slate-700">
            Unit of Issue <span class="text-red-500">*</span>
          </label>
          <input
            v-model="currentDraft.unit"
            type="text"
            maxlength="50"
            placeholder="e.g. piece, box, ream"
            class="drmc-input"
            :disabled="isSaving"
          />
        </div>

        <div>
          <label class="mb-2 block text-sm font-semibold text-slate-700">
            ABC / Unit (₱) <span class="text-red-500">*</span>
          </label>
          <input
            v-model.number="currentDraft.unitPrice"
            type="number"
            min="0"
            step="0.01"
            class="drmc-input tabular-nums"
            :disabled="isSaving"
          />
        </div>
      </div>

      <PPMPSupportingDocumentsField
        v-model="currentDraft.attachedSupportingDocuments"
        v-model:pending-attachments="currentDraft.pendingAttachments"
        :disabled="isSaving"
        required
      />

      <!-- STEP 1 NAVIGATION -->
      <div class="flex flex-wrap items-center justify-between gap-3 border-t border-slate-200/80 pt-5">
        <div class="space-y-1">
          <p v-if="step1MissingFields.length > 0" class="text-xs font-medium text-amber-700">
            Still needed before continuing: {{ step1MissingFields.join(', ') }}
          </p>
          <p v-else class="text-xs font-medium text-emerald-700">
            Ready for the next step.
          </p>
          <p class="text-xs text-slate-500">
            Items entered here are PPMP line items and are not added to the official item catalogue.
          </p>
        </div>

        <button
          type="button"
          :disabled="!isStep1Valid"
          class="drmc-btn-primary px-5 py-2.5 text-sm"
          @click="currentStep = 2"
        >
          Next: {{ isSectionScopedUser ? 'Team & Quantity' : 'Sub-Unit Quantities' }}
          <ArrowRight :size="16" />
        </button>
      </div>
    </div>

    <!-- STEP 2: SUB-UNIT QUANTITIES & CONFIRM -->
    <div v-else class="space-y-6 p-6 sm:p-7">
      <!-- LIVE SUMMARY STRIP -->
      <div class="grid grid-cols-1 gap-4 rounded-2xl border border-brand-200 bg-brand-50/50 p-4 sm:grid-cols-3">
        <div class="min-w-0">
          <p class="text-xs font-semibold uppercase tracking-wider text-slate-500">Project</p>
          <p class="mt-1 truncate text-sm font-bold text-slate-900">
            {{ currentDraft.generalDescriptionAndObjective }}
          </p>
        </div>
        <div>
          <p class="text-xs font-semibold uppercase tracking-wider text-slate-500">
            {{ isSectionScopedUser ? 'Team Quantity' : 'Total Quantity' }}
          </p>
          <p class="mt-1 text-lg font-extrabold text-slate-900 tabular-nums">
            {{ draftTotalQuantity(currentDraft) }} {{ currentDraft.unit }}
          </p>
        </div>
        <div>
          <p class="text-xs font-semibold uppercase tracking-wider text-slate-500">
            Estimated Budget
          </p>
          <p class="mt-1 text-lg font-extrabold text-brand-700 tabular-nums">
            {{ formatCurrency(draftTotalQuantity(currentDraft) * currentDraft.unitPrice) }}
          </p>
        </div>
      </div>

      <div v-if="isSectionScopedUser">
        <label class="mb-2 block text-sm font-semibold text-slate-700">
          Teams Requiring This Item <span class="text-red-500">*</span>
        </label>
        <select
          class="drmc-input bg-white"
          :disabled="isSaving || availableTeamsForCurrentDraft.length === 0"
          @change="addDraftTeamAllocation(activeCategory.categoryId, $event)"
        >
          <option value="">
            {{
              availableTeamsForCurrentDraft.length
                ? 'Select a team...'
                : 'All available teams have been added'
            }}
          </option>
          <option
            v-for="team in availableTeamsForCurrentDraft"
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

      <div v-else>
        <label class="mb-2 block text-sm font-semibold text-slate-700">
          Add Sub-Unit Requiring This Item <span class="text-red-500">*</span>
        </label>
        <select
          class="drmc-input bg-white"
          :disabled="
            isSaving ||
            getAvailableSections(currentDraft.sectionAllocations).length === 0
          "
          @change="addDraftSection(activeCategory.categoryId, $event)"
        >
          <option value="">
            {{
              getAvailableSections(currentDraft.sectionAllocations).length
                ? 'Select a sub-unit to allocate quantity...'
                : 'All available sub-units have been added'
            }}
          </option>
          <option
            v-for="section in getAvailableSections(currentDraft.sectionAllocations)"
            :key="section.sectionId"
            :value="section.sectionId"
          >
            {{ section.sectionCode }} — {{ section.sectionName }}
          </option>
        </select>
      </div>

      <div
        v-if="
          isSectionScopedUser
            ? currentDraft.teamAllocations.length === 0
            : currentDraft.sectionAllocations.length === 0
        "
        class="rounded-2xl border border-dashed border-slate-300 bg-slate-50/60 px-4 py-8 text-center"
      >
        <p class="text-sm font-semibold text-slate-700">
          {{ isSectionScopedUser ? 'No teams selected yet.' : 'No sub-units selected yet.' }}
        </p>
        <p class="mt-1 text-xs text-slate-500">
          Choose {{ isSectionScopedUser ? 'a team' : 'a sub-unit' }} from the dropdown above and
          enter its requested quantity.
        </p>
      </div>

      <div v-else-if="isSectionScopedUser" class="space-y-3">
        <div
          v-for="allocation in currentDraft.teamAllocations"
          :key="allocation.teamId"
          class="grid grid-cols-1 items-end gap-3 rounded-xl border border-slate-200 bg-white p-4 shadow-2xs sm:grid-cols-[1fr_180px_auto]"
        >
          <div class="self-center">
            <p class="text-sm font-semibold text-slate-800">
              {{ getTeamName(allocation.teamId) }}
            </p>
          </div>

          <div>
            <label class="mb-1.5 block text-xs font-semibold text-slate-500">
              Quantity for this team ({{ currentDraft.unit }})
            </label>
            <input
              v-model.number="allocation.quantity"
              type="number"
              min="0.01"
              step="0.01"
              class="drmc-input text-center text-base font-bold tabular-nums"
              :disabled="isSaving"
            />
          </div>

          <button
            type="button"
            class="inline-flex min-h-[48px] items-center justify-center gap-1.5 rounded-xl border border-red-200 bg-white px-4 py-2.5 text-xs font-semibold text-red-600 transition hover:bg-red-50 sm:text-sm"
            :disabled="isSaving"
            @click="removeDraftTeamAllocation(activeCategory.categoryId, allocation.teamId)"
          >
            <Trash2 :size="15" />
            Remove
          </button>
        </div>
      </div>

      <div v-else class="space-y-3">
        <div
          v-for="allocation in currentDraft.sectionAllocations"
          :key="allocation.sectionId"
          class="grid grid-cols-1 items-end gap-3 rounded-xl border border-slate-200 bg-white p-4 shadow-2xs sm:grid-cols-[1fr_180px_auto]"
        >
          <div class="self-center">
            <p class="text-sm font-semibold text-slate-800">
              {{ allocation.sectionName }}
            </p>
            <p v-if="!isSectionScopedUser" class="text-xs text-slate-400 tabular-nums">
              Sub-Unit ID: {{ allocation.sectionId }}
            </p>
          </div>

          <div>
            <label class="mb-1.5 block text-xs font-semibold text-slate-500">
              Requested Quantity ({{ currentDraft.unit }})
            </label>
            <input
              v-model.number="allocation.quantity"
              type="number"
              min="0.01"
              step="0.01"
              class="drmc-input text-center text-base font-bold tabular-nums"
              :disabled="isSaving"
            />
          </div>

          <button
            v-if="!isSectionScopedUser"
            type="button"
            class="inline-flex min-h-[48px] items-center justify-center gap-1.5 rounded-xl border border-red-200 bg-white px-4 py-2.5 text-xs font-semibold text-red-600 transition hover:bg-red-50 sm:text-sm"
            :disabled="isSaving"
            @click="removeDraftSection(activeCategory.categoryId, allocation.sectionId)"
          >
            <Trash2 :size="15" />
            Remove
          </button>
        </div>
      </div>

      <!-- STEP 2 NAVIGATION -->
      <div class="flex flex-wrap items-center justify-between gap-3 border-t border-slate-200/80 pt-5">
        <button
          type="button"
          :disabled="isSaving"
          class="drmc-btn-secondary px-4 py-2.5 text-sm"
          @click="currentStep = 1"
        >
          <ArrowLeft :size="16" />
          Back: Project & Schedule
        </button>

        <div class="flex flex-col items-end gap-1.5">
          <p
            v-if="
              draftTotalQuantity(currentDraft) <= 0 ||
              (isSectionScopedUser && !hasValidTeamQuantities)
            "
            class="text-xs font-medium text-amber-700"
          >
            Select at least one {{ isSectionScopedUser ? 'team' : 'sub-unit' }} above and enter a quantity greater than 0.
          </p>
          <button
            type="button"
            :disabled="
              isSaving ||
              draftTotalQuantity(currentDraft) <= 0 ||
              (isSectionScopedUser && !hasValidTeamQuantities)
            "
            class="drmc-btn-primary px-6 py-2.5 text-sm"
            @click="showAddConfirm = true"
          >
            <Plus :size="17" />
            {{ isSaving ? 'Adding...' : 'Add Item to PPMP' }}
          </button>
        </div>
      </div>
    </div>

    <PPMPConfirmModal
      :open="showAddConfirm"
      title="Confirm Add Additional Sheet Item"
      description="Please review the project details and attached supporting documents before adding this item to your PPMP."
      :confirm-label="isSaving ? 'Adding...' : 'Confirm & Add Item'"
      :busy="isSaving"
      @cancel="showAddConfirm = false"
      @confirm="handleAddManualItem"
    >
      <template #details>
        <div class="space-y-1.5">
          <p><span class="font-semibold text-slate-900">Project:</span> {{ currentDraft.generalDescriptionAndObjective }}</p>
          <p><span class="font-semibold text-slate-900">Quantity:</span> {{ draftTotalQuantity(currentDraft) }} {{ currentDraft.unit }}</p>
          <p><span class="font-semibold text-slate-900">Estimated Budget:</span> {{ formatCurrency(draftTotalQuantity(currentDraft) * currentDraft.unitPrice) }}</p>
          <div>
            <p class="font-semibold text-slate-900">
              {{ isSectionScopedUser ? 'Teams:' : 'Sub-Units:' }}
            </p>
            <ul class="mt-1 list-disc space-y-0.5 pl-4 text-slate-700">
              <template v-if="isSectionScopedUser">
                <li v-for="alloc in currentDraft.teamAllocations" :key="alloc.teamId">
                  {{ getTeamName(alloc.teamId) }} — {{ alloc.quantity }} {{ currentDraft.unit }}
                </li>
              </template>
              <template v-else>
                <li v-for="alloc in currentDraft.sectionAllocations" :key="alloc.sectionId">
                  {{ alloc.sectionName }} — {{ alloc.quantity }} {{ currentDraft.unit }}
                </li>
              </template>
            </ul>
          </div>
          <p><span class="font-semibold text-slate-900">Attachments:</span> {{ currentDraft.attachedSupportingDocuments }}</p>
        </div>
      </template>
    </PPMPConfirmModal>
  </div>
</template>