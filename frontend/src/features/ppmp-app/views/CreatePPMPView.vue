<script setup lang="ts">
import { ref } from 'vue'
import { ArrowLeft, Save, Send, AlertCircle, FileText, Printer, Building2, Settings, ChevronDown, HelpCircle, Copy, X } from '@lucide/vue'
import { RouterLink } from 'vue-router'

import { useCreatePPMPViewModel } from '../viewmodels/useCreatePPMPViewModel'
import CreatePPMPItemsSection from '../components/CreatePPMPItemsSection.vue'
import CreatePPMPPrintPreview from '../components/CreatePPMPPrintPreview.vue'
import PPMPConfirmModal from '../components/PPMPConfirmModal.vue'

const createPPMPViewModel = useCreatePPMPViewModel()

const {
  currentEndUserUnit,
  errorMessage,
  estimatedBudget,
  form,
  formatCurrency,
  hasLoadedPreferences,
  isLoading,
  isEditMode,
  editingDraftReference,
  showSubmitConfirmModal,
  confirmSubmitPPMP,
  cancelSubmitConfirm,
  isLoadingCategories,
  isSaving,
  onPlanningYearChange,
  planningYearCategories,
  planningYears,
  preferredCategories,
  navigateToPPMPList,
  savePPMP,
  selectedItems,
  selectedPlanningYearId,
  submissionType,
  planType,
  isAddendum,
  carriedFromReference,
  previousPPMPs,
  isLoadingPreviousPPMPs,
  isCloningPPMP,
  cloneSummary,
  loadPreviousPPMPs,
  cloneFromPreviousPPMP,
} = createPPMPViewModel

const showSaveDraftConfirm = ref(false)
const showNgpaGuide = ref(false)
const showCloneModal = ref(false)

async function openCloneModal(): Promise<void> {
  showCloneModal.value = true
  await loadPreviousPPMPs()
}

async function handleSelectCloneSource(ppmpId: number): Promise<void> {
  const result = await cloneFromPreviousPPMP(ppmpId)
  if (result) {
    showCloneModal.value = false
  }
}

function printPPMP(): void {
  window.print()
}

async function confirmSaveDraft(): Promise<void> {
  showSaveDraftConfirm.value = false
  await savePPMP(false)
}
</script>

