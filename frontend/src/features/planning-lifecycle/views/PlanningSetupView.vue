<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import {
  CalendarRange,
  CheckCircle2,
  CheckSquare,
  Coins,
  Copy,
  Layers,
  ListPlus,
  Lock,
  LockOpen,
  Pencil,
  Plus,
  Power,
  RefreshCw,
  RotateCcw,
  Save,
  Search,
  Sparkles,
  Square,
  X,
} from '@lucide/vue'

import PPMPConfirmModal from '@/features/ppmp-app/components/PPMPConfirmModal.vue'
import PPMPPlanningFieldsForm from '@/features/ppmp-app/components/PPMPPlanningFieldsForm.vue'
import PlanningOptionsModal from '../components/PlanningOptionsModal.vue'
import CategoryItemPricesModal from '../components/CategoryItemPricesModal.vue'
import { getPPMPTemplateDefaults } from '@/features/ppmp-app/models/ppmp-template.defaults'
import { masterDataApiService } from '@/features/ppmp-app/services/masterDataApiService'
import type {
  PlanningYearCategoryDto,
  PlanningYearDto,
  ProcurementCategoryDto,
} from '@/features/ppmp-app/models/master-data.types'
import type { PPMPPlanningFields } from '@/features/ppmp-app/models/ppmp.types'

const planningYears = ref<PlanningYearDto[]>([])
const selectedPlanningYearId = ref<number | null>(null)
const categories = ref<PlanningYearCategoryDto[]>([])
const masterCategories = ref<ProcurementCategoryDto[]>([])
const searchQuery = ref('')
const configFilter = ref<'all' | 'configured' | 'default'>('all')

// Create Planning Year modal
const showNewYearModal = ref(false)
const newYearValue = ref<number>(new Date().getFullYear() + 1)

// Toggle Year Open/Closed confirmation
const pendingYearStatus = ref<'Open' | 'Closed' | null>(null)

// Assign Category modal
const showAssignModal = ref(false)
const selectedMasterCategoryId = ref<number | 'ALL'>('ALL')

// Copy from another year modal
const showCopyYearModal = ref(false)
const copySourceYearId = ref<number | null>(null)
const copyShiftDefaults = ref(true)

// Toggle category active status confirmation
const pendingCategoryStatus = ref<PlanningYearCategoryDto | null>(null)

// Manage Mode/Fund Source choices modal
const showOptionsModal = ref(false)
const pricingCategory = ref<PlanningYearCategoryDto | null>(null)

const loading = ref(false)
const saving = ref(false)
const errorMessage = ref('')
const successMessage = ref('')

// Single-category editor state
const editingCategory = ref<PlanningYearCategoryDto | null>(null)
const editFields = ref<PPMPPlanningFields>({
  recommendedModeOfProcurement: 'Public Bidding',
  startOfProcurementActivity: '',
  endOfProcurementActivity: '',
  expectedDeliveryImplementationPeriod: '',
  sourceOfFunds: 'GAA',
  attachedSupportingDocuments: '',
})
const confirmSingleAction = ref<'save' | 'reset' | null>(null)

// Bulk selection & apply state
const selectedIds = ref<number[]>([])
const showBulkPanel = ref(false)
const showBulkConfirm = ref(false)
const bulkFields = ref<PPMPPlanningFields>({
  recommendedModeOfProcurement: 'Public Bidding',
  startOfProcurementActivity: '',
  endOfProcurementActivity: '',
  expectedDeliveryImplementationPeriod: '',
  sourceOfFunds: 'GAA',
  attachedSupportingDocuments: '',
})

const selectedYearObj = computed(
  () =>
    planningYears.value.find(
      (y) => y.planningYearId === selectedPlanningYearId.value,
    ) ?? null,
)

const activeYearNumber = computed(
  () => selectedYearObj.value?.year ?? new Date().getFullYear() + 1,
)

const unassignedMasterCategories = computed(() => {
  const assignedIds = new Set(categories.value.map((c) => c.categoryId))
  return masterCategories.value.filter(
    (c) => c.isActive && !assignedIds.has(c.categoryId),
  )
})

const otherPlanningYears = computed(() =>
  planningYears.value.filter(
    (y) => y.planningYearId !== selectedPlanningYearId.value,
  ),
)

const filteredCategories = computed(() => {
  const query = searchQuery.value.trim().toLowerCase()
  return categories.value.filter((c) => {
    const matchesConfig =
      configFilter.value === 'all'
        ? true
        : configFilter.value === 'configured'
          ? hasCustomConfig(c)
          : !hasCustomConfig(c)
    const matchesQuery =
      !query ||
      c.categoryName.toLowerCase().includes(query) ||
      c.categoryCode.toLowerCase().includes(query)
    return matchesConfig && matchesQuery
  })
})

const MONTH_NAMES = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'] as const

function formatMonthLabel(ym: string): string {
  const match = /^(\d{4})-(0[1-9]|1[0-2])$/.exec(ym.trim())
  if (!match) return ym || '—'
  const monthIdx = Number(match[2]) - 1
  return `${MONTH_NAMES[monthIdx] ?? match[2]} ${match[1]}`
}

const configuredCount = computed(
  () => categories.value.filter((c) => hasCustomConfig(c)).length,
)

const allFilteredSelected = computed(
  () =>
    filteredCategories.value.length > 0 &&
    filteredCategories.value.every((c) =>
      selectedIds.value.includes(c.planningYearCategoryId),
    ),
)

function hasCustomConfig(category: PlanningYearCategoryDto): boolean {
  return Boolean(
    category.defaultModeOfProcurement ||
      category.defaultStartOfProcurementActivity ||
      category.defaultEndOfProcurementActivity ||
      category.defaultExpectedDeliveryImplementationPeriod ||
      category.defaultSourceOfFunds,
  )
}

function getEffectiveDefaults(category: PlanningYearCategoryDto): PPMPPlanningFields {
  return getPPMPTemplateDefaults(category.categoryName, undefined, category)
}

function initBulkFieldsForYear(year: number): void {
  bulkFields.value = {
    recommendedModeOfProcurement: 'Public Bidding',
    startOfProcurementActivity: `${year}-01`,
    endOfProcurementActivity: `${year}-03`,
    expectedDeliveryImplementationPeriod: `April ${year}`,
    sourceOfFunds: 'GAA',
    attachedSupportingDocuments: '',
  }
}