<template>
  <div class="ppmp-shell mx-auto max-w-[1600px] space-y-5 pb-10">
    <!-- APPLICATION TOOLBAR -->
    <div class="print:hidden">
      <button
        type="button"
        class="mb-3 inline-flex items-center gap-1.5 text-xs font-semibold text-slate-500 transition-colors hover:text-brand-700"
        @click="navigateToPPMPList"
      >
        <ArrowLeft :size="15" />
        <span>Back to PPMP Submissions</span>
      </button>

      <div class="flex flex-col justify-between gap-3 sm:flex-row sm:items-center">
        <div>
          <h1 class="text-2xl font-bold tracking-tight text-slate-900">
            {{ isEditMode ? `Edit Draft PPMP (${editingDraftReference || ''})` : 'Create Project Procurement Management Plan' }}
          </h1>
          <p class="mt-1 text-sm text-slate-500">
            Review Procurement's default items by category, include the items your unit needs, and add unlisted requirements on the Additional Sheet.
          </p>
        </div>

        <div class="flex flex-wrap items-center gap-2.5 self-start sm:self-auto">
          <button
            v-if="!isEditMode && !isLoading"
            type="button"
            class="drmc-btn-secondary px-3.5 py-2 text-xs"
            :disabled="isSaving || isCloningPPMP"
            @click="openCloneModal"
          >
            <Copy :size="14" />
            Copy from Previous PPMP
          </button>

          <span
            class="inline-flex items-center gap-2 rounded-full bg-brand-50 px-3.5 py-1.5 text-xs font-semibold text-brand-700 ring-1 ring-inset ring-brand-600/20 tabular-nums"
          >
            <span class="h-2 w-2 rounded-full bg-brand-600"></span>
            {{ selectedItems.length }} item(s) budgeted
          </span>
        </div>
      </div>

      <!-- COMPACT 3-STEP QUICK GUIDE -->
      <div class="mt-3.5 grid grid-cols-1 gap-2 rounded-2xl border border-brand-200/80 bg-brand-50/40 px-4 py-2.5 sm:grid-cols-3">
        <div class="flex items-center gap-2.5">
          <span class="flex h-5 w-5 shrink-0 items-center justify-center rounded-full bg-brand-700 text-[11px] font-bold text-white">1</span>
          <p class="text-xs text-slate-700"><strong class="text-slate-900">Set Year &amp; Stage</strong> (Indicative / Final)</p>
        </div>
        <div class="flex items-center gap-2.5">
          <span class="flex h-5 w-5 shrink-0 items-center justify-center rounded-full bg-brand-700 text-[11px] font-bold text-white">2</span>
          <p class="text-xs text-slate-700"><strong class="text-slate-900">Pick Category &amp; Add Items</strong> (Catalogue / Additional)</p>
        </div>
        <div class="flex items-center gap-2.5">
          <span class="flex h-5 w-5 shrink-0 items-center justify-center rounded-full bg-brand-700 text-[11px] font-bold text-white">3</span>
          <p class="text-xs text-slate-700"><strong class="text-slate-900">Review &amp; Submit</strong> to Unit Head</p>
        </div>
      </div>
    </div>

    <!-- ERROR BANNER -->
    <div
      v-if="errorMessage"
      role="alert"
      aria-live="assertive"
      class="flex items-start gap-3 rounded-xl border border-red-200 bg-red-50 p-4 text-sm font-medium text-red-800 print:hidden"
    >
      <AlertCircle :size="18" aria-hidden="true" class="mt-0.5 shrink-0 text-red-600" />
      <p class="flex-1">{{ errorMessage }}</p>
    </div>

    <!-- INITIAL LOADING -->
    <div
      v-if="isLoading"
      class="drmc-card p-14 text-center text-sm text-slate-500 print:hidden"
    >
      <div
        class="mb-3 inline-block h-8 w-8 animate-spin rounded-full border-4 border-brand-700 border-t-transparent"
      ></div>
      <p class="font-medium text-slate-600">Loading departments and planning years...</p>
    </div>

    <template v-else>
      <div
        v-if="cloneSummary"
        role="status"
        aria-live="polite"
        class="rounded-xl border border-emerald-200 bg-emerald-50/90 p-4 text-sm font-medium text-emerald-950 print:hidden"
      >
        {{ cloneSummary }}
      </div>
      <div
        v-else-if="carriedFromReference"
        role="status"
        aria-live="polite"
        class="rounded-xl border border-emerald-200 bg-emerald-50/80 p-4 text-sm text-emerald-900 print:hidden"
      >
        Pre-filled from <span class="font-semibold">{{ carriedFromReference }}</span> as a
        <span class="font-semibold">{{ planType }}</span> PPMP draft. Review and adjust quantities or
        prices for your final post-GAA submission.
      </div>

      <!-- PLANNING YEAR & METADATA TOOLBAR (Aligned 4-column grid, non-sticky so it doesn't crowd scroll viewport) -->
      <div class="drmc-card bg-white p-5 print:hidden">
        <div class="grid grid-cols-1 items-start gap-4 lg:grid-cols-4">
          <!-- Planning Year -->
          <div>
            <label
              for="ppmp-planning-year"
              class="mb-1.5 block text-[11px] font-bold uppercase tracking-wider text-slate-500"
            >
              Planning Year
            </label>
            <select
              id="ppmp-planning-year"
              v-model.number="selectedPlanningYearId"
              class="drmc-input h-11 font-medium"
              :disabled="isLoadingCategories || isSaving || isEditMode"
              @change="onPlanningYearChange"
            >
              <option :value="null" disabled>Select planning year</option>
              <option
                v-for="year in planningYears"
                :key="year.planningYearId"
                :value="year.planningYearId"
              >
                Fiscal Year {{ year.year }}
              </option>
            </select>
          </div>

          <!-- End-User / Implementing Unit -->
          <div>
            <span class="mb-1.5 block text-[11px] font-bold uppercase tracking-wider text-slate-500">
              End-User / Implementing Unit
            </span>
            <div
              class="flex h-11 items-center gap-2.5 rounded-xl border border-slate-200 bg-slate-50/80 px-3.5 text-sm font-semibold text-slate-800"
              :title="currentEndUserUnit || 'Not assigned'"
            >
              <Building2 :size="16" class="shrink-0 text-slate-400" />
              <span class="truncate">
                {{ currentEndUserUnit || 'Not assigned' }}
              </span>
            </div>
          </div>

          <!-- PPMP Submission Type -->
          <div>
            <label
              for="ppmp-submission-type"
              class="mb-1.5 block text-[11px] font-bold uppercase tracking-wider text-slate-500"
            >
              PPMP Submission Type
            </label>
            <select
              id="ppmp-submission-type"
              v-model="submissionType"
              class="drmc-input h-11 font-medium"
              :disabled="isSaving || isEditMode"
            >
              <option value="Initial">Initial Annual PPMP (1 per unit/year)</option>
              <option value="Supplemental">Supplemental / Revised PPMP (As needed)</option>
            </select>
            <p class="mt-1 text-[11px] text-slate-500">
              1 Initial PPMP per year; Supplemental may be added anytime as needed.
            </p>
            <label
              v-if="submissionType === 'Supplemental'"
              class="mt-2 inline-flex items-center gap-2 text-xs font-semibold text-slate-700"
            >
              <input
                v-model="isAddendum"
                type="checkbox"
                class="h-4 w-4 rounded border-slate-300"
                :disabled="isSaving"
              />
              Mark as PPMP Addendum (HOP-QR-PRO-001)
            </label>
          </div>

          <!-- Plan Type (Indicative / Final) -->
          <div>
            <label
              for="ppmp-plan-type"
              class="mb-1.5 block text-[11px] font-bold uppercase tracking-wider text-slate-500"
            >
              Plan Stage (HOP-QR-PRO-001)
            </label>
            <select
              id="ppmp-plan-type"
              v-model="planType"
              class="drmc-input h-11 font-medium"
              :disabled="isSaving || isEditMode"
            >
              <option value="Indicative">Indicative — Preliminary (Before GAA / Final Budget)</option>
              <option value="Final">Final — Official (After GAA / WFP Budget Approval)</option>
            </select>
            <p class="mt-1 text-[11px] text-slate-500">
              Indicative before GAA approval; Final once official budget (WFP) is approved.
            </p>
          </div>
        </div>

        <!-- Collapsible NGPA Submission Rules Guide -->
        <div class="mt-3.5 border-t border-slate-100 pt-3">
          <button
            type="button"
            class="inline-flex items-center gap-1.5 text-xs font-semibold text-blue-700 transition hover:text-blue-900"
            @click="showNgpaGuide = !showNgpaGuide"
          >
            <HelpCircle :size="14" />
            <span>Need help? How PPMP submissions work (RA 12009 / NGPA)</span>
            <ChevronDown
              :size="14"
              class="transition-transform"
              :class="{ 'rotate-180': showNgpaGuide }"
            />
          </button>

          <div
            v-if="showNgpaGuide"
            class="mt-2.5 grid grid-cols-1 gap-2 rounded-xl border border-blue-200/80 bg-blue-50/70 px-4 py-3 text-xs text-blue-950 sm:grid-cols-2"
          >
            <p class="leading-relaxed text-blue-900/90">
              <strong>1. Annual Submissions:</strong> Submit <strong>1 Initial PPMP</strong> per fiscal year (<strong>Indicative</strong> before GAA approval; updated/reconciled to <strong>Final</strong> once GAA / WFP is approved).
            </p>
            <p class="leading-relaxed text-blue-900/90">
              <strong>2. Supplemental / Revised PPMPs:</strong> No fixed limit — submit whenever needed for new funds/sub-allotments, urgent hospital needs, WFP realignment, or failed-bidding reviews (consolidated into an <strong>Updated APP</strong>).
            </p>
          </div>
        </div>
      </div>

      <!-- CATEGORY LOADING -->
      <div
        v-if="isLoadingCategories"
        class="drmc-card p-14 text-center text-sm text-slate-500 print:hidden"
      >
        <div
          class="mb-2.5 inline-block h-6 w-6 animate-spin rounded-full border-2 border-brand-700 border-t-transparent"
        ></div>
        <p class="font-medium text-slate-600">Loading available categories...</p>
      </div>

      <template v-else>
        <!-- EMPTY STATES -->
        <div
          v-if="planningYearCategories.length === 0"
          class="rounded-xl border border-amber-200 bg-amber-50/80 p-6 text-center text-sm font-medium text-amber-800 print:hidden"
        >
          No active categories are assigned to this planning year. Please contact the Procurement
          Office.
        </div>

        <div
          v-else-if="hasLoadedPreferences && preferredCategories.length === 0"
          class="rounded-xl border border-amber-200 bg-amber-50/80 p-6 text-center print:hidden"
        >
          <AlertCircle class="mx-auto mb-2 h-8 w-8 text-amber-600" />
          <h3 class="text-sm font-bold text-amber-900">No Categories Visible</h3>
          <p class="mt-1 text-sm text-amber-800">
            Please configure your category preferences for this planning year before creating a
            PPMP.
          </p>
          <RouterLink
            to="/ppmp/preferences"
            class="drmc-btn-primary mt-4 inline-flex items-center gap-2 px-4 py-2 text-xs"
          >
            <Settings :size="15" />
            <span>Configure Category Preferences</span>
          </RouterLink>
        </div>

        <!-- ITEMS SECTION (Extra bottom margin prevents sticky footer from overlapping empty state CTA) -->
        <div class="pb-16">
          <CreatePPMPItemsSection :view-model="createPPMPViewModel" />
        </div>

        <!-- HIDDEN ON SCREEN, VISIBLE ONLY IN PRINT PREVIEW -->
        <CreatePPMPPrintPreview :view-model="createPPMPViewModel" />

        <!-- STICKY ACTION BAR -->
        <div
          class="drmc-card sticky bottom-4 z-20 border-slate-300/90 bg-white/95 p-4 shadow-xl backdrop-blur-md print:hidden"
        >
          <div class="flex flex-col gap-4 lg:flex-row lg:items-center lg:justify-between">
            <div class="flex items-center gap-3">
              <div class="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-brand-50 text-brand-700 ring-1 ring-inset ring-brand-600/20">
                <FileText :size="19" />
              </div>
              <div>
                <p class="text-[11px] font-bold uppercase tracking-wider text-slate-600">
                  Estimated Total Budget
                </p>
                <p class="text-lg font-extrabold text-brand-700 tabular-nums">
                  {{ formatCurrency(estimatedBudget) }}
                </p>
              </div>
            </div>

            <div class="flex flex-wrap items-center justify-end gap-2.5">
              <button
                type="button"
                :disabled="selectedItems.length === 0"
                class="drmc-btn-secondary inline-flex w-full items-center justify-center gap-1.5 sm:w-auto"
                @click="printPPMP"
              >
                <Printer :size="16" />
                <span>Print PPMP</span>
              </button>

              <button
                type="button"
                :disabled="isSaving || selectedItems.length === 0"
                class="drmc-btn-secondary inline-flex w-full items-center justify-center gap-1.5 sm:w-auto"
                @click="showSaveDraftConfirm = true"
              >
                <Save :size="16" />
                <span>Save as Draft</span>
              </button>

              <button
                type="button"
                :disabled="isSaving || selectedItems.length === 0"
                class="drmc-btn-primary inline-flex w-full items-center justify-center gap-1.5 sm:w-auto"
                @click="savePPMP(true)"
              >
                <Send :size="16" />
                <span>{{ isSaving ? 'Saving...' : 'Submit for Unit Head Approval' }}</span>
              </button>
            </div>
          </div>
        </div>
      </template>
    </template>

    <!-- IN-APP COPY FROM PREVIOUS PPMP MODAL -->
    <div
      v-if="showCloneModal"
      role="dialog"
      aria-modal="true"
      aria-labelledby="clone-ppmp-title"
      class="print:hidden fixed inset-0 z-50 flex items-center justify-center bg-slate-950/55 p-4 backdrop-blur-xs"
      @click.self="showCloneModal = false"
    >
      <div class="flex max-h-[85vh] w-full max-w-2xl flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-2xl">
        <div class="flex items-start justify-between gap-4 border-b border-slate-200 bg-slate-50/80 px-6 py-4">
          <div>
            <h2 id="clone-ppmp-title" class="text-lg font-bold text-slate-900">
              Copy Items from a Previous PPMP
            </h2>
            <p class="mt-1 text-xs text-slate-600">
              Saves time on recurring hospital supplies. Copied items automatically use the latest Procurement catalogue prices for your selected Fiscal Year and stay as an editable Draft.
            </p>
          </div>
          <button
            type="button"
            class="rounded-lg p-1.5 text-slate-400 hover:bg-slate-200/70 hover:text-slate-700"
            @click="showCloneModal = false"
          >
            <X :size="18" />
          </button>
        </div>

        <div class="flex-1 overflow-y-auto p-5">
          <div v-if="isLoadingPreviousPPMPs" class="py-10 text-center text-sm text-slate-500">
            Loading your unit's previous PPMPs...
          </div>

          <div
            v-else-if="previousPPMPs.length === 0"
            class="rounded-xl border border-dashed border-slate-300 bg-slate-50 px-6 py-10 text-center text-sm text-slate-600"
          >
            No previous PPMPs with items were found for your unit yet.
          </div>

          <div v-else class="space-y-2.5">
            <div
              v-for="prev in previousPPMPs"
              :key="prev.ppmpId"
              class="flex flex-col justify-between gap-3 rounded-xl border border-slate-200 bg-white p-4 transition hover:border-brand-400 hover:bg-brand-50/30 sm:flex-row sm:items-center"
            >
              <div class="min-w-0">
                <div class="flex flex-wrap items-center gap-2">
                  <span class="text-sm font-bold text-slate-900">{{ prev.ppmpReference }}</span>
                  <span class="rounded-full bg-slate-100 px-2 py-0.5 text-[11px] font-semibold text-slate-700">
                    FY {{ prev.planningYear }}
                  </span>
                  <span class="rounded-full bg-brand-50 px-2 py-0.5 text-[11px] font-semibold text-brand-700">
                    {{ prev.planType }} · {{ prev.ppmpType }}
                  </span>
                </div>
                <p class="mt-1 text-xs text-slate-500 tabular-nums">
                  {{ prev.itemCount }} item(s) · {{ formatCurrency(prev.estimatedBudget) }} · Status: {{ prev.status }}
                </p>
              </div>

              <button
                type="button"
                class="drmc-btn-primary shrink-0 px-3.5 py-2 text-xs"
                :disabled="isCloningPPMP"
                @click="handleSelectCloneSource(prev.ppmpId)"
              >
                <Copy :size="14" />
                {{ isCloningPPMP ? 'Copying...' : 'Copy into Draft' }}
              </button>
            </div>
          </div>
        </div>

        <div class="flex items-center justify-end border-t border-slate-200 bg-slate-50/80 px-6 py-3.5">
          <button
            type="button"
            class="drmc-btn-secondary px-4 py-2 text-xs"
            @click="showCloneModal = false"
          >
            Close
          </button>
        </div>
      </div>
    </div>

    <!-- IN-APP SAVE DRAFT CONFIRMATION MODAL -->
    <PPMPConfirmModal
      :open="showSaveDraftConfirm"
      title="Save PPMP as Draft"
      :description="`Save this PPMP draft with ${selectedItems.length} item(s) totaling ${formatCurrency(estimatedBudget)}? You can continue editing it later before submitting.`"
      :confirm-label="isSaving ? 'Saving...' : 'Confirm & Save Draft'"
      :busy="isSaving"
      @cancel="showSaveDraftConfirm = false"
      @confirm="confirmSaveDraft"
    />

    <!-- IN-APP SUBMIT CONFIRMATION MODAL -->
    <div
      v-if="showSubmitConfirmModal"
      role="dialog"
      aria-modal="true"
      aria-labelledby="submit-confirm-title"
      class="print:hidden fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs"
    >
      <div class="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <h2 id="submit-confirm-title" class="text-lg font-bold text-slate-900">
          Submit PPMP for Unit Head Approval
        </h2>
        <p class="mt-2 text-sm text-slate-600">
          Once submitted, this PPMP moves to your Unit Head's approval queue ({{ selectedItems.length }} item(s), {{ formatCurrency(estimatedBudget) }}). Continue?
        </p>
        <div class="mt-6 flex justify-end gap-2.5">
          <button
            type="button"
            :disabled="isSaving"
            class="drmc-btn-secondary"
            @click="cancelSubmitConfirm"
          >
            Cancel
          </button>
          <button
            type="button"
            :disabled="isSaving"
            class="drmc-btn-primary"
            @click="confirmSubmitPPMP"
          >
            {{ isSaving ? 'Submitting...' : 'Confirm & Submit' }}
          </button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@media print {
  .ppmp-shell {
    max-width: none !important;
    padding: 0 !important;
    margin: 0 !important;
  }
}
</style>