function applyBulkPreset(preset: 'epa' | 'q1'): void {
  const year = activeYearNumber.value
  if (preset === 'epa') {
    bulkFields.value = {
      ...bulkFields.value,
      recommendedModeOfProcurement: 'Public Bidding',
      startOfProcurementActivity: `${year - 1}-10`,
      endOfProcurementActivity: `${year}-01`,
      expectedDeliveryImplementationPeriod: `January ${year}`,
    }
    return
  }

  bulkFields.value = {
    ...bulkFields.value,
    recommendedModeOfProcurement: 'Public Bidding',
    startOfProcurementActivity: `${year}-01`,
    endOfProcurementActivity: `${year}-03`,
    expectedDeliveryImplementationPeriod: `April ${year}`,
  }
}

async function loadPlanningYears(): Promise<void> {
  loading.value = true
  errorMessage.value = ''
  try {
    const [years, allMasterCats] = await Promise.all([
      masterDataApiService.getPlanningYears(),
      masterDataApiService.getProcurementCategories(),
    ])
    planningYears.value = years
    masterCategories.value = allMasterCats
    const preferred =
      years.find((y) => y.planningYearId === selectedPlanningYearId.value) ??
      years.find((y) => y.status === 'Open' || y.status === 'Active') ??
      years[0] ??
      null
    selectedPlanningYearId.value = preferred?.planningYearId ?? null
    if (selectedPlanningYearId.value) {
      await loadCategories(selectedPlanningYearId.value)
    } else {
      categories.value = []
    }
  } catch (error) {
    errorMessage.value =
      error instanceof Error ? error.message : 'Unable to load planning years.'
  } finally {
    loading.value = false
  }
}

function openNewYearModal(): void {
  const maxYear = planningYears.value.reduce(
    (max, y) => Math.max(max, y.year),
    new Date().getFullYear(),
  )
  newYearValue.value = maxYear + 1
  errorMessage.value = ''
  showNewYearModal.value = true
}

async function confirmCreatePlanningYear(): Promise<void> {
  if (saving.value) return
  showNewYearModal.value = false
  saving.value = true
  errorMessage.value = ''
  successMessage.value = ''

  try {
    const created = await masterDataApiService.createPlanningYear(
      Number(newYearValue.value),
    )
    planningYears.value = [created, ...planningYears.value]
    selectedPlanningYearId.value = created.planningYearId
    await loadCategories(created.planningYearId)
    successMessage.value = `Created Planning Year FY ${created.year}. You can now assign or copy categories for it.`
  } catch (error) {
    errorMessage.value =
      error instanceof Error ? error.message : 'Unable to create planning year.'
  } finally {
    saving.value = false
  }
}

async function confirmToggleYearStatus(): Promise<void> {
  if (!selectedYearObj.value || !pendingYearStatus.value || saving.value) return
  const targetYear = selectedYearObj.value
  const nextStatus = pendingYearStatus.value
  pendingYearStatus.value = null
  saving.value = true
  errorMessage.value = ''
  successMessage.value = ''

  try {
    await masterDataApiService.updatePlanningYearStatus(
      targetYear.planningYearId,
      nextStatus,
    )
    planningYears.value = planningYears.value.map((y) =>
      y.planningYearId === targetYear.planningYearId
        ? { ...y, status: nextStatus }
        : y,
    )
    successMessage.value = `FY ${targetYear.year} is now ${nextStatus}.`
  } catch (error) {
    errorMessage.value =
      error instanceof Error ? error.message : 'Unable to update planning year status.'
  } finally {
    saving.value = false
  }
}

function openAssignCategoryModal(): void {
  selectedMasterCategoryId.value =
    unassignedMasterCategories.value.length > 0 ? 'ALL' : 'ALL'
  errorMessage.value = ''
  showAssignModal.value = true
}

async function confirmAssignCategories(): Promise<void> {
  if (saving.value) return
  if (!selectedPlanningYearId.value) {
    errorMessage.value =
      'No Fiscal Year is selected. Please select or create a Fiscal Year first.'
    showAssignModal.value = false
    return
  }

  const targets =
    selectedMasterCategoryId.value === 'ALL'
      ? unassignedMasterCategories.value
      : unassignedMasterCategories.value.filter(
          (c) => Number(c.categoryId) === Number(selectedMasterCategoryId.value),
        )

  if (targets.length === 0) {
    errorMessage.value = 'No unassigned categories matched your selection.'
    showAssignModal.value = false
    return
  }

  saving.value = true
  errorMessage.value = ''
  successMessage.value = ''

  try {
    const createdRows: PlanningYearCategoryDto[] = []
    for (const cat of targets) {
      const created = await masterDataApiService.assignPlanningYearCategory(
        selectedPlanningYearId.value,
        cat.categoryId,
      )
      createdRows.push(created)
    }
    categories.value = [...categories.value, ...createdRows].sort((a, b) =>
      a.categoryName.localeCompare(b.categoryName),
    )
    successMessage.value = `Assigned ${createdRows.length} categor${createdRows.length === 1 ? 'y' : 'ies'} to FY ${activeYearNumber.value}.`
    showAssignModal.value = false
  } catch (error) {
    errorMessage.value =
      error instanceof Error ? error.message : 'Unable to assign categories.'
    showAssignModal.value = false
  } finally {
    saving.value = false
  }
}

function openCopyYearModal(): void {
  copySourceYearId.value = otherPlanningYears.value[0]?.planningYearId ?? null
  copyShiftDefaults.value = true
  errorMessage.value = ''
  showCopyYearModal.value = true
}

async function confirmCopyFromYear(): Promise<void> {
  if (
    !selectedPlanningYearId.value ||
    !copySourceYearId.value ||
    saving.value
  ) {
    return
  }

  const sourceYearObj = planningYears.value.find(
    (y) => y.planningYearId === copySourceYearId.value,
  )
  const targetYearId = selectedPlanningYearId.value
  const targetYearNum = activeYearNumber.value

  showCopyYearModal.value = false
  saving.value = true
  errorMessage.value = ''
  successMessage.value = ''

  try {
    const sourceCats = await masterDataApiService.getPlanningYearCategories(
      copySourceYearId.value,
    )
    const existingIds = new Set(categories.value.map((c) => c.categoryId))
    const toCopy = sourceCats.filter((c) => c.isActive && !existingIds.has(c.categoryId))

    if (toCopy.length === 0) {
      successMessage.value = `All active categories from FY ${sourceYearObj?.year ?? ''} are already assigned to FY ${targetYearNum}.`
      return
    }

    const shiftMonth = (ym: string | null, delta: number): string | null => {
      if (!ym) return null
      const m = /^(\d{4})-(0[1-9]|1[0-2])$/.exec(ym)
      if (!m) return ym
      return `${Number(m[1]) + delta}-${m[2]}`
    }

    const delta = sourceYearObj ? targetYearNum - sourceYearObj.year : 0
    const createdList: PlanningYearCategoryDto[] = []

    for (const src of toCopy) {
      const assigned = await masterDataApiService.assignPlanningYearCategory(
        targetYearId,
        src.categoryId,
      )

      const hasSrcDefaults = Boolean(
        src.defaultModeOfProcurement ||
          src.defaultStartOfProcurementActivity ||
          src.defaultEndOfProcurementActivity ||
          src.defaultExpectedDeliveryImplementationPeriod ||
          src.defaultSourceOfFunds,
      )

      if (copyShiftDefaults.value && hasSrcDefaults) {
        const updated = await masterDataApiService.updatePlanningYearCategoryDefaults(
          assigned.planningYearCategoryId,
          {
            defaultModeOfProcurement: src.defaultModeOfProcurement,
            defaultStartOfProcurementActivity: shiftMonth(
              src.defaultStartOfProcurementActivity,
              delta,
            ),
            defaultEndOfProcurementActivity: shiftMonth(
              src.defaultEndOfProcurementActivity,
              delta,
            ),
            defaultExpectedDeliveryImplementationPeriod:
              src.defaultExpectedDeliveryImplementationPeriod && sourceYearObj
                ? src.defaultExpectedDeliveryImplementationPeriod.replace(
                    new RegExp(`\\b${sourceYearObj.year}\\b`, 'g'),
                    String(targetYearNum),
                  )
                : src.defaultExpectedDeliveryImplementationPeriod,
            defaultSourceOfFunds: src.defaultSourceOfFunds,
          },
        )
        createdList.push(updated)
      } else {
        createdList.push(assigned)
      }
    }

    categories.value = [...categories.value, ...createdList].sort((a, b) =>
      a.categoryName.localeCompare(b.categoryName),
    )
    successMessage.value = `Copied ${createdList.length} categories from FY ${sourceYearObj?.year ?? ''} to FY ${targetYearNum}.`
  } catch (error) {
    errorMessage.value =
      error instanceof Error ? error.message : 'Unable to copy categories from source year.'
  } finally {
    saving.value = false
  }
}

async function confirmToggleCategoryStatus(): Promise<void> {
  if (!pendingCategoryStatus.value || saving.value) return
  const target = pendingCategoryStatus.value
  const nextActive = !target.isActive
  pendingCategoryStatus.value = null
  saving.value = true
  errorMessage.value = ''

  try {
    await masterDataApiService.setPlanningYearCategoryActiveStatus(
      target.planningYearCategoryId,
      nextActive,
    )
    categories.value = categories.value.map((c) =>
      c.planningYearCategoryId === target.planningYearCategoryId
        ? { ...c, isActive: nextActive }
        : c,
    )
    successMessage.value = `${target.categoryName} is now ${nextActive ? 'Active' : 'Inactive'} for FY ${target.year}.`
  } catch (error) {
    errorMessage.value =
      error instanceof Error ? error.message : 'Unable to update category status.'
  } finally {
    saving.value = false
  }
}

async function loadCategories(planningYearId: number): Promise<void> {
  loading.value = true
  errorMessage.value = ''
  editingCategory.value = null
  selectedIds.value = []
  initBulkFieldsForYear(activeYearNumber.value)
  try {
    categories.value = await masterDataApiService.getPlanningYearCategories(planningYearId)
  } catch (error) {
    errorMessage.value =
      error instanceof Error ? error.message : 'Unable to load planning year categories.'
  } finally {
    loading.value = false
  }
}

function toggleSelectCategory(id: number): void {
  if (selectedIds.value.includes(id)) {
    selectedIds.value = selectedIds.value.filter((x) => x !== id)
  } else {
    selectedIds.value = [...selectedIds.value, id]
  }
}

function toggleSelectAllFiltered(): void {
  if (allFilteredSelected.value) {
    const filteredSet = new Set(
      filteredCategories.value.map((c) => c.planningYearCategoryId),
    )
    selectedIds.value = selectedIds.value.filter((id) => !filteredSet.has(id))
  } else {
    const merged = new Set([
      ...selectedIds.value,
      ...filteredCategories.value.map((c) => c.planningYearCategoryId),
    ])
    selectedIds.value = Array.from(merged)
  }
}

function selectUnconfigured(): void {
  selectedIds.value = filteredCategories.value
    .filter((c) => !hasCustomConfig(c))
    .map((c) => c.planningYearCategoryId)
  if (selectedIds.value.length > 0) {
    showBulkPanel.value = true
  }
}

function startEditing(category: PlanningYearCategoryDto): void {
  errorMessage.value = ''
  successMessage.value = ''
  editingCategory.value = category
  editFields.value = getEffectiveDefaults(category)
}

async function executeSingleAction(): Promise<void> {
  if (!editingCategory.value || !confirmSingleAction.value || saving.value) return
  const action = confirmSingleAction.value
  confirmSingleAction.value = null
  errorMessage.value = ''
  successMessage.value = ''
  saving.value = true

  try {
    const payload =
      action === 'reset'
        ? {
            defaultModeOfProcurement: null,
            defaultStartOfProcurementActivity: null,
            defaultEndOfProcurementActivity: null,
            defaultExpectedDeliveryImplementationPeriod: null,
            defaultSourceOfFunds: null,
          }
        : {
            defaultModeOfProcurement:
              editFields.value.recommendedModeOfProcurement.trim() || null,
            defaultStartOfProcurementActivity:
              editFields.value.startOfProcurementActivity || null,
            defaultEndOfProcurementActivity:
              editFields.value.endOfProcurementActivity || null,
            defaultExpectedDeliveryImplementationPeriod:
              editFields.value.expectedDeliveryImplementationPeriod.trim() || null,
            defaultSourceOfFunds: editFields.value.sourceOfFunds.trim() || null,
          }

    const updated = await masterDataApiService.updatePlanningYearCategoryDefaults(
      editingCategory.value.planningYearCategoryId,
      payload,
    )

    categories.value = categories.value.map((c) =>
      c.planningYearCategoryId === updated.planningYearCategoryId ? updated : c,
    )
    successMessage.value =
      action === 'reset'
        ? `Reset ${updated.categoryName} (FY ${updated.year}) to year defaults.`
        : `Saved planning defaults for ${updated.categoryName} (FY ${updated.year}).`
    editingCategory.value = null
  } catch (error) {
    errorMessage.value =
      error instanceof Error ? error.message : 'Unable to update category planning defaults.'
  } finally {
    saving.value = false
  }
}

async function executeBulkApply(): Promise<void> {
  if (selectedIds.value.length === 0 || saving.value) return
  showBulkConfirm.value = false
  errorMessage.value = ''
  successMessage.value = ''
  saving.value = true

  try {
    const payload = {
      defaultModeOfProcurement:
        bulkFields.value.recommendedModeOfProcurement.trim() || null,
      defaultStartOfProcurementActivity:
        bulkFields.value.startOfProcurementActivity || null,
      defaultEndOfProcurementActivity:
        bulkFields.value.endOfProcurementActivity || null,
      defaultExpectedDeliveryImplementationPeriod:
        bulkFields.value.expectedDeliveryImplementationPeriod.trim() || null,
      defaultSourceOfFunds: bulkFields.value.sourceOfFunds.trim() || null,
    }

    const updatedRows = await Promise.all(
      selectedIds.value.map((id) =>
        masterDataApiService.updatePlanningYearCategoryDefaults(id, payload),
      ),
    )

    const updatedMap = new Map(
      updatedRows.map((row) => [row.planningYearCategoryId, row]),
    )
    categories.value = categories.value.map(
      (c) => updatedMap.get(c.planningYearCategoryId) ?? c,
    )

    successMessage.value = `Applied planning defaults to ${updatedRows.length} categor${updatedRows.length === 1 ? 'y' : 'ies'} for FY ${activeYearNumber.value}.`
    selectedIds.value = []
    showBulkPanel.value = false
  } catch (error) {
    errorMessage.value =
      error instanceof Error ? error.message : 'Unable to bulk-apply planning defaults.'
  } finally {
    saving.value = false
  }
}

onMounted(() => {
  void loadPlanningYears()
})
</script>

<template>
  <div class="mx-auto max-w-7xl space-y-6">
    <!-- Page Header -->
    <div class="flex flex-col justify-between gap-4 lg:flex-row lg:items-center">
      <div class="flex items-start gap-3.5">
        <div class="flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl bg-brand-50 text-brand-700 ring-1 ring-inset ring-brand-600/20">
          <CalendarRange :size="24" />
        </div>
        <div class="min-w-0">
          <h1 class="text-2xl font-bold tracking-tight text-slate-900">
            Planning Year &amp; Category Setup
          </h1>
          <p class="mt-0.5 text-sm text-slate-500">
            Configure fiscal years, default procurement schedules, and dropdown choices before End-Users submit PPMPs.
          </p>
        </div>
      </div>

      <div class="flex flex-wrap items-center gap-2 lg:shrink-0">
        <button
          type="button"
          class="drmc-btn-secondary shrink-0"
          :disabled="saving"
          @click="showOptionsModal = true"
        >
          <ListPlus :size="16" />
          Dropdown Choices
        </button>

        <button
          type="button"
          class="drmc-btn-primary shrink-0"
          :disabled="saving"
          @click="openNewYearModal"
        >
          <Plus :size="16" />
          New Fiscal Year
        </button>

        <button
          type="button"
          class="inline-flex h-10 w-10 shrink-0 items-center justify-center rounded-xl border border-slate-200 bg-white text-slate-600 transition hover:bg-slate-50 hover:text-slate-900 disabled:opacity-50"
          title="Refresh categories"
          aria-label="Refresh categories"
          :disabled="loading || saving"
          @click="selectedPlanningYearId && loadCategories(selectedPlanningYearId)"
        >
          <RefreshCw :size="16" :class="{ 'animate-spin': loading }" />
        </button>
      </div>
    </div>

    <!-- 3-Step Plain-English Guide -->
    <div class="grid grid-cols-1 gap-3 rounded-2xl border border-brand-200/80 bg-brand-50/40 p-4 sm:grid-cols-3">
      <div class="flex items-start gap-2.5">
        <span class="flex h-6 w-6 shrink-0 items-center justify-center rounded-full bg-brand-700 text-xs font-bold text-white">1</span>
        <p class="text-xs leading-relaxed text-slate-700">
          <strong class="block text-slate-900">Pick or create a Fiscal Year</strong>
          Choose the year below, or click <strong>New Fiscal Year</strong> to open next year.
        </p>
      </div>
      <div class="flex items-start gap-2.5">
        <span class="flex h-6 w-6 shrink-0 items-center justify-center rounded-full bg-brand-700 text-xs font-bold text-white">2</span>
        <p class="text-xs leading-relaxed text-slate-700">
          <strong class="block text-slate-900">Review or update categories</strong>
          Check boxes for <strong>Bulk Update</strong> or click <strong>Edit Settings</strong> on a single row.
        </p>
      </div>
      <div class="flex items-start gap-2.5">
        <span class="flex h-6 w-6 shrink-0 items-center justify-center rounded-full bg-brand-700 text-xs font-bold text-white">3</span>
        <p class="text-xs leading-relaxed text-slate-700">
          <strong class="block text-slate-900">Manage dropdown choices</strong>
          Use <strong>Dropdown Choices</strong> at the top right to add new Modes or Fund Sources.
        </p>
      </div>
    </div>

    <!-- Notifications -->
    <div
      v-if="successMessage"
      role="status"
      class="flex items-center gap-2 rounded-xl border border-brand-200 bg-brand-50 px-4 py-3 text-sm font-medium text-brand-800"
    >
      <CheckCircle2 :size="17" class="shrink-0" />
      <span>{{ successMessage }}</span>
    </div>

    <div
      v-if="errorMessage"
      role="alert"
      class="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm font-medium text-red-700"
    >
      {{ errorMessage }}
    </div>

    <!-- Summary Strip -->
    <div class="grid grid-cols-1 gap-4 sm:grid-cols-3">
      <div class="drmc-card p-4">
        <p class="text-xs font-semibold uppercase tracking-wider text-slate-500">Fiscal Year</p>
        <p class="mt-1 text-2xl font-bold text-slate-900 tabular-nums">
          FY {{ activeYearNumber }}
        </p>
      </div>
      <div class="drmc-card p-4">
        <p class="text-xs font-semibold uppercase tracking-wider text-slate-500">Assigned Categories</p>
        <p class="mt-1 text-2xl font-bold text-slate-900 tabular-nums">{{ categories.length }}</p>
      </div>
      <div class="drmc-card p-4">
        <p class="text-xs font-semibold uppercase tracking-wider text-slate-500">Customized Categories</p>
        <p class="mt-1 text-2xl font-bold text-brand-700 tabular-nums">
          {{ configuredCount }} / {{ categories.length }}
        </p>
      </div>
    </div>

    <!-- Single-Category Editor Modal -->
    <div
      v-if="editingCategory"
      class="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs"
      @click.self="!saving && (editingCategory = null)"
    >
      <div class="max-h-[90vh] w-full max-w-3xl space-y-5 overflow-y-auto rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <div class="flex items-start justify-between gap-3">
          <div>
            <p class="text-xs font-semibold uppercase tracking-wider text-brand-700">
              Editing FY {{ editingCategory.year }} Category Settings
            </p>
            <h2 class="text-lg font-bold text-slate-900">
              {{ editingCategory.categoryCode }} — {{ editingCategory.categoryName }}
            </h2>
          </div>

          <button
            type="button"
            class="rounded-lg p-1.5 text-slate-400 hover:bg-slate-100 hover:text-slate-600"
            :disabled="saving"
            @click="editingCategory = null"
          >
            <X :size="18" />
          </button>
        </div>

        <PPMPPlanningFieldsForm
          v-model="editFields"
          :allow-override="true"
          :disabled="saving"
          hide-supporting-documents
        />

        <div class="flex flex-wrap items-center justify-between gap-2.5 border-t border-slate-200/80 pt-4">
          <button
            v-if="hasCustomConfig(editingCategory)"
            type="button"
            class="inline-flex items-center gap-1.5 rounded-xl border border-slate-300 bg-white px-4 py-2 text-xs font-semibold text-slate-700 transition hover:bg-slate-50"
            :disabled="saving"
            @click="confirmSingleAction = 'reset'"
          >
            <RotateCcw :size="14" />
            Reset to Automatic Default
          </button>
          <span v-else />

          <div class="flex items-center gap-2.5">
            <button
              type="button"
              class="drmc-btn-secondary px-4 py-2 text-xs sm:text-sm"
              :disabled="saving"
              @click="editingCategory = null"
            >
              Cancel
            </button>
            <button
              type="button"
              class="drmc-btn-primary px-5 py-2 text-xs sm:text-sm"
              :disabled="saving"
              @click="confirmSingleAction = 'save'"
            >
              <Save :size="14" />
              Save Settings
            </button>
          </div>
        </div>
      </div>
    </div>

    <!-- Bulk Apply Modal -->
    <div
      v-if="showBulkPanel"
      class="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs"
      @click.self="!saving && (showBulkPanel = false)"
    >
      <div class="max-h-[90vh] w-full max-w-3xl space-y-5 overflow-y-auto rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <div class="flex items-start justify-between gap-3">
          <div class="flex items-center gap-2.5">
            <div class="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-brand-50 text-brand-700 ring-1 ring-inset ring-brand-600/20">
              <Layers :size="18" />
            </div>
            <div>
              <h2 class="text-lg font-bold text-slate-900">
                Bulk Apply Defaults ({{ selectedIds.length }} selected)
              </h2>
              <p class="text-xs text-slate-500">
                Apply the same Mode, Fund Source, and Schedule across all checked categories.
              </p>
            </div>
          </div>

          <button
            type="button"
            class="rounded-lg p-1.5 text-slate-400 hover:bg-slate-100 hover:text-slate-600"
            :disabled="saving"
            @click="showBulkPanel = false"
          >
            <X :size="18" />
          </button>
        </div>

        <div class="flex flex-wrap items-center gap-2">
          <button
            type="button"
            class="inline-flex items-center gap-1 rounded-lg border border-brand-200 bg-brand-50/50 px-3 py-1.5 text-xs font-semibold text-brand-800 hover:bg-brand-100/70"
            @click="applyBulkPreset('epa')"
          >
            <Sparkles :size="13" />
            Preset: EPA (Oct {{ activeYearNumber - 1 }} – Jan {{ activeYearNumber }})
          </button>
          <button
            type="button"
            class="inline-flex items-center gap-1 rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50"
            @click="applyBulkPreset('q1')"
          >
            Preset: Q1 Regular (Jan – Mar {{ activeYearNumber }})
          </button>
        </div>

        <PPMPPlanningFieldsForm
          v-model="bulkFields"
          :allow-override="true"
          :disabled="saving"
          hide-supporting-documents
        />

        <div class="flex flex-wrap items-center justify-end gap-2.5 border-t border-slate-200/80 pt-4">
          <button
            type="button"
            class="drmc-btn-secondary px-4 py-2 text-xs sm:text-sm"
            :disabled="saving"
            @click="showBulkPanel = false"
          >
            Cancel
          </button>
          <button
            type="button"
            class="drmc-btn-primary px-5 py-2 text-xs sm:text-sm"
            :disabled="saving || selectedIds.length === 0"
            @click="showBulkConfirm = true"
          >
            <Save :size="14" />
            Apply to {{ selectedIds.length }} Selected
          </button>
        </div>
      </div>
    </div>

    <!-- Fiscal Year Controls Card -->
    <div class="drmc-card flex flex-col justify-between gap-4 p-4 lg:flex-row lg:items-center lg:px-5">
      <div class="flex flex-wrap items-center gap-3">
        <label for="setup-fiscal-year" class="text-xs font-bold uppercase tracking-wider text-slate-500">
          Active Fiscal Year
        </label>
        <select
          id="setup-fiscal-year"
          v-model="selectedPlanningYearId"
          class="drmc-input w-40 bg-white py-2 text-sm font-bold text-slate-900"
          :disabled="loading"
          @change="selectedPlanningYearId && loadCategories(selectedPlanningYearId)"
        >
          <option
            v-for="yr in planningYears"
            :key="yr.planningYearId"
            :value="yr.planningYearId"
          >
            FY {{ yr.year }}
          </option>
        </select>

        <span
          v-if="selectedYearObj"
          class="inline-flex items-center gap-1.5 rounded-full px-3 py-1 text-xs font-bold"
          :class="
            selectedYearObj.status === 'Open'
              ? 'bg-emerald-50 text-emerald-800 ring-1 ring-inset ring-emerald-600/20'
              : 'bg-slate-100 text-slate-700 ring-1 ring-inset ring-slate-300'
          "
        >
          <span
            class="h-1.5 w-1.5 rounded-full"
            :class="selectedYearObj.status === 'Open' ? 'bg-emerald-600' : 'bg-slate-500'"
          />
          {{ selectedYearObj.status === 'Open' ? 'Open for PPMPs' : 'Closed' }}
        </span>
      </div>

      <div class="flex flex-wrap items-center gap-2 border-t border-slate-100 pt-3 lg:border-t-0 lg:pt-0">
        <button
          type="button"
          class="inline-flex items-center gap-1.5 rounded-xl border border-brand-200 bg-brand-50/70 px-3.5 py-2 text-xs font-semibold text-brand-800 transition hover:bg-brand-100/80 disabled:cursor-not-allowed disabled:opacity-50"
          :disabled="saving || unassignedMasterCategories.length === 0"
          @click="openAssignCategoryModal"
        >
          <Plus :size="14" />
          Assign Missing Categories
          <span
            v-if="unassignedMasterCategories.length > 0"
            class="rounded-full bg-brand-700 px-1.5 py-0.5 text-[10px] font-bold text-white tabular-nums"
          >
            {{ unassignedMasterCategories.length }}
          </span>
        </button>

        <button
          v-if="otherPlanningYears.length > 0"
          type="button"
          class="drmc-btn-secondary px-3.5 py-2 text-xs"
          :disabled="saving"
          @click="openCopyYearModal"
        >
          <Copy :size="13" />
          Copy from Previous Year
        </button>

        <button
          v-if="selectedYearObj"
          type="button"
          class="inline-flex items-center gap-1.5 rounded-xl border px-3.5 py-2 text-xs font-semibold transition disabled:opacity-50"
          :class="
            selectedYearObj.status === 'Open'
              ? 'border-amber-200 bg-amber-50/70 text-amber-900 hover:bg-amber-100/80'
              : 'border-emerald-200 bg-emerald-50/70 text-emerald-900 hover:bg-emerald-100/80'
          "
          :disabled="saving"
          @click="pendingYearStatus = selectedYearObj.status === 'Open' ? 'Closed' : 'Open'"
        >
          <Lock v-if="selectedYearObj.status === 'Open'" :size="13" />
          <LockOpen v-else :size="13" />
          {{ selectedYearObj.status === 'Open' ? `Close FY ${selectedYearObj.year}` : `Open FY ${selectedYearObj.year}` }}
        </button>
      </div>
    </div>

    <!-- Main Table Card -->
    <div class="drmc-card overflow-hidden">
      <div class="flex flex-col gap-3 border-b border-slate-200/80 bg-slate-50/50 p-4 lg:flex-row lg:items-center lg:justify-between lg:px-5">
        <div class="inline-flex w-fit rounded-xl border border-slate-200 bg-slate-100/80 p-1">
          <button
            type="button"
            class="rounded-lg px-3 py-1.5 text-xs font-semibold transition"
            :class="configFilter === 'all' ? 'bg-white text-slate-900 shadow-2xs' : 'text-slate-600 hover:text-slate-900'"
            @click="configFilter = 'all'"
          >
            All ({{ categories.length }})
          </button>
          <button
            type="button"
            class="rounded-lg px-3 py-1.5 text-xs font-semibold transition"
            :class="configFilter === 'configured' ? 'bg-white text-brand-700 shadow-2xs' : 'text-slate-600 hover:text-slate-900'"
            @click="configFilter = 'configured'"
          >
            Customized ({{ configuredCount }})
          </button>
          <button
            type="button"
            class="rounded-lg px-3 py-1.5 text-xs font-semibold transition"
            :class="configFilter === 'default' ? 'bg-white text-slate-900 shadow-2xs' : 'text-slate-600 hover:text-slate-900'"
            @click="configFilter = 'default'"
          >
            Automatic Default ({{ categories.length - configuredCount }})
          </button>
        </div>

        <div class="flex flex-wrap items-center gap-2.5">
          <button
            v-if="categories.length - configuredCount > 0"
            type="button"
            class="drmc-btn-secondary shrink-0 px-3 py-2 text-xs"
            @click="selectUnconfigured"
          >
            Select Default Only
          </button>

          <div class="relative min-w-[200px] flex-1 sm:w-64 sm:flex-initial">
            <Search :size="15" class="pointer-events-none absolute top-1/2 left-3 -translate-y-1/2 text-slate-400" />
            <input
              v-model="searchQuery"
              type="text"
              placeholder="Search category..."
              class="drmc-input bg-white py-2 pl-9 text-sm"
            />
          </div>
        </div>
      </div>

      <!-- Highlighted Bulk Selection Bar -->
      <div
        v-if="selectedIds.length > 0"
        class="flex flex-wrap items-center justify-between gap-3 border-b border-brand-200 bg-brand-50 px-4 py-3 sm:px-5"
      >
        <p class="text-xs font-semibold text-brand-900 sm:text-sm">
          {{ selectedIds.length }} categor{{ selectedIds.length === 1 ? 'y' : 'ies' }} selected
        </p>
        <div class="flex items-center gap-2">
          <button
            type="button"
            class="drmc-btn-secondary px-3 py-1.5 text-xs"
            @click="selectedIds = []"
          >
            Clear
          </button>
          <button
            type="button"
            class="drmc-btn-primary px-4 py-1.5 text-xs"
            @click="showBulkPanel = true"
          >
            <Layers :size="14" />
            Bulk Update Selected
          </button>
        </div>
      </div>

      <div v-if="loading" class="py-12 text-center text-sm text-slate-500">
        Loading categories for FY {{ activeYearNumber }}...
      </div>

      <div v-else-if="filteredCategories.length === 0" class="px-6 py-12 text-center">
        <p class="text-sm font-semibold text-slate-700">
          {{ categories.length === 0 ? `No categories assigned to FY ${activeYearNumber} yet.` : 'No categories match your current filter or search.' }}
        </p>
        <p v-if="categories.length === 0" class="mt-1 text-xs text-slate-500">
          Assign categories from the Master Catalogue or copy your setup from a previous fiscal year.
        </p>
        <div v-if="categories.length === 0" class="mt-4 flex flex-wrap items-center justify-center gap-2.5">
          <button
            type="button"
            class="drmc-btn-primary text-xs"
            :disabled="saving || unassignedMasterCategories.length === 0"
            @click="openAssignCategoryModal"
          >
            <Plus :size="14" />
            Assign Missing Categories
          </button>
          <button
            v-if="otherPlanningYears.length > 0"
            type="button"
            class="drmc-btn-secondary text-xs"
            :disabled="saving"
            @click="openCopyYearModal"
          >
            <Copy :size="13" />
            Copy from Previous Year
          </button>
        </div>
      </div>

      <div v-else class="divide-y divide-slate-100">
        <div class="flex items-center gap-3 bg-slate-50/80 px-4 py-2.5 text-xs font-semibold text-slate-600 sm:px-5">
          <button
            type="button"
            class="inline-flex items-center gap-1.5 hover:text-brand-700"
            @click="toggleSelectAllFiltered"
          >
            <CheckSquare v-if="allFilteredSelected" :size="16" class="text-brand-700" />
            <Square v-else :size="16" class="text-slate-400" />
            <span>{{ allFilteredSelected ? 'Deselect All' : 'Select All' }}</span>
          </button>
        </div>

        <div
          v-for="cat in filteredCategories"
          :key="cat.planningYearCategoryId"
          class="flex flex-col justify-between gap-3 px-4 py-3.5 transition hover:bg-slate-50/70 sm:flex-row sm:items-center sm:px-5"
        >
          <div class="flex min-w-0 items-start gap-3">
            <button
              type="button"
              class="mt-0.5 shrink-0 text-slate-400 hover:text-brand-700"
              @click="toggleSelectCategory(cat.planningYearCategoryId)"
            >
              <CheckSquare
                v-if="selectedIds.includes(cat.planningYearCategoryId)"
                :size="18"
                class="text-brand-700"
              />
              <Square v-else :size="18" />
            </button>

            <div class="min-w-0 space-y-1">
              <div class="flex flex-wrap items-center gap-2">
                <span class="font-mono text-xs font-semibold text-slate-500">{{ cat.categoryCode }}</span>
                <span class="text-sm font-bold text-slate-900">{{ cat.categoryName }}</span>
                <span
                  class="rounded-full px-2 py-0.5 text-[11px] font-semibold"
                  :class="
                    hasCustomConfig(cat)
                      ? 'bg-brand-50 text-brand-700 ring-1 ring-inset ring-brand-600/20'
                      : 'bg-slate-100 text-slate-600'
                  "
                >
                  {{ hasCustomConfig(cat) ? 'Customized' : 'Automatic Default' }}
                </span>
                <span
                  v-if="!cat.isActive"
                  class="rounded-full bg-red-50 px-2 py-0.5 text-[11px] font-semibold text-red-700 ring-1 ring-inset ring-red-600/20"
                >
                  Hidden
                </span>
              </div>

              <div class="flex flex-wrap items-center gap-1.5 pt-0.5 text-xs">
                <span class="rounded-md bg-slate-100 px-2 py-0.5 font-medium text-slate-700">
                  Mode: <strong class="text-slate-900">{{ getEffectiveDefaults(cat).recommendedModeOfProcurement }}</strong>
                </span>
                <span class="rounded-md bg-slate-100 px-2 py-0.5 font-medium text-slate-700">
                  Funds: <strong class="text-slate-900">{{ getEffectiveDefaults(cat).sourceOfFunds }}</strong>
                </span>
                <span class="rounded-md bg-slate-100 px-2 py-0.5 font-medium text-slate-700">
                  Schedule: <strong class="text-slate-900">{{ formatMonthLabel(getEffectiveDefaults(cat).startOfProcurementActivity) }} – {{ formatMonthLabel(getEffectiveDefaults(cat).endOfProcurementActivity) }}</strong>
                </span>
                <span class="rounded-md bg-slate-100 px-2 py-0.5 font-medium text-slate-700">
                  Delivery: <strong class="text-slate-900">{{ getEffectiveDefaults(cat).expectedDeliveryImplementationPeriod }}</strong>
                </span>
              </div>
            </div>
          </div>

          <div class="flex shrink-0 flex-wrap items-center gap-2">
            <button
              type="button"
              class="drmc-btn-secondary px-3 py-2 text-xs"
              :disabled="saving"
              @click="pendingCategoryStatus = cat"
            >
              <Power :size="13" />
              {{ cat.isActive ? 'Hide' : 'Show' }}
            </button>

            <button
              type="button"
              class="drmc-btn-secondary px-3 py-2 text-xs"
              @click="pricingCategory = cat"
            >
              <Coins :size="13" />
              Item Prices
            </button>

            <button
              type="button"
              class="drmc-btn-secondary px-3.5 py-2 text-xs"
              @click="startEditing(cat)"
            >
              <Pencil :size="13" />
              Edit Settings
            </button>
          </div>
        </div>
      </div>
    </div>

    <!-- New Planning Year Modal -->
    <div
      v-if="showNewYearModal"
      class="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs"
      @click.self="showNewYearModal = false"
    >
      <div class="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <div class="flex items-center justify-between">
          <h2 class="text-lg font-bold text-slate-900">Create New Planning Year</h2>
          <button
            type="button"
            class="rounded-lg p-1 text-slate-400 hover:bg-slate-100"
            @click="showNewYearModal = false"
          >
            <X :size="18" />
          </button>
        </div>
        <p class="mt-1.5 text-xs text-slate-500">
          Enter the fiscal year to open for PPMP planning (e.g. 2028).
        </p>

        <div class="mt-4">
          <label class="mb-1.5 block text-xs font-semibold text-slate-700">Fiscal Year</label>
          <input
            v-model.number="newYearValue"
            type="number"
            min="2020"
            max="2100"
            class="drmc-input tabular-nums"
          />
        </div>

        <div class="mt-6 flex justify-end gap-2.5">
          <button type="button" class="drmc-btn-secondary" @click="showNewYearModal = false">
            Cancel
          </button>
          <button
            type="button"
            class="drmc-btn-primary"
            :disabled="saving || !newYearValue || newYearValue < 2000"
            @click="confirmCreatePlanningYear"
          >
            Create FY {{ newYearValue }}
          </button>
        </div>
      </div>
    </div>

    <!-- Assign Category Modal -->
    <div
      v-if="showAssignModal"
      class="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs"
      @click.self="showAssignModal = false"
    >
      <div class="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <div class="flex items-center justify-between">
          <h2 class="text-lg font-bold text-slate-900">
            Assign Categories to FY {{ activeYearNumber }}
          </h2>
          <button
            type="button"
            class="rounded-lg p-1 text-slate-400 hover:bg-slate-100"
            @click="showAssignModal = false"
          >
            <X :size="18" />
          </button>
        </div>
        <p class="mt-1.5 text-xs text-slate-500">
          Assign one category or all {{ unassignedMasterCategories.length }} unassigned active categories.
        </p>

        <div class="mt-4">
          <label class="mb-1.5 block text-xs font-semibold text-slate-700">Category</label>
          <select v-model="selectedMasterCategoryId" class="drmc-input bg-white text-sm">
            <option value="ALL">
              All Unassigned Active Categories ({{ unassignedMasterCategories.length }})
            </option>
            <option
              v-for="cat in unassignedMasterCategories"
              :key="cat.categoryId"
              :value="cat.categoryId"
            >
              {{ cat.categoryCode }} — {{ cat.categoryName }}
            </option>
          </select>
        </div>

        <div class="mt-6 flex justify-end gap-2.5">
          <button type="button" class="drmc-btn-secondary" @click="showAssignModal = false">
            Cancel
          </button>
          <button
            type="button"
            class="drmc-btn-primary"
            :disabled="saving || !selectedPlanningYearId || unassignedMasterCategories.length === 0"
            @click="confirmAssignCategories"
          >
            {{ saving ? 'Assigning...' : 'Confirm & Assign' }}
          </button>
        </div>
      </div>
    </div>

    <!-- Copy From Another Year Modal -->
    <div
      v-if="showCopyYearModal"
      class="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs"
      @click.self="showCopyYearModal = false"
    >
      <div class="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <div class="flex items-center justify-between">
          <h2 class="text-lg font-bold text-slate-900">
            Copy Categories to FY {{ activeYearNumber }}
          </h2>
          <button
            type="button"
            class="rounded-lg p-1 text-slate-400 hover:bg-slate-100"
            @click="showCopyYearModal = false"
          >
            <X :size="18" />
          </button>
        </div>
        <p class="mt-1.5 text-xs text-slate-500">
          Copy all active categories not yet assigned to FY {{ activeYearNumber }} from a previous year.
        </p>

        <div class="mt-4 space-y-3">
          <div>
            <label class="mb-1.5 block text-xs font-semibold text-slate-700">Source Planning Year</label>
            <select v-model="copySourceYearId" class="drmc-input bg-white text-sm">
              <option
                v-for="yr in otherPlanningYears"
                :key="yr.planningYearId"
                :value="yr.planningYearId"
              >
                FY {{ yr.year }} ({{ yr.status }})
              </option>
            </select>
          </div>

          <label class="flex items-center gap-2 text-xs font-medium text-slate-700">
            <input v-model="copyShiftDefaults" type="checkbox" class="rounded border-slate-300" />
            <span>Also copy configured Mode, Funds & Schedule (shifted to FY {{ activeYearNumber }})</span>
          </label>
        </div>

        <div class="mt-6 flex justify-end gap-2.5">
          <button type="button" class="drmc-btn-secondary" @click="showCopyYearModal = false">
            Cancel
          </button>
          <button
            type="button"
            class="drmc-btn-primary"
            :disabled="saving || !copySourceYearId"
            @click="confirmCopyFromYear"
          >
            Confirm & Copy
          </button>
        </div>
      </div>
    </div>

    <!-- Year Open/Close Confirmation -->
    <PPMPConfirmModal
      :open="pendingYearStatus !== null"
      :title="pendingYearStatus === 'Closed' ? `Close FY ${selectedYearObj?.year}` : `Open FY ${selectedYearObj?.year}`"
      :description="
        pendingYearStatus === 'Closed'
          ? `Closing FY ${selectedYearObj?.year} prevents new PPMP submissions for this year. Continue?`
          : `Opening FY ${selectedYearObj?.year} allows End-Users to create and submit PPMPs for this year. Continue?`
      "
      :confirm-label="pendingYearStatus === 'Closed' ? 'Yes, Close Year' : 'Yes, Open Year'"
      :busy="saving"
      @cancel="pendingYearStatus = null"
      @confirm="confirmToggleYearStatus"
    />

    <!-- Category Active Status Confirmation -->
    <PPMPConfirmModal
      :open="pendingCategoryStatus !== null"
      :title="pendingCategoryStatus?.isActive ? 'Deactivate Category' : 'Activate Category'"
      :description="
        pendingCategoryStatus?.isActive
          ? `Hide ${pendingCategoryStatus?.categoryName} from End-User PPMP selection for FY ${pendingCategoryStatus?.year}?`
          : `Make ${pendingCategoryStatus?.categoryName} available for End-User PPMP selection in FY ${pendingCategoryStatus?.year}?`
      "
      :confirm-label="pendingCategoryStatus?.isActive ? 'Yes, Deactivate' : 'Yes, Activate'"
      :busy="saving"
      @cancel="pendingCategoryStatus = null"
      @confirm="confirmToggleCategoryStatus"
    />

    <!-- Manage Planning Choices Modal -->
    <PlanningOptionsModal
      :open="showOptionsModal"
      @close="showOptionsModal = false"
    />

    <!-- Category Item Prices Modal -->
    <CategoryItemPricesModal
      :category="pricingCategory"
      @close="pricingCategory = null"
      @saved="(msg) => (successMessage = msg)"
    />

    <!-- Single Save / Reset Confirmation -->
    <PPMPConfirmModal
      :open="confirmSingleAction !== null"
      :title="confirmSingleAction === 'reset' ? 'Reset Category to Year Default' : 'Save Category Planning Defaults'"
      :description="
        confirmSingleAction === 'reset'
          ? `Clear custom defaults for ${editingCategory?.categoryName} (FY ${editingCategory?.year}) and revert to the automatic year schedule?`
          : `Save these planning defaults for ${editingCategory?.categoryName} (FY ${editingCategory?.year})? New PPMP items in this category will use these values.`
      "
      :confirm-label="saving ? 'Saving...' : confirmSingleAction === 'reset' ? 'Confirm Reset' : 'Confirm & Save'"
      :busy="saving"
      @cancel="confirmSingleAction = null"
      @confirm="executeSingleAction"
    />

    <!-- Bulk Apply Confirmation -->
    <PPMPConfirmModal
      :open="showBulkConfirm"
      title="Bulk Apply Planning Defaults"
      :description="`Apply these planning defaults to ${selectedIds.length} selected categor${selectedIds.length === 1 ? 'y' : 'ies'} for FY ${activeYearNumber}?`"
      :confirm-label="saving ? 'Applying...' : 'Confirm & Apply'"
      :busy="saving"
      @cancel="showBulkConfirm = false"
      @confirm="executeBulkApply"
    >
      <template #details>
        <div class="space-y-1">
          <p><span class="font-semibold text-slate-900">Mode:</span> {{ bulkFields.recommendedModeOfProcurement }}</p>
          <p><span class="font-semibold text-slate-900">Source of Funds:</span> {{ bulkFields.sourceOfFunds }}</p>
          <p><span class="font-semibold text-slate-900">Schedule:</span> {{ formatMonthLabel(bulkFields.startOfProcurementActivity) }} – {{ formatMonthLabel(bulkFields.endOfProcurementActivity) }}</p>
          <p><span class="font-semibold text-slate-900">Delivery:</span> {{ bulkFields.expectedDeliveryImplementationPeriod }}</p>
        </div>
      </template>
    </PPMPConfirmModal>
  </div>
</template>
