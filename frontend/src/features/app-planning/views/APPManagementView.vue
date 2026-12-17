<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import {
  ArrowLeft,
  ClipboardList,
  Plus,
  RefreshCw,
  FileSpreadsheet,
  Download,
  Info,
  Eye,
  Search,
  Columns,
  X,
  CheckCircle2,
  AlertTriangle,
  Layers,
  CalendarClock,
} from '@lucide/vue'

import { useAuthStore } from '@/stores/auth'
import { useAppApprovalsStore } from '@/stores/app-approvals'
import { masterDataApiService } from '@/features/ppmp-app/services/masterDataApiService'
import type { PlanningYearCategoryDto, PlanningYearDto } from '@/features/ppmp-app/models/master-data.types'
import { ppmpApiService } from '@/features/ppmp-app/services/ppmpApiService'
import { appApiService } from '../services/appApiService'
import type { UpdateAPPItemRequest } from '../models/app.types'
import { formatDatePH, formatPHP, getPPMPStatusStyle } from '@/shared/utilities/ppmpUiHelpers'

import type { APPDetail, APPListRecord } from '../models/app.types'

type APPItemRecord = APPDetail['categories'][number]['items'][number]
type APPApprovalAction = 'prepare' | 'caoRecommend' | 'recommend' | 'approve'
type APPItemSourceRecord = {
  appItemSourceId?: number
  ppmpId: number
  ppmpReference: string
  contributedQuantity?: number
  contributedBudget?: number
}

const route = useRoute()
const router = useRouter()
const authStore = useAuthStore()
const appApprovals = useAppApprovalsStore()

const apps = ref<APPListRecord[]>([])
const planningYears = ref<PlanningYearDto[]>([])
const planningYearCategories = ref<PlanningYearCategoryDto[]>([])
const app = ref<APPDetail | null>(null)
const pbdcApprovedPPMPCounts = ref<Record<number, number>>({})
const eligiblePPMPCounts = ref<Record<number, number>>({})
const selectedAPPType = ref<'Indicative' | 'Final'>('Indicative')

const isLoading = ref(true)
const isGenerating = ref(false)
const isAddingReviewedPPMPs = ref(false)
const isRecordingApproval = ref(false)
const errorMessage = ref('')
const successMessage = ref('')

// Detail view UX controls
const itemSearch = ref('')
const showAllColumns = ref(false)
const selectedAppItem = ref<{ item: APPItemRecord; categoryName: string } | null>(null)
const isEditingAppItem = ref(false)
const isSavingAppItem = ref(false)
const editAppItemForm = ref<UpdateAPPItemRequest | null>(null)
const revisionReason = ref('')
const distributionUnit = ref('')
const distributionRemarks = ref('')
const gppbSubmittedDate = ref('')
const transparencyPostedDate = ref('')
const postingReference = ref('')
const isRecordingPosting = ref(false)
const isSubmittingRevision = ref(false)
const isRecordingDistribution = ref(false)
const isExporting = ref<'drmc' | 'ngpa' | null>(null)
const activeDetailTab = ref<'overview' | 'items' | 'distribution'>('overview')

// In-app confirmation modal
const pendingConfirmAction = ref<{
  title: string
  description: string
  confirmLabel: string
  run: () => Promise<void>
} | null>(null)

const isProcurementStaff = computed(() => authStore.hasRole('Procurement Staff'))
const isAPPPreparer = computed(() =>
  authStore.hasAnyRole([
    'Bids and Awards Committee Secretariat',
    'Procurement Staff',
  ]),
)
const canManagePosting = computed(() =>
  authStore.hasAnyRole([
    'Bids and Awards Committee Secretariat',
    'Procurement Staff',
    'System Administrator',
  ]),
)
const isCAORecommender = computed(() =>
  authStore.hasRole('Chief Administrative Officer'),
)
const isAPPRecommender = computed(() =>
  authStore.hasAnyRole(['Bids and Awards Committee Chairperson', 'BAC']),
)
const isAPPApprover = computed(() =>
  authStore.hasAnyRole(['Head of the Procuring Entity', 'Medical Center Chief']),
)
const appId = computed(() => Number(route.params.id))
const isDetailView = computed(() => route.params.id !== undefined)

const categoryNames = computed(() => new Map(
  planningYearCategories.value.map(category => [category.categoryId, category.categoryName]),
))

const appByYearId = computed(() => new Map(
  [...apps.value]
    .filter(record => record.appType === selectedAPPType.value)
    .sort((left, right) => left.createdAt.localeCompare(right.createdAt))
    .map(record => [record.planningYearId, record]),
))

function hasAPPType(yearId: number, appType: 'Indicative' | 'Final'): boolean {
  return apps.value.some(
    record => record.planningYearId === yearId && record.appType === appType,
  )
}

function getAvailablePPMPCount(yearId: number): number {
  return selectedAPPType.value === 'Final'
    ? eligiblePPMPCounts.value[yearId] ?? 0
    : pbdcApprovedPPMPCounts.value[yearId] ?? 0
}

function getCarriedFromIndicativeCount(yearId: number): number {
  return Math.max(
    0,
    (eligiblePPMPCounts.value[yearId] ?? 0) - (pbdcApprovedPPMPCounts.value[yearId] ?? 0),
  )
}

const totalConsolidatedItems = computed(() =>
  app.value?.categories.reduce((total, category) => total + category.items.length, 0) ?? 0,
)

const SIX_MONTHS_DAYS = 180
const UPCOMING_WINDOW_DAYS = 150

function addSixMonths(isoDate: string): Date {
  const date = new Date(isoDate)
  date.setMonth(date.getMonth() + 6)
  return date
}

function daysBetweenNow(isoDate: string): number {
  const start = new Date(isoDate).getTime()
  if (Number.isNaN(start)) return 0
  return Math.max(0, Math.floor((Date.now() - start) / (1000 * 60 * 60 * 24)))
}

const semiAnnualReminders = computed(() => {
  const openYearMap = new Map(
    planningYears.value
      .filter(year => year.status === 'Open')
      .map(year => [year.planningYearId, year.year]),
  )

  return apps.value
    .filter(record => record.status === 'Approved' && openYearMap.has(record.planningYearId))
    .map(record => {
      const daysElapsed = daysBetweenNow(record.createdAt)
      const pendingSupplementalCount = pbdcApprovedPPMPCounts.value[record.planningYearId] ?? 0
      const nextDueDate = addSixMonths(record.createdAt)
      const isOverdue = daysElapsed >= SIX_MONTHS_DAYS
      const isUpcoming = !isOverdue && daysElapsed >= UPCOMING_WINDOW_DAYS
      const hasPendingSupplemental = pendingSupplementalCount > 0

      return {
        appId: record.appId,
        appReference: record.appReference,
        appType: record.appType,
        planningYear: openYearMap.get(record.planningYearId) ?? '',
        daysElapsed,
        pendingSupplementalCount,
        nextDueDateLabel: formatDatePH(nextDueDate.toISOString()),
        isOverdue,
        isUpcoming,
        hasPendingSupplemental,
        needsAttention: isOverdue || isUpcoming || hasPendingSupplemental,
      }
    })
    .filter(item => item.needsAttention)
})

const detailSemiAnnualStatus = computed(() => {
  const currentApp = app.value
  if (!currentApp || currentApp.status !== 'Approved') return null

  const baselineIso = currentApp.approvedAt ?? currentApp.createdAt
  const daysElapsed = daysBetweenNow(baselineIso)
  const nextDueDate = addSixMonths(baselineIso)
  const pendingSupplementalCount = pbdcApprovedPPMPCounts.value[currentApp.planningYearId] ?? 0
  const isOverdue = daysElapsed >= SIX_MONTHS_DAYS
  const isUpcoming = !isOverdue && daysElapsed >= UPCOMING_WINDOW_DAYS
  const hasPendingSupplemental = pendingSupplementalCount > 0

  return {
    daysElapsed,
    nextDueDateLabel: formatDatePH(nextDueDate.toISOString()),
    baselineDateLabel: formatDatePH(baselineIso),
    pendingSupplementalCount,
    isOverdue,
    isUpcoming,
    hasPendingSupplemental,
    severity: isOverdue || hasPendingSupplemental
      ? 'warning'
      : isUpcoming
        ? 'upcoming'
        : 'ok',
  }
})

const approvalStages = computed(() => {
  const currentApp = app.value
  if (!currentApp) return []

  return [
    {
      action: 'prepare' as const,
      title: 'Prepared By',
      position: currentApp.preparedByPosition ?? 'Supervising Administrative Officer',
      role: 'Bids and Awards Committee Secretariat',
      userName: currentApp.preparedByName,
      actedAt: currentApp.preparedAt,
      isComplete: Boolean(currentApp.preparedByUserId),
    },
    {
      action: 'caoRecommend' as const,
      title: 'Recommended By',
      position: currentApp.caoRecommendedByPosition ?? 'Chief Administrative Officer',
      role: 'Chief Administrative Officer',
      userName: currentApp.caoRecommendedByName,
      actedAt: currentApp.caoRecommendedAt,
      isComplete: Boolean(currentApp.caoRecommendedByUserId),
    },
    {
      action: 'recommend' as const,
      title: 'Recommended By',
      position: currentApp.recommendedByPosition ?? 'Bids and Awards Committee Chairperson',
      role: 'Bids and Awards Committee Chairperson',
      userName: currentApp.recommendedByName,
      actedAt: currentApp.recommendedAt,
      isComplete: Boolean(currentApp.recommendedByUserId),
    },
    {
      action: 'approve' as const,
      title: 'Approved By',
      position: currentApp.approvedByPosition ?? 'Medical Center Chief II',
      role: 'Head of the Procuring Entity',
      userName: currentApp.approvedByName,
      actedAt: currentApp.approvedAt,
      isComplete: Boolean(currentApp.approvedByUserId),
    },
  ]
})

function canRecordApproval(action: APPApprovalAction): boolean {
  if (!app.value || isRecordingApproval.value) return false

  if (action === 'prepare') {
    return isAPPPreparer.value && app.value.status === 'Draft'
  }
  if (action === 'caoRecommend') {
    return isCAORecommender.value && app.value.status === 'Prepared'
  }
  if (action === 'recommend') {
    return isAPPRecommender.value && app.value.status === 'CAO Recommended'
  }
  return isAPPApprover.value && app.value.status === 'Recommended'
}

const currentUserRolesLabel = computed(() =>
  authStore.roles.length > 0 ? authStore.roles.join(', ') : 'Signed-in User',
)

const nextSignOffGuide = computed(() => {
  const currentApp = app.value
  if (!currentApp) return null

  switch (currentApp.status) {
    case 'Draft':
      return isAPPPreparer.value
        ? {
            isYourTurn: true,
            title: 'Your turn: Prepare this APP for sign-off',
            description:
              'Check the consolidated items below (add any newly PBDC-approved PPMPs if needed), then click "Mark as Prepared" in the Prepared By card.',
          }
        : {
            isYourTurn: false,
            title: 'Waiting on: Bids and Awards Committee Secretariat (or Procurement Staff)',
            description: `You are signed in as ${currentUserRolesLabel.value}. No sign-off button is shown because the draft must be marked as Prepared first.`,
          }
    case 'Prepared':
      return isCAORecommender.value
        ? {
            isYourTurn: true,
            title: 'Your turn: CAO Recommendation',
            description:
              'Review this APP and click "CAO Recommend" in the Chief Administrative Officer card below.',
          }
        : {
            isYourTurn: false,
            title: 'Waiting on: Chief Administrative Officer',
            description: `You are signed in as ${currentUserRolesLabel.value}. No sign-off button is shown because this stage belongs to the Chief Administrative Officer.`,
          }
    case 'CAO Recommended':
      return isAPPRecommender.value
        ? {
            isYourTurn: true,
            title: 'Your turn: BAC Chairperson Recommendation',
            description:
              'Review this APP and click "Recommend APP" in the Bids and Awards Committee Chairperson card below.',
          }
        : {
            isYourTurn: false,
            title: 'Waiting on: Bids and Awards Committee Chairperson',
            description: `You are signed in as ${currentUserRolesLabel.value}. No sign-off button is shown because this stage belongs to the Bids and Awards Committee Chairperson.`,
          }
    case 'Recommended':
      return isAPPApprover.value
        ? {
            isYourTurn: true,
            title: 'Your turn: Final HoPE Approval',
            description:
              'Review this APP and click "Approve APP" in the Medical Center Chief II card below to finalize it.',
          }
        : {
            isYourTurn: false,
            title: 'Waiting on: Medical Center Chief II (Head of the Procuring Entity)',
            description: `You are signed in as ${currentUserRolesLabel.value}. No sign-off button is shown because final approval belongs to the Head of the Procuring Entity.`,
          }
    case 'Approved':
      return {
        isYourTurn: false,
        title: 'Completed: This APP is fully approved and final',
        description:
          'All four sign-offs are complete. You can export HOP-QR-PRO-002 or NGPA 24-Col from the top bar.',
      }
    default:
      return null
  }
})

// --------------------------------------------------
// RESILIENT FIELD RESOLVERS (HANDLES DTO VARIATIONS)
// --------------------------------------------------

function readString(record: unknown, keys: string[]): string | null {
  if (!record || typeof record !== 'object') return null
  const obj = record as Record<string, unknown>
  for (const key of keys) {
    const val = obj[key]
    if (typeof val === 'string' && val.trim() !== '') {
      return val.trim()
    }
  }
  return null
}

function getProjectName(item: APPItemRecord): string | null {
  return readString(item, [
    'procurementProjectName',
    'projectName',
    'itemName',
    'itemDescription',
    'title',
  ])
}

function getGeneralDescription(item: APPItemRecord): string | null {
  return readString(item, [
    'generalDescription',
    'generalDescriptionAndObjective',
    'description',
    'specifications',
  ])
}

function getEndUser(item: APPItemRecord): string | null {
  return readString(item, [
    'endUser',
    'endUserUnit',
    'departmentName',
    'implementingUnit',
    'unitName',
  ])
}

function getClassification(item: APPItemRecord, categoryName: string): string | null {
  return (
    readString(item, [
      'classification',
      'projectType',
      'itemType',
      'procurementClassification',
    ]) || categoryName
  )
}

function getModeOfProcurement(item: APPItemRecord): string | null {
  return readString(item, [
    'modeOfProcurement',
    'recommendedModeOfProcurement',
    'procurementMode',
  ])
}

function getActivityStart(item: APPItemRecord): string | null {
  return readString(item, [
    'startOfProcurementActivity',
    'activityStart',
    'procurementStart',
  ])
}

function getActivityEnd(item: APPItemRecord): string | null {
  return readString(item, [
    'endOfProcurementActivity',
    'activityEnd',
    'procurementEnd',
  ])
}

function getSourceOfFunds(item: APPItemRecord): string | null {
  return readString(item, ['sourceOfFunds', 'fundSource', 'fundingSource'])
}

function getItemSources(item: APPItemRecord): APPItemSourceRecord[] {
  const obj = item as unknown as Record<string, unknown>
  const rawSources = Array.isArray(obj.sources)
    ? obj.sources
    : Array.isArray(obj.ppmpSources)
      ? obj.ppmpSources
      : Array.isArray(obj.sourcePPMPs)
        ? obj.sourcePPMPs
        : []

  if (rawSources.length > 0) {
    return rawSources
      .filter((s): s is Record<string, unknown> => Boolean(s && typeof s === 'object'))
      .map((s, idx) => ({
        appItemSourceId: Number(s.appItemSourceId ?? s.id ?? idx + 1),
        ppmpId: Number(s.ppmpId ?? 0),
        ppmpReference: String(s.ppmpReference ?? s.reference ?? `PPMP #${s.ppmpId ?? idx + 1}`),
        contributedQuantity:
          typeof s.contributedQuantity === 'number'
            ? s.contributedQuantity
            : typeof s.quantity === 'number'
              ? s.quantity
              : undefined,
        contributedBudget:
          typeof s.contributedBudget === 'number'
            ? s.contributedBudget
            : typeof s.estimatedBudget === 'number'
              ? s.estimatedBudget
              : undefined,
      }))
  }

  // Fallback if single ppmpId / ppmpReference is flattened on the item
  const flatId = Number(obj.ppmpId ?? 0)
  const flatRef = readString(obj, ['ppmpReference', 'sourcePpmpReference'])
  if (flatId > 0 || flatRef) {
    return [
      {
        appItemSourceId: flatId || 1,
        ppmpId: flatId,
        ppmpReference: flatRef ?? `PPMP #${flatId}`,
      },
    ]
  }

  return []
}

const filteredCategories = computed(() => {
  if (!app.value) return []
  const q = itemSearch.value.trim().toLowerCase()
  if (!q) return app.value.categories

  return app.value.categories
    .map(category => {
      const catName = getCategoryName(category.categoryId)
      return {
        ...category,
        items: category.items.filter(item =>
          [
            getProjectName(item),
            getGeneralDescription(item),
            getEndUser(item),
            getClassification(item, catName),
            item.papCode,
            item.objectCode,
            getModeOfProcurement(item),
            ...getItemSources(item).map(source => source.ppmpReference),
          ].some(value => value?.toLowerCase().includes(q)),
        ),
      }
    })
    .filter(category => category.items.length > 0)
})

function getPlanningYear(yearId: number): number | undefined {
  return planningYears.value.find(year => year.planningYearId === yearId)?.year
}

function getCategoryName(categoryId: number): string {
  return categoryNames.value.get(categoryId) ?? `Category ${categoryId}`
}

function displayValue(value: string | number | null | undefined): string {
  return value === null || value === undefined || value === ''
    ? '—'
    : String(value)
}

function displayYesNo(value: boolean | null | undefined): string {
  return value === null || value === undefined ? '—' : value ? 'Yes' : 'No'
}

async function loadList(): Promise<void> {
  const [loadedApps, loadedYears] = await Promise.all([
    appApiService.getAll(),
    masterDataApiService.getPlanningYears(),
  ])
  const ppmpCounts = await Promise.all(
    loadedYears.map(async year => {
      const [approved, eligible] = await Promise.all([
        ppmpApiService.getPaged({
          page: 1,
          pageSize: 1,
          status: 'Approved by PBDC',
          planningYear: year.year,
        }),
        ppmpApiService.getPaged({
          page: 1,
          pageSize: 1,
          status: ['Approved by PBDC', 'Included in APP'],
          planningYear: year.year,
        }),
      ])
      return [year.planningYearId, approved.totalCount, eligible.totalCount] as const
    }),
  )
  apps.value = loadedApps
  planningYears.value = loadedYears
  pbdcApprovedPPMPCounts.value = Object.fromEntries(
    ppmpCounts.map(([yearId, approvedCount]) => [yearId, approvedCount]),
  )
  eligiblePPMPCounts.value = Object.fromEntries(
    ppmpCounts.map(([yearId, , eligibleCount]) => [yearId, eligibleCount]),
  )
}

async function loadDetail(): Promise<void> {
  if (!Number.isInteger(appId.value) || appId.value <= 0) {
    throw new Error('Invalid APP record ID.')
  }

  const loadedApp = await appApiService.getById(appId.value)
  const loadedYears = await masterDataApiService.getPlanningYears()
  const planningYear = loadedYears.find(
    year => year.planningYearId === loadedApp.planningYearId,
  )

  if (!planningYear) {
    throw new Error('The APP planning year could not be found.')
  }

  const [loadedCategories, approvedPPMPs, eligiblePPMPs] = await Promise.all([
    masterDataApiService.getPlanningYearCategories(loadedApp.planningYearId),
    ppmpApiService.getPaged({
      page: 1,
      pageSize: 1,
      status: 'Approved by PBDC',
      planningYear: planningYear.year,
    }),
    ppmpApiService.getPaged({
      page: 1,
      pageSize: 1,
      status: ['Approved by PBDC', 'Included in APP'],
      planningYear: planningYear.year,
    }),
  ])
  app.value = loadedApp
  syncPostingForm(loadedApp)
  planningYears.value = loadedYears
  planningYearCategories.value = loadedCategories
  pbdcApprovedPPMPCounts.value = {
    ...pbdcApprovedPPMPCounts.value,
    [loadedApp.planningYearId]: approvedPPMPs.totalCount,
  }
  eligiblePPMPCounts.value = {
    ...eligiblePPMPCounts.value,
    [loadedApp.planningYearId]: eligiblePPMPs.totalCount,
  }
}

async function load(): Promise<void> {
  isLoading.value = true
  errorMessage.value = ''

  try {
    if (isDetailView.value) {
      app.value = null
      itemSearch.value = ''
      selectedAppItem.value = null
      await loadDetail()
    } else {
      app.value = null
      planningYearCategories.value = []
      await loadList()
    }
    void appApprovals.refresh()
  } catch (error) {
    console.error('Unable to load APP records:', error)
    errorMessage.value = error instanceof Error
      ? error.message
      : 'Unable to load APP records.'
  } finally {
    isLoading.value = false
  }
}

function handleAPPKeydown(event: KeyboardEvent): void {
  if (event.key !== 'Escape') return
  if (pendingConfirmAction.value) {
    pendingConfirmAction.value = null
    return
  }
  if (selectedAppItem.value) {
    closeAppItemModal()
  }
}

onMounted(() => {
  window.addEventListener('keydown', handleAPPKeydown)
  void load()
})

onUnmounted(() => {
  window.removeEventListener('keydown', handleAPPKeydown)
})

watch(
  () => route.params.id,
  () => {
    successMessage.value = ''
    activeDetailTab.value = 'overview'
    void load()
  },
)

function requestConfirmation(
  title: string,
  description: string,
  confirmLabel: string,
  run: () => Promise<void>,
): void {
  pendingConfirmAction.value = { title, description, confirmLabel, run }
}

async function confirmPendingAction(): Promise<void> {
  if (!pendingConfirmAction.value) return
  const action = pendingConfirmAction.value.run
  pendingConfirmAction.value = null
  await action()
}

function generateAPP(year: PlanningYearDto, appType: 'Indicative' | 'Final'): void {
  if (!isProcurementStaff.value || isGenerating.value) return

  const reviewedCount = appType === 'Final'
    ? eligiblePPMPCounts.value[year.planningYearId] ?? 0
    : pbdcApprovedPPMPCounts.value[year.planningYearId] ?? 0
  if (reviewedCount === 0 || hasAPPType(year.planningYearId, appType)) return

  requestConfirmation(
    `Generate FY ${year.year} ${appType} APP`,
    `Consolidate ${reviewedCount} PBDC-approved PPMP(s) into the FY ${year.year} ${appType} APP?`,
    'Generate Draft APP',
    async () => {
      isGenerating.value = true
      errorMessage.value = ''
      successMessage.value = ''

      try {
        const result = await appApiService.generate(year.planningYearId, appType)
        await router.push({ name: 'app-detail', params: { id: result.appId } })
        successMessage.value =
          `${appType} APP ${year.year} was generated from ${result.includedPPMPCount} PPMP(s).`
      } catch (error) {
        console.error(`Unable to generate ${appType} APP:`, error)
        errorMessage.value = error instanceof Error
          ? error.message
          : `Unable to generate the ${appType} APP.`
      } finally {
        isGenerating.value = false
      }
    },
  )
}

function addReviewedPPMPs(): void {
  if (!app.value || app.value.status !== 'Draft' || !isProcurementStaff.value ||
    isAddingReviewedPPMPs.value) {
    return
  }

  const currentAppId = app.value.appId
  const reviewedCount = pbdcApprovedPPMPCounts.value[app.value.planningYearId] ?? 0
  if (reviewedCount === 0) return

  requestConfirmation(
    'Add Subsequently Approved PPMPs',
    `    Consolidate all ${reviewedCount} newly PBDC-approved PPMP(s) into this APP? Those PPMPs will be marked as Included in APP.`,
    'Add PPMPs',
    async () => {
      isAddingReviewedPPMPs.value = true
      errorMessage.value = ''
      successMessage.value = ''

      try {
        const result = await appApiService.addReviewedPPMPs(currentAppId)
        successMessage.value =
          `Added ${result.includedPPMPCount} PBDC-approved PPMP(s) to this APP.`
        await loadDetail()
      } catch (error) {
        console.error('Unable to add PBDC-approved PPMPs to APP:', error)
        errorMessage.value = error instanceof Error
          ? error.message
          : 'Unable to add PBDC-approved PPMPs to this APP.'
      } finally {
        isAddingReviewedPPMPs.value = false
      }
    },
  )
}

function recordAPPApproval(action: APPApprovalAction): void {
  if (!app.value || !canRecordApproval(action)) return

  const currentAppId = app.value.appId
  const currentAppReference = app.value.appReference
  const actionDetails = {
    prepare: {
      title: 'Mark APP as Prepared',
      description: `Record ${currentAppReference} as prepared by the Supervising Administrative Officer, Bids and Awards Committee Secretariat.`,
      confirmLabel: 'Mark Prepared',
      run: appApiService.markPrepared,
      success: 'Prepared',
    },
    caoRecommend: {
      title: 'Recommend APP as CAO',
      description: `Record the Chief Administrative Officer's recommendation for ${currentAppReference}.`,
      confirmLabel: 'Recommend APP',
      run: appApiService.markCAORecommended,
      success: 'CAO Recommended',
    },
    recommend: {
      title: 'Recommend APP on behalf of BAC',
      description: `Record the Bids and Awards Committee Chairperson's recommendation for ${currentAppReference}.`,
      confirmLabel: 'Recommend APP',
      run: appApiService.markRecommended,
      success: 'Recommended',
    },
    approve: {
      title: 'Approve APP',
      description: `Record the Medical Center Chief II, Head of the Procuring Entity's approval for ${currentAppReference}.`,
      confirmLabel: 'Approve APP',
      run: appApiService.markApproved,
      success: 'Approved',
    },
  }[action]

  requestConfirmation(
    actionDetails.title,
    actionDetails.description,
    actionDetails.confirmLabel,
    async () => {
      isRecordingApproval.value = true
      errorMessage.value = ''
      successMessage.value = ''

      try {
        await actionDetails.run(currentAppId)
        successMessage.value = `${currentAppReference} marked ${actionDetails.success}.`
        await loadDetail()
      } catch (error) {
        console.error('Unable to record APP approval:', error)
        errorMessage.value = error instanceof Error
          ? error.message
          : 'Unable to record the APP approval.'
      } finally {
        isRecordingApproval.value = false
      }
    },
  )
}

function startEditingAppItem(): void {
  if (!selectedAppItem.value) return
  const item = selectedAppItem.value.item
  editAppItemForm.value = {
    papCode: item.papCode ?? null,
    objectCode: item.objectCode ?? null,
    procurementProjectName: item.procurementProjectName ?? item.itemDescription,
    generalDescription: item.generalDescription ?? null,
    classification: item.classification ?? null,
    modeOfProcurement: item.modeOfProcurement ?? null,
    bidEvaluationCriteria: item.bidEvaluationCriteria ?? null,
    isEarlyProcurementActivity: item.isEarlyProcurementActivity ?? false,
    isPSDBMCSE: item.isPSDBMCSE ?? false,
    marginalizedSectorConsideration: item.marginalizedSectorConsideration ?? null,
    greenTechnicalSpecifications: item.greenTechnicalSpecifications ?? null,
    targetPRSubmissionDate: item.targetPRSubmissionDate ?? null,
    startOfProcurementActivity: item.startOfProcurementActivity ?? null,
    endOfProcurementActivity: item.endOfProcurementActivity ?? null,
    sourceOfFunds: item.sourceOfFunds ?? null,
    mooe: item.mooe ?? null,
    capitalOutlay: item.capitalOutlay ?? null,
    multiYearContractCost: item.multiYearContractCost ?? null,
    lifeCycleCost: item.lifeCycleCost ?? null,
    procurementStrategyTools: item.procurementStrategyTools ?? null,
    prospectiveBidders: item.prospectiveBidders ?? null,
    potentialObservers: item.potentialObservers ?? null,
    procurementAgent: item.procurementAgent ?? null,
    collaboratingEntities: item.collaboratingEntities ?? null,
    remarks: item.remarks ?? null,
  }
  isEditingAppItem.value = true
}

function closeAppItemModal(): void {
  selectedAppItem.value = null
  isEditingAppItem.value = false
  editAppItemForm.value = null
}

async function saveAppItemEdit(): Promise<void> {
  if (!app.value || !selectedAppItem.value || !editAppItemForm.value) return
  isSavingAppItem.value = true
  errorMessage.value = ''
  successMessage.value = ''

  try {
    const updated = await appApiService.updateItem(
      app.value.appId,
      selectedAppItem.value.item.appItemId,
      editAppItemForm.value,
    )
    app.value = updated
    const refreshedItem = updated.categories
      .flatMap(c => c.items)
      .find(i => i.appItemId === selectedAppItem.value?.item.appItemId)
    if (refreshedItem) {
      selectedAppItem.value = {
        item: refreshedItem,
        categoryName: selectedAppItem.value.categoryName,
      }
    }
    isEditingAppItem.value = false
    editAppItemForm.value = null
    successMessage.value = 'APP project details updated.'
  } catch (error) {
    console.error('Unable to update APP item:', error)
    errorMessage.value = error instanceof Error
      ? error.message
      : 'Unable to update APP project details.'
  } finally {
    isSavingAppItem.value = false
  }
}

function startAPPRevision(): void {
  if (!app.value) return
  if (!revisionReason.value.trim()) {
    errorMessage.value = 'A reason is required to start an APP revision.'
    return
  }
  const currentApp = app.value
  const reason = revisionReason.value.trim()
  pendingConfirmAction.value = {
    title: 'Start Updated APP Revision',
    description: `Move ${currentApp.appReference} back to Draft for an Updated APP revision? Reason: "${reason}"`,
    confirmLabel: 'Confirm & Start Revision',
    run: async () => {
      isSubmittingRevision.value = true
      errorMessage.value = ''
      successMessage.value = ''
      try {
        app.value = await appApiService.revise(currentApp.appId, reason)
        revisionReason.value = ''
        successMessage.value = `${app.value.appReference} moved to Draft (Revision ${app.value.revisionNo}).`
      } catch (error) {
        errorMessage.value = error instanceof Error ? error.message : 'Unable to start APP revision.'
      } finally {
        isSubmittingRevision.value = false
      }
    },
  }
}

function recordAPPDistribution(): void {
  if (!app.value) return
  if (!distributionUnit.value.trim()) {
    errorMessage.value = 'Recipient unit is required (e.g., MMS, FMO, Accounting, Budget, COA).'
    return
  }
  const currentApp = app.value
  const unit = distributionUnit.value.trim()
  const remarks = distributionRemarks.value.trim() || null
  pendingConfirmAction.value = {
    title: 'Record APP Distribution',
    description: `Record distribution of ${currentApp.appReference} to ${unit}?`,
    confirmLabel: 'Confirm & Record',
    run: async () => {
      isRecordingDistribution.value = true
      errorMessage.value = ''
      successMessage.value = ''
      try {
        app.value = await appApiService.distribute(currentApp.appId, unit, remarks)
        distributionUnit.value = ''
        distributionRemarks.value = ''
        successMessage.value = 'APP distribution recorded.'
      } catch (error) {
        errorMessage.value = error instanceof Error ? error.message : 'Unable to record distribution.'
      } finally {
        isRecordingDistribution.value = false
      }
    },
  }
}

function acknowledgeAPPDistribution(distributionId: number): void {
  pendingConfirmAction.value = {
    title: 'Acknowledge APP Distribution',
    description: 'Confirm that your office has received a copy of this approved APP?',
    confirmLabel: 'Yes, Acknowledge Receipt',
    run: async () => {
      errorMessage.value = ''
      successMessage.value = ''
      try {
        app.value = await appApiService.acknowledgeDistribution(distributionId)
        successMessage.value = 'APP distribution acknowledgment recorded.'
      } catch (error) {
        errorMessage.value = error instanceof Error ? error.message : 'Unable to acknowledge distribution.'
      }
    },
  }
}

function syncPostingForm(detail: APPDetail): void {
  gppbSubmittedDate.value = detail.gppbSubmittedAt
    ? detail.gppbSubmittedAt.slice(0, 10)
    : ''
  transparencyPostedDate.value = detail.transparencyPostedAt
    ? detail.transparencyPostedAt.slice(0, 10)
    : ''
  postingReference.value = detail.postingReference ?? ''
}

function requestSavePostingRecord(): void {
  if (!app.value) return
  const hasAny =
    Boolean(gppbSubmittedDate.value.trim()) ||
    Boolean(transparencyPostedDate.value.trim()) ||
    Boolean(postingReference.value.trim())

  if (!hasAny) {
    errorMessage.value =
      'Enter at least a GPPB submission date, Transparency / PhilGEPS posting date, or reference.'
    return
  }

  pendingConfirmAction.value = {
    title: 'Save GPPB & Transparency Posting Record',
    description: `Save submission and posting details for ${app.value.appReference}? This will be logged in the APP history.`,
    confirmLabel: 'Confirm & Save',
    run: async () => {
      if (!app.value) return
      isRecordingPosting.value = true
      errorMessage.value = ''
      successMessage.value = ''
      try {
        const updated = await appApiService.recordPosting(app.value.appId, {
          gppbSubmittedAt: gppbSubmittedDate.value
            ? `${gppbSubmittedDate.value}T00:00:00Z`
            : null,
          transparencyPostedAt: transparencyPostedDate.value
            ? `${transparencyPostedDate.value}T00:00:00Z`
            : null,
          postingReference: postingReference.value.trim() || null,
        })
        app.value = updated
        syncPostingForm(updated)
        successMessage.value = 'GPPB submission and Transparency / PhilGEPS posting details saved.'
      } catch (error) {
        errorMessage.value =
          error instanceof Error ? error.message : 'Unable to save APP posting details.'
      } finally {
        isRecordingPosting.value = false
      }
    },
  }
}

async function exportAPP(format: 'drmc' | 'ngpa'): Promise<void> {
  if (!app.value || isExporting.value) return
  isExporting.value = format
  errorMessage.value = ''
  successMessage.value = ''
  try {
    const reference = app.value.appReference || `APP-${app.value.appId}`
    const suffix = format === 'ngpa' ? 'NGPA-24Col' : 'HOP-QR-PRO-002'
    await appApiService.exportExcel(app.value.appId, format, `${reference}-${suffix}.xlsx`)
    successMessage.value = `Exported ${reference} (${format === 'ngpa' ? 'GPPB / NGPA 24-Column' : 'HOP-QR-PRO-002'}) Excel workbook.`
  } catch (error) {
    errorMessage.value =
      error instanceof Error ? error.message : 'Unable to export APP Excel workbook.'
  } finally {
    isExporting.value = null
  }
}
</script>

<template>
  <div class="mx-auto max-w-7xl space-y-6">
    <!-- PAGE HEADER -->
    <div class="flex flex-wrap items-start justify-between gap-4">
      <div>
        <RouterLink
          v-if="isDetailView"
          :to="{ name: 'app-management' }"
          class="mb-3 inline-flex items-center gap-1.5 text-xs font-semibold text-slate-500 transition hover:text-brand-700"
        >
          <ArrowLeft :size="15" />
          Back to APP Management
        </RouterLink>

        <div class="flex items-start gap-3.5">
          <div class="flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl bg-brand-50 text-brand-700 ring-1 ring-inset ring-brand-600/20">
            <FileSpreadsheet :size="24" />
          </div>

          <div>
            <h1 class="text-2xl font-bold tracking-tight text-slate-900">
              {{ isDetailView ? (app?.appReference || 'APP Draft') : 'Annual Procurement Plans' }}
            </h1>
            <p class="mt-0.5 text-sm text-slate-500">
              Consolidate PBDC-approved PPMPs into Indicative, Final, or Updated Annual Procurement Plans and manage sign-offs.
            </p>
          </div>
        </div>
      </div>

      <div class="flex flex-wrap items-center gap-2.5">
        <RouterLink
          v-if="authStore.hasAnyRole(['PBDC', 'Procurement Staff', 'System Administrator'])"
          :to="{ name: 'planning-lifecycle' }"
          class="drmc-btn-secondary"
        >
          PBDC Reconciliation
        </RouterLink>

        <template v-if="isDetailView && app">
          <button
            type="button"
            :disabled="isLoading || isExporting !== null || totalConsolidatedItems === 0"
            class="drmc-btn-primary"
            @click="exportAPP('drmc')"
          >
            <Download :size="16" aria-hidden="true" />
            {{ isExporting === 'drmc' ? 'Exporting...' : 'Export HOP-QR-PRO-002' }}
          </button>

          <button
            type="button"
            :disabled="isLoading || isExporting !== null || totalConsolidatedItems === 0"
            class="drmc-btn-secondary"
            @click="exportAPP('ngpa')"
          >
            <Download :size="16" aria-hidden="true" />
            {{ isExporting === 'ngpa' ? 'Exporting...' : 'Export NGPA 24-Col' }}
          </button>
        </template>

        <button
          type="button"
          :disabled="isLoading || isGenerating || isAddingReviewedPPMPs || isRecordingApproval"
          class="drmc-btn-secondary"
          @click="load"
        >
          <RefreshCw :size="16" aria-hidden="true" :class="{ 'animate-spin': isLoading }" />
          Refresh
        </button>
      </div>
    </div>

    <!-- DISMISSIBLE ALERTS -->
    <div
      v-if="successMessage"
      role="status"
      aria-live="polite"
      class="flex items-center justify-between gap-3 rounded-xl border border-brand-200 bg-brand-50 px-4 py-3 text-sm font-medium text-brand-900"
    >
      <div class="flex items-center gap-2">
        <CheckCircle2 :size="18" aria-hidden="true" class="shrink-0 text-brand-700" />
        <span>{{ successMessage }}</span>
      </div>
      <button
        type="button"
        aria-label="Dismiss success message"
        class="rounded-lg p-1.5 text-brand-800 hover:bg-brand-100"
        @click="successMessage = ''"
      >
        <X :size="15" aria-hidden="true" />
      </button>
    </div>

    <div
      v-if="errorMessage"
      role="alert"
      aria-live="assertive"
      class="flex items-center justify-between gap-3 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm font-medium text-red-900"
    >
      <div class="flex items-center gap-2">
        <AlertTriangle :size="18" aria-hidden="true" class="shrink-0 text-red-700" />
        <span>{{ errorMessage }}</span>
      </div>
      <button
        type="button"
        aria-label="Dismiss error message"
        class="rounded-lg p-1.5 text-red-800 hover:bg-red-100"
        @click="errorMessage = ''"
      >
        <X :size="15" aria-hidden="true" />
      </button>
    </div>

    <!-- LOADING -->
    <div
      v-if="isLoading"
      class="drmc-card p-14 text-center"
    >
      <RefreshCw :size="26" class="mx-auto mb-3 animate-spin text-brand-700" />
      <p class="text-sm font-medium text-slate-600">Loading APP records...</p>
    </div>

    <!-- LIST VIEW -->
    <template v-else-if="!isDetailView">
      <div class="flex items-start gap-3 rounded-xl border border-blue-200/80 bg-blue-50/70 p-4 text-sm text-blue-900">
        <Info :size="18" class="mt-0.5 shrink-0 text-blue-600" />
        <p>
          Create Indicative and Final APPs from PPMPs approved by PBDC. Sign-offs follow Prepared → CAO Recommended → BAC Recommended → HoPE Approved.
        </p>
      </div>

      <!-- SEMI-ANNUAL UPDATED APP REMINDER BANNER (RA 12009 / GPPB 6-MONTH RULE) -->
      <div
        v-if="semiAnnualReminders.length > 0"
        class="rounded-xl border border-amber-300 bg-amber-50/90 p-4 text-sm text-amber-950 shadow-xs"
      >
        <div class="flex items-start gap-3">
          <CalendarClock :size="20" class="mt-0.5 shrink-0 text-amber-700" />
          <div class="min-w-0 flex-1 space-y-2">
            <div>
              <p class="font-bold text-amber-950">
                Semi-Annual Updated APP Reminder (RA 12009 / GPPB 6-Month Rule)
              </p>
              <p class="mt-0.5 text-xs text-amber-900/90">
                Under GPPB rules, approved APPs must be reviewed and consolidated into an <strong>Updated APP</strong> at least every <strong>6 months</strong>, or whenever new Supplemental / Revised PPMPs are approved by PBDC.
              </p>
            </div>

            <div class="space-y-2">
              <div
                v-for="item in semiAnnualReminders"
                :key="item.appId"
                class="flex flex-wrap items-center justify-between gap-3 rounded-lg border border-amber-200 bg-white/80 px-3.5 py-2.5 text-xs"
              >
                <div class="space-y-0.5">
                  <p class="font-semibold text-slate-900">
                    {{ item.appReference }} (FY {{ item.planningYear }} · {{ item.appType }} APP)
                  </p>
                  <p class="text-slate-600">
                    <span v-if="item.isOverdue" class="font-semibold text-amber-800">
                      6-month review due ({{ item.daysElapsed }} days since baseline · target {{ item.nextDueDateLabel }}).
                    </span>
                    <span v-else-if="item.isUpcoming" class="font-semibold text-amber-800">
                      Semi-annual update coming up on {{ item.nextDueDateLabel }} ({{ item.daysElapsed }} days elapsed).
                    </span>
                    <span v-if="item.hasPendingSupplemental" class="font-semibold text-brand-800">
                      {{ item.pendingSupplementalCount }} PBDC-approved Supplemental / Revised PPMP(s) waiting for consolidation.
                    </span>
                  </p>
                </div>

                <RouterLink
                  :to="{ name: 'app-detail', params: { id: item.appId } }"
                  class="drmc-btn-primary text-xs"
                >
                  Open APP to Update
                </RouterLink>
              </div>
            </div>
          </div>
        </div>
      </div>

      <section class="drmc-card overflow-hidden">
        <div class="border-b border-slate-200/80 bg-slate-50/50 px-5 py-4">
          <h2 class="text-base font-semibold text-slate-900">APPs by Planning Year</h2>
          <div class="mt-1 flex flex-wrap items-center justify-between gap-3">
            <p class="text-xs text-slate-500">
              Generate from PPMPs approved by PBDC and matched to the WFP.
            </p>
            <label class="flex items-center gap-2 text-xs font-medium text-slate-600">
              APP version
              <select v-model="selectedAPPType" class="rounded border border-slate-300 bg-white px-2 py-1">
                <option value="Indicative">Indicative (Before Final Budget / Early Procurement)</option>
                <option value="Final">Final (After Official Budget / WFP Approval)</option>
              </select>
            </label>
          </div>
        </div>

        <div v-if="planningYears.length === 0" class="p-12 text-center">
          <ClipboardList :size="32" class="mx-auto mb-3 text-slate-300" />
          <p class="text-sm font-semibold text-slate-700">No planning years are available.</p>
        </div>

        <div v-else class="overflow-x-auto">
          <table class="w-full text-left text-sm">
            <thead class="border-b border-slate-200/80 bg-slate-50/80 text-[11px] font-semibold uppercase tracking-wider text-slate-500">
              <tr>
                <th class="px-5 py-3.5">Planning Year</th>
                <th class="px-5 py-3.5">APP Reference</th>
                <th class="px-5 py-3.5">Status</th>
                <th class="px-5 py-3.5 text-right">Items</th>
                <th class="px-5 py-3.5 text-right">Estimated Budget</th>
                <th class="px-5 py-3.5 text-right">Action</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              <tr
                v-for="year in planningYears"
                :key="year.planningYearId"
                class="transition-colors hover:bg-slate-50/80"
              >
                <td class="whitespace-nowrap px-5 py-4 font-semibold text-slate-900 tabular-nums">
                  Fiscal Year {{ year.year }}
                </td>

                <template v-if="appByYearId.get(year.planningYearId)">
                  <td class="whitespace-nowrap px-5 py-4 font-semibold text-brand-700">
                    <RouterLink
                      :to="{
                        name: 'app-detail',
                        params: { id: appByYearId.get(year.planningYearId)?.appId },
                      }"
                      class="hover:underline"
                    >
                      {{ appByYearId.get(year.planningYearId)?.appReference }}
                    </RouterLink>
                    <span class="ml-2 text-xs font-normal text-slate-500">
                      {{ appByYearId.get(year.planningYearId)?.appType }}
                    </span>
                  </td>
                  <td class="whitespace-nowrap px-5 py-4">
                    <span
                      :class="[
                        'inline-flex items-center gap-1.5 rounded-full px-2.5 py-1 text-xs font-medium ring-1 ring-inset',
                        getPPMPStatusStyle(appByYearId.get(year.planningYearId)?.status ?? 'Draft').pill,
                      ]"
                    >
                      <span
                        :class="[
                          'h-1.5 w-1.5 rounded-full',
                          getPPMPStatusStyle(appByYearId.get(year.planningYearId)?.status ?? 'Draft').dot,
                        ]"
                      />
                      {{ appByYearId.get(year.planningYearId)?.status }}
                    </span>
                  </td>
                  <td class="whitespace-nowrap px-5 py-4 text-right text-slate-600 tabular-nums">
                    {{ appByYearId.get(year.planningYearId)?.itemCount }}
                  </td>
                  <td class="whitespace-nowrap px-5 py-4 text-right font-semibold text-slate-900 tabular-nums">
                    {{ formatPHP(appByYearId.get(year.planningYearId)?.totalEstimatedBudget ?? 0) }}
                  </td>
                  <td class="whitespace-nowrap px-5 py-4 text-right">
                    <RouterLink
                      :to="{
                        name: 'app-detail',
                        params: { id: appByYearId.get(year.planningYearId)?.appId },
                      }"
                      class="drmc-btn-secondary px-3 py-1.5 text-xs"
                    >
                      <Eye :size="14" />
                      View {{ appByYearId.get(year.planningYearId)?.appType }} APP
                    </RouterLink>
                  </td>
                </template>

                <template v-else>
                  <td colspan="4" class="px-5 py-4 text-xs text-slate-500">
                    No {{ selectedAPPType }} APP generated ·
                    <span class="font-semibold text-slate-700 tabular-nums">
                      {{ getAvailablePPMPCount(year.planningYearId) }}
                    </span>
                    <template v-if="selectedAPPType === 'Final'">
                      eligible PPMP(s) ready ({{ pbdcApprovedPPMPCounts[year.planningYearId] ?? 0 }} new PBDC-approved, {{ getCarriedFromIndicativeCount(year.planningYearId) }} from Indicative).
                    </template>
                    <template v-else>
                      PBDC-approved PPMP(s) ready.
                    </template>
                  </td>
                  <td class="whitespace-nowrap px-5 py-4 text-right">
                    <button
                      v-if="isProcurementStaff"
                      type="button"
                      :disabled="isGenerating || getAvailablePPMPCount(year.planningYearId) === 0"
                      class="drmc-btn-primary px-3 py-1.5 text-xs"
                      @click="generateAPP(year, selectedAPPType)"
                    >
                      <Plus :size="14" />
                      {{
                        isGenerating
                          ? 'Generating...'
                          : getAvailablePPMPCount(year.planningYearId) === 0
                            ? 'No PBDC-approved PPMPs'
                            : `Generate ${selectedAPPType} Draft`
                      }}
                    </button>
                    <span v-else class="text-xs text-slate-600">Procurement Staff only</span>
                  </td>
                </template>
              </tr>
            </tbody>
          </table>
        </div>
      </section>
    </template>

    <!-- DETAIL VIEW -->
    <template v-else-if="app">
      <div class="flex items-start gap-3 rounded-xl border border-blue-200/80 bg-blue-50/70 p-4 text-sm text-blue-900">
        <Info :size="18" class="mt-0.5 shrink-0 text-blue-600" />
        <p>
          <strong>{{ app.appType }} APP.</strong> The sign-off sequence is Prepared → CAO Recommended → Recommended → Approved. PPMP additions stop once it is prepared.
        </p>
      </div>

      <!-- METADATA SUMMARY CARDS -->
      <section class="drmc-card grid gap-5 p-5 sm:grid-cols-2 lg:grid-cols-6">
        <div>
          <p class="text-[11px] font-semibold uppercase tracking-wider text-slate-600">APP Reference</p>
          <p class="mt-1 font-mono text-sm font-bold text-brand-700">{{ app.appReference }}</p>
        </div>
        <div>
          <p class="text-[11px] font-semibold uppercase tracking-wider text-slate-600">Planning Year</p>
          <p class="mt-1 font-semibold text-slate-900 tabular-nums">
            FY {{ getPlanningYear(app.planningYearId) ?? app.planningYearId }}
          </p>
        </div>
        <div>
          <p class="text-[11px] font-semibold uppercase tracking-wider text-slate-600">Status</p>
          <div class="mt-1">
            <span
              :class="[
                'inline-flex items-center gap-1.5 rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ring-inset',
                getPPMPStatusStyle(app.status).pill,
              ]"
            >
              <span :class="['h-1.5 w-1.5 rounded-full', getPPMPStatusStyle(app.status).dot]" />
              {{ app.status }}
            </span>
          </div>
        </div>
        <div>
          <p class="text-[11px] font-semibold uppercase tracking-wider text-slate-600">Revision</p>
          <p class="mt-1 font-semibold text-slate-900 tabular-nums">No. {{ app.revisionNo }}</p>
        </div>
        <div>
          <p class="text-[11px] font-semibold uppercase tracking-wider text-slate-600">Consolidated Categories</p>
          <p class="mt-1 font-semibold text-slate-900 tabular-nums">{{ app.categories.length }}</p>
        </div>
        <div>
          <p class="text-[11px] font-semibold uppercase tracking-wider text-slate-600">Total Estimated Budget</p>
          <p class="mt-1 text-base font-extrabold text-brand-700 tabular-nums">
            {{ formatPHP(app.totalEstimatedBudget) }}
          </p>
        </div>
      </section>

      <!-- RA 12009 APP DATA SUMMARY STRIP -->
      <section class="drmc-card space-y-3 bg-slate-50/50 p-4">
        <div class="grid gap-4 sm:grid-cols-3 lg:grid-cols-6">
          <div>
            <p class="text-[10px] font-semibold uppercase tracking-wider text-slate-600">EPA Budget</p>
            <p class="text-[10px] text-slate-400">Early Procurement</p>
            <p class="mt-0.5 text-sm font-bold text-slate-900 tabular-nums">{{ formatPHP(app.totalEPABudget ?? 0) }}</p>
          </div>
          <div>
            <p class="text-[10px] font-semibold uppercase tracking-wider text-slate-600">PS-DBM CSE Total</p>
            <p class="text-[10px] text-slate-400">Common-Use Supplies</p>
            <p class="mt-0.5 text-sm font-bold text-slate-900 tabular-nums">{{ formatPHP(app.totalPSDBMCSEBudget ?? 0) }}</p>
          </div>
          <div>
            <p class="text-[10px] font-semibold uppercase tracking-wider text-slate-600">MOOE Total</p>
            <p class="text-[10px] text-slate-400">Operating Expenses</p>
            <p class="mt-0.5 text-sm font-bold text-slate-900 tabular-nums">{{ formatPHP(app.totalMOOE ?? 0) }}</p>
          </div>
          <div>
            <p class="text-[10px] font-semibold uppercase tracking-wider text-slate-600">Capital Outlay Total</p>
            <p class="text-[10px] text-slate-400">Equipment / Capital</p>
            <p class="mt-0.5 text-sm font-bold text-slate-900 tabular-nums">{{ formatPHP(app.totalCapitalOutlay ?? 0) }}</p>
          </div>
          <div>
            <p class="text-[10px] font-semibold uppercase tracking-wider text-slate-600">Competitive Bidding</p>
            <p class="text-[10px] text-slate-400">Public Bidding</p>
            <p class="mt-0.5 text-sm font-bold text-slate-900 tabular-nums">{{ formatPHP(app.totalCompetitiveBiddingBudget ?? 0) }}</p>
          </div>
          <div>
            <p class="text-[10px] font-semibold uppercase tracking-wider text-slate-600">Alternative Modes</p>
            <p class="text-[10px] text-slate-400">SVP / Shopping / Direct</p>
            <p class="mt-0.5 text-sm font-bold text-slate-900 tabular-nums">{{ formatPHP(app.totalAlternativeModesBudget ?? 0) }}</p>
          </div>
        </div>

        <div
          v-if="isAPPPreparer && app.status === 'Draft'"
          class="flex flex-wrap items-center justify-between gap-2 border-t border-slate-200/80 pt-2.5 text-xs text-slate-600"
        >
          <span>
            To set <strong>EPA</strong>, <strong>PS-DBM CSE</strong>, <strong>MOOE</strong>, or <strong>Capital Outlay</strong> amounts, edit individual items in Consolidated Items before clicking <strong>Prepared By</strong>.
          </span>
          <button
            type="button"
            class="font-semibold text-brand-700 hover:text-brand-900"
            @click="activeDetailTab = 'items'"
          >
            Go to Consolidated Items →
          </button>
        </div>
      </section>

      <!-- SEMI-ANNUAL UPDATED APP SCHEDULE / REMINDER (DETAIL VIEW) -->
      <div
        v-if="detailSemiAnnualStatus"
        :class="[
          'flex flex-wrap items-center justify-between gap-3 rounded-xl border px-4 py-3 text-sm',
          detailSemiAnnualStatus.severity === 'warning'
            ? 'border-amber-300 bg-amber-50 text-amber-950'
            : detailSemiAnnualStatus.severity === 'upcoming'
              ? 'border-sky-300 bg-sky-50 text-sky-950'
              : 'border-slate-200 bg-slate-50/80 text-slate-700',
        ]"
      >
        <div class="flex items-start gap-2.5">
          <CalendarClock
            :size="18"
            :class="[
              'mt-0.5 shrink-0',
              detailSemiAnnualStatus.severity === 'warning'
                ? 'text-amber-700'
                : detailSemiAnnualStatus.severity === 'upcoming'
                  ? 'text-sky-700'
                  : 'text-slate-500',
            ]"
          />
          <div>
            <p class="font-semibold">
              <template v-if="detailSemiAnnualStatus.isOverdue">
                Semi-Annual Updated APP Due (6-Month GPPB Review Reached)
              </template>
              <template v-else-if="detailSemiAnnualStatus.hasPendingSupplemental">
                {{ detailSemiAnnualStatus.pendingSupplementalCount }} PBDC-Approved Supplemental PPMP(s) Ready for Updated APP
              </template>
              <template v-else-if="detailSemiAnnualStatus.isUpcoming">
                Semi-Annual Updated APP Coming Due ({{ detailSemiAnnualStatus.nextDueDateLabel }})
              </template>
              <template v-else>
                Semi-Annual Updated APP Schedule: Next 6-month review due on {{ detailSemiAnnualStatus.nextDueDateLabel }}
              </template>
            </p>
            <p class="mt-0.5 text-xs opacity-85">
              Last approved {{ detailSemiAnnualStatus.baselineDateLabel }} ({{ detailSemiAnnualStatus.daysElapsed }} day(s) ago).
              Under RA 12009 / GPPB rules, consolidate any approved Supplemental / Revised PPMPs into an Updated APP at least every 6 months.
            </p>
          </div>
        </div>

        <button
          v-if="isAPPPreparer && (detailSemiAnnualStatus.isOverdue || detailSemiAnnualStatus.isUpcoming || detailSemiAnnualStatus.hasPendingSupplemental)"
          type="button"
          class="drmc-btn-primary text-xs"
          @click="activeDetailTab = 'distribution'"
        >
          Start Updated APP Revision
        </button>
      </div>

      <!-- APP DETAIL TABS -->
      <div
        role="tablist"
        aria-label="APP detail sections"
        class="flex flex-wrap gap-2 border-b border-slate-200 pb-2"
      >
        <button
          type="button"
          role="tab"
          :aria-selected="activeDetailTab === 'overview'"
          class="inline-flex items-center gap-2 rounded-xl px-4 py-2 text-sm font-semibold transition"
          :class="
            activeDetailTab === 'overview'
              ? 'bg-brand-700 text-white shadow-xs'
              : 'bg-white text-slate-700 ring-1 ring-slate-200 hover:bg-slate-50'
          "
          @click="activeDetailTab = 'overview'"
        >
          <span>Sign-offs &amp; Consolidation</span>
        </button>

        <button
          type="button"
          role="tab"
          :aria-selected="activeDetailTab === 'items'"
          class="inline-flex items-center gap-2 rounded-xl px-4 py-2 text-sm font-semibold transition"
          :class="
            activeDetailTab === 'items'
              ? 'bg-brand-700 text-white shadow-xs'
              : 'bg-white text-slate-700 ring-1 ring-slate-200 hover:bg-slate-50'
          "
          @click="activeDetailTab = 'items'"
        >
          <span>Consolidated Items</span>
          <span
            class="rounded-full px-2 py-0.5 text-xs tabular-nums"
            :class="activeDetailTab === 'items' ? 'bg-white/20 text-white' : 'bg-slate-100 text-slate-600'"
          >
            {{ totalConsolidatedItems }}
          </span>
        </button>

        <button
          type="button"
          role="tab"
          :aria-selected="activeDetailTab === 'distribution'"
          class="inline-flex items-center gap-2 rounded-xl px-4 py-2 text-sm font-semibold transition"
          :class="
            activeDetailTab === 'distribution'
              ? 'bg-brand-700 text-white shadow-xs'
              : 'bg-white text-slate-700 ring-1 ring-slate-200 hover:bg-slate-50'
          "
          @click="activeDetailTab = 'distribution'"
        >
          <span>Distribution &amp; Revisions</span>
          <span
            class="rounded-full px-2 py-0.5 text-xs tabular-nums"
            :class="activeDetailTab === 'distribution' ? 'bg-white/20 text-white' : 'bg-slate-100 text-slate-600'"
          >
            {{ app.distributions?.length ?? 0 }}
          </span>
        </button>
      </div>

      <!-- TAB 1: SIGN-OFFS & CONSOLIDATION -->
      <div v-show="activeDetailTab === 'overview'" role="tabpanel" class="space-y-6">
        <!-- REQUIRED APP SIGN-OFFS -->
      <section class="drmc-card p-5">
        <div class="mb-4">
          <h2 class="text-base font-semibold text-slate-900">APP Approval Sign-offs</h2>
          <p class="mt-1 text-xs text-slate-500">
            Each stage is completed in order by a different assigned user. The APP is final only after HoPE approval.
          </p>
        </div>

        <div
          v-if="nextSignOffGuide"
          :class="[
            'mb-4 flex items-start gap-3 rounded-xl border p-3.5 text-sm',
            nextSignOffGuide.isYourTurn
              ? 'border-emerald-200 bg-emerald-50/80 text-emerald-950'
              : 'border-slate-200 bg-slate-50 text-slate-800',
          ]"
        >
          <Info
            :size="18"
            :class="[
              'mt-0.5 shrink-0',
              nextSignOffGuide.isYourTurn ? 'text-emerald-700' : 'text-slate-500',
            ]"
          />
          <div>
            <p class="font-semibold">{{ nextSignOffGuide.title }}</p>
            <p class="mt-0.5 text-xs opacity-90">{{ nextSignOffGuide.description }}</p>
          </div>
        </div>

        <div class="grid gap-3 lg:grid-cols-4">
          <article
            v-for="stage in approvalStages"
            :key="stage.action"
            class="rounded-xl border border-slate-200 bg-slate-50/60 p-4"
          >
            <div class="flex items-start justify-between gap-2">
              <div>
                <p class="text-xs font-semibold uppercase tracking-wide text-slate-500">
                  {{ stage.title }}
                </p>
                <p class="mt-1 text-sm font-semibold text-slate-900">
                  {{ stage.position }}
                </p>
                <p class="mt-0.5 text-xs text-slate-500">{{ stage.role }}</p>
              </div>
              <span
                :class="[
                  'rounded-full px-2.5 py-1 text-[11px] font-semibold',
                  stage.isComplete
                    ? 'bg-brand-50 text-brand-700'
                    : 'bg-slate-100 text-slate-500',
                ]"
              >
                {{ stage.isComplete ? 'Completed' : 'Pending' }}
              </span>
            </div>

            <p class="mt-4 text-sm font-medium text-slate-800">
              {{ stage.userName || 'Awaiting sign-off' }}
            </p>
            <p v-if="stage.actedAt" class="mt-1 text-xs text-slate-500">
              {{ formatDatePH(stage.actedAt, { includeTime: true }) }}
            </p>

            <button
              v-if="canRecordApproval(stage.action)"
              type="button"
              :disabled="isRecordingApproval"
              class="drmc-btn-primary mt-4 w-full justify-center px-3 py-2 text-xs"
              @click="recordAPPApproval(stage.action)"
            >
              {{
                isRecordingApproval
                  ? 'Recording...'
                  : stage.action === 'prepare'
                    ? 'Mark as Prepared'
                    : stage.action === 'caoRecommend'
                      ? 'CAO Recommend'
                      : stage.action === 'recommend'
                      ? 'Recommend APP'
                      : 'Approve APP'
              }}
            </button>
          </article>
        </div>
      </section>

      <!-- SUBSEQUENTLY REVIEWED PPMPS CALLOUT / ACTION BAR -->
      <div
        v-if="isProcurementStaff && app.status === 'Draft' && (pbdcApprovedPPMPCounts[app.planningYearId] ?? 0) > 0"
        class="flex flex-col justify-between gap-3 rounded-xl border border-amber-200 bg-amber-50/80 p-4 sm:flex-row sm:items-center"
      >
        <div class="flex items-start gap-2.5">
          <Layers :size="18" class="mt-0.5 shrink-0 text-amber-700" />
          <div>
            <p class="text-sm font-semibold text-amber-950">
              {{ pbdcApprovedPPMPCounts[app.planningYearId] }} newly PBDC-approved PPMP(s) available for FY {{ getPlanningYear(app.planningYearId) }}
            </p>
            <p class="text-xs text-amber-800">
              Consolidate them into this {{ app.appType }} APP draft.
            </p>
          </div>
        </div>

        <button
          type="button"
          :disabled="isAddingReviewedPPMPs"
          class="drmc-btn-primary shrink-0 shadow-xs"
          @click="addReviewedPPMPs"
        >
          <Plus :size="16" />
          {{
            isAddingReviewedPPMPs
              ? 'Consolidating...'
              : `Add PPMPs (${pbdcApprovedPPMPCounts[app.planningYearId]})`
          }}
        </button>
      </div>
      </div>

      <!-- TAB 3: APP REVISION & DISTRIBUTION -->
      <div v-show="activeDetailTab === 'distribution'" role="tabpanel" class="space-y-6">
        <div
          v-if="app.status !== 'Approved' && (app.distributions?.length ?? 0) === 0"
          class="drmc-card p-8 text-center text-sm text-slate-600"
        >
          Distribution tracking and Updated APP revisions become available once all 4 sign-offs are Approved.
        </div>

        <section
          v-if="app.status === 'Approved' || (app.distributions?.length ?? 0) > 0"
          class="drmc-card space-y-4 p-5"
        >
        <div class="flex flex-wrap items-center justify-between gap-2">
          <div>
            <h2 class="text-base font-semibold text-slate-900">APP Revision &amp; Distribution</h2>
            <p class="mt-0.5 text-xs text-slate-500">
              Distribute approved APP copies to MMS, FMO, Accounting, Budget, and COA, or start an Updated APP revision.
            </p>
          </div>
        </div>

        <div v-if="isProcurementStaff && app.status === 'Approved'" class="grid gap-4 md:grid-cols-2">
          <div class="space-y-2 rounded-xl border border-slate-200 bg-slate-50/50 p-4">
            <h3 class="text-xs font-bold uppercase tracking-wider text-slate-600">Record Distribution</h3>
            <input
              v-model="distributionUnit"
              type="text"
              placeholder="Recipient unit (e.g., MMS, FMO, Accounting, Budget, COA)"
              class="drmc-input text-xs"
            />
            <input
              v-model="distributionRemarks"
              type="text"
              placeholder="Optional distribution remarks"
              class="drmc-input text-xs"
            />
            <button
              type="button"
              :disabled="isRecordingDistribution"
              class="drmc-btn-primary px-3 py-1.5 text-xs"
              @click="recordAPPDistribution"
            >
              {{ isRecordingDistribution ? 'Recording...' : 'Record Distribution' }}
            </button>
          </div>

          <div class="space-y-2 rounded-xl border border-slate-200 bg-slate-50/50 p-4">
            <h3 class="text-xs font-bold uppercase tracking-wider text-slate-600">Start Updated APP Revision</h3>
            <input
              v-model="revisionReason"
              type="text"
              placeholder="Basis / reason for APP update"
              class="drmc-input text-xs"
            />
            <button
              type="button"
              :disabled="isSubmittingRevision"
              class="drmc-btn-secondary px-3 py-1.5 text-xs"
              @click="startAPPRevision"
            >
              {{ isSubmittingRevision ? 'Starting...' : 'Start Revision' }}
            </button>
          </div>
        </div>

        <div v-if="app.status === 'Approved'" class="rounded-xl border border-brand-200/80 bg-brand-50/30 p-4 space-y-3">
          <div class="flex flex-wrap items-center justify-between gap-2">
            <div>
              <h3 class="text-xs font-bold uppercase tracking-wider text-brand-800">
                GPPB Submission &amp; Transparency Seal / PhilGEPS Posting
              </h3>
              <p class="mt-0.5 text-xs text-slate-600">
                Track statutory submission to GPPB and public posting on the agency Transparency Seal / PhilGEPS.
              </p>
            </div>
            <span
              class="rounded-full px-2.5 py-0.5 text-[11px] font-semibold"
              :class="
                app.gppbSubmittedAt || app.transparencyPostedAt || app.postingReference
                  ? 'bg-emerald-50 text-emerald-800 ring-1 ring-inset ring-emerald-600/20'
                  : 'bg-amber-50 text-amber-800 ring-1 ring-inset ring-amber-600/20'
              "
            >
              {{
                app.gppbSubmittedAt || app.transparencyPostedAt || app.postingReference
                  ? 'Posting Recorded'
                  : 'Pending Posting'
              }}
            </span>
          </div>

          <div v-if="canManagePosting" class="grid gap-3 md:grid-cols-3">
            <div>
              <label class="mb-1 block text-[11px] font-semibold text-slate-700">
                GPPB Submission Date
              </label>
              <input
                v-model="gppbSubmittedDate"
                type="date"
                class="drmc-input bg-white text-xs"
                :disabled="isRecordingPosting"
              />
            </div>

            <div>
              <label class="mb-1 block text-[11px] font-semibold text-slate-700">
                Transparency / PhilGEPS Posting Date
              </label>
              <input
                v-model="transparencyPostedDate"
                type="date"
                class="drmc-input bg-white text-xs"
                :disabled="isRecordingPosting"
              />
            </div>

            <div>
              <label class="mb-1 block text-[11px] font-semibold text-slate-700">
                Posting Reference / Portal Link
              </label>
              <input
                v-model="postingReference"
                type="text"
                maxlength="300"
                placeholder="e.g., GPPB Receipt # or PhilGEPS URL"
                class="drmc-input bg-white text-xs"
                :disabled="isRecordingPosting"
              />
            </div>
          </div>

          <div v-else class="grid gap-3 text-xs text-slate-700 md:grid-cols-3">
            <div>
              <span class="font-semibold text-slate-900">GPPB Submission:</span>
              {{ app.gppbSubmittedAt ? formatDatePH(app.gppbSubmittedAt) : 'Not recorded' }}
            </div>
            <div>
              <span class="font-semibold text-slate-900">Transparency / PhilGEPS:</span>
              {{ app.transparencyPostedAt ? formatDatePH(app.transparencyPostedAt) : 'Not recorded' }}
            </div>
            <div>
              <span class="font-semibold text-slate-900">Reference:</span>
              {{ app.postingReference || '—' }}
            </div>
          </div>

          <div v-if="canManagePosting" class="flex justify-end">
            <button
              type="button"
              :disabled="isRecordingPosting"
              class="drmc-btn-primary px-3.5 py-1.5 text-xs"
              @click="requestSavePostingRecord"
            >
              {{ isRecordingPosting ? 'Saving...' : 'Save Posting Record' }}
            </button>
          </div>
        </div>

        <div v-if="(app.distributions?.length ?? 0) > 0" class="overflow-hidden rounded-xl border border-slate-200">
          <table class="w-full text-left text-xs">
            <thead class="bg-slate-50 text-[11px] font-semibold uppercase tracking-wider text-slate-500">
              <tr>
                <th class="px-4 py-2.5">Recipient Unit</th>
                <th class="px-4 py-2.5">Distributed At</th>
                <th class="px-4 py-2.5">Remarks</th>
                <th class="px-4 py-2.5">Acknowledgement</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              <tr v-for="dist in app.distributions" :key="dist.appDistributionId">
                <td class="px-4 py-2.5 font-semibold text-slate-900">{{ dist.recipientUnit }}</td>
                <td class="px-4 py-2.5 text-slate-600 tabular-nums">{{ formatDatePH(dist.distributedAt, { includeTime: true }) }}</td>
                <td class="px-4 py-2.5 text-slate-600">{{ dist.remarks || '—' }}</td>
                <td class="px-4 py-2.5">
                  <span v-if="dist.acknowledgedAt" class="text-xs font-medium text-emerald-700">
                    Acknowledged {{ formatDatePH(dist.acknowledgedAt, { includeTime: true }) }}
                  </span>
                  <button
                    v-else
                    type="button"
                    class="drmc-btn-secondary px-2.5 py-1 text-xs"
                    @click="acknowledgeAPPDistribution(dist.appDistributionId)"
                  >
                    Acknowledge Receipt
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>
      </div>

      <!-- TAB 2: CONSOLIDATED ITEMS -->
      <div v-show="activeDetailTab === 'items'" role="tabpanel" class="space-y-6">
      <!-- SEARCH & COLUMN DENSITY BAR -->
      <div
        v-if="app.categories.length > 0"
        class="drmc-card flex flex-col justify-between gap-3 bg-slate-50/40 p-4 sm:flex-row sm:items-center"
      >
        <div class="relative flex-1">
          <Search
            :size="16"
            class="pointer-events-none absolute left-3.5 top-1/2 -translate-y-1/2 text-slate-400"
          />
          <input
            v-model="itemSearch"
            type="text"
            placeholder="Filter consolidated items by project, description, unit, UACS, or PPMP reference..."
            class="drmc-input pl-10 pr-9"
          />
          <button
            v-if="itemSearch"
            type="button"
            class="absolute right-2.5 top-1/2 -translate-y-1/2 rounded-md p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-600"
            title="Clear search"
            @click="itemSearch = ''"
          >
            <X :size="14" />
          </button>
        </div>

        <div class="flex flex-wrap items-center gap-2.5">
          <span class="text-xs font-medium text-slate-500 tabular-nums">
            Created {{ formatDatePH(app.createdAt) }} · {{ totalConsolidatedItems }} item(s)
          </span>

          <button
            type="button"
            class="drmc-btn-secondary px-3.5 py-2 text-xs"
            @click="showAllColumns = !showAllColumns"
          >
            <Columns :size="15" />
            {{ showAllColumns ? 'Compact View (12 cols)' : 'Full APP Columns (27 cols)' }}
          </button>
        </div>
      </div>

      <!-- QUICK CATEGORY JUMP PILLS -->
      <div
        v-if="filteredCategories.length > 1"
        class="flex flex-wrap items-center gap-2"
      >
        <span class="text-xs font-semibold text-slate-400">Jump to:</span>
        <a
          v-for="cat in filteredCategories"
          :key="`jump-${cat.appCategoryId}`"
          :href="`#app-cat-${cat.appCategoryId}`"
          class="rounded-full border border-slate-200 bg-white px-3 py-1 text-xs font-semibold text-slate-700 transition hover:border-brand-400 hover:bg-brand-50 hover:text-brand-700"
        >
          {{ getCategoryName(cat.categoryId) }} ({{ cat.items.length }})
        </a>
      </div>

      <!-- CATEGORY SECTIONS -->
      <section
        v-for="category in filteredCategories"
        :id="`app-cat-${category.appCategoryId}`"
        :key="category.appCategoryId"
        class="drmc-card scroll-mt-6 overflow-hidden"
      >
        <div class="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200/80 bg-slate-50/70 px-5 py-4">
          <div>
            <h2 class="text-base font-semibold text-slate-900">{{ getCategoryName(category.categoryId) }}</h2>
            <p class="mt-0.5 text-xs text-slate-500 tabular-nums">
              {{ category.items.length }} consolidated item(s)
            </p>
          </div>
          <div class="text-right">
            <p class="text-[10px] font-semibold uppercase tracking-wider text-slate-400">Category Total</p>
            <span class="text-base font-extrabold text-brand-700 tabular-nums">
              {{ formatPHP(category.totalEstimatedBudget) }}
            </span>
          </div>
        </div>

        <div class="overflow-x-auto">
          <table class="w-full text-left text-xs">
            <thead class="border-b border-slate-200/80 bg-slate-50 text-[11px] font-semibold uppercase tracking-wider text-slate-500">
              <tr>
                <th v-if="showAllColumns" class="whitespace-nowrap px-4 py-3">PAP Code</th>
                <th v-if="showAllColumns" class="whitespace-nowrap px-4 py-3">Object Code / UACS</th>
                <th class="sticky left-0 z-10 min-w-60 bg-slate-50 px-4 py-3 shadow-[1px_0_0_0_rgb(226,232,240)]">
                  Procurement Project
                </th>
                <th class="min-w-52 px-4 py-3">General Description</th>
                <th class="whitespace-nowrap px-4 py-3">End-User / Unit</th>
                <th class="whitespace-nowrap px-4 py-3">Classification</th>
                <th class="whitespace-nowrap px-4 py-3">Mode</th>
                <th v-if="showAllColumns" class="whitespace-nowrap px-4 py-3">EPA?</th>
                <th v-if="showAllColumns" class="whitespace-nowrap px-4 py-3">PS-DBM CSE?</th>
                <th v-if="showAllColumns" class="whitespace-nowrap px-4 py-3">Bid Criteria</th>
                <th v-if="showAllColumns" class="whitespace-nowrap px-4 py-3">Marginalized Sector</th>
                <th v-if="showAllColumns" class="whitespace-nowrap px-4 py-3">Green Specs</th>
                <th v-if="showAllColumns" class="whitespace-nowrap px-4 py-3">Target PR Date</th>
                <th class="whitespace-nowrap px-4 py-3">Activity Start</th>
                <th class="whitespace-nowrap px-4 py-3">Activity End</th>
                <th class="whitespace-nowrap px-4 py-3">Source of Funds</th>
                <th class="whitespace-nowrap px-4 py-3 text-right">ABC Total</th>
                <th v-if="showAllColumns" class="whitespace-nowrap px-4 py-3 text-right">MOOE</th>
                <th v-if="showAllColumns" class="whitespace-nowrap px-4 py-3 text-right">Capital Outlay</th>
                <th v-if="showAllColumns" class="whitespace-nowrap px-4 py-3 text-right">Multi-Year Cost</th>
                <th v-if="showAllColumns" class="whitespace-nowrap px-4 py-3 text-right">Life Cycle Cost</th>
                <th v-if="showAllColumns" class="whitespace-nowrap px-4 py-3">Strategy / Tools</th>
                <th v-if="showAllColumns" class="whitespace-nowrap px-4 py-3">Prospective Bidders</th>
                <th v-if="showAllColumns" class="whitespace-nowrap px-4 py-3">Observers</th>
                <th v-if="showAllColumns" class="whitespace-nowrap px-4 py-3">Procurement Agent</th>
                <th v-if="showAllColumns" class="whitespace-nowrap px-4 py-3">Collaborating Entities</th>
                <th class="whitespace-nowrap px-4 py-3">Remarks</th>
                <th class="whitespace-nowrap px-4 py-3">Source PPMP</th>
                <th class="whitespace-nowrap px-4 py-3 text-center">Details</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-slate-100">
              <tr
                v-for="item in category.items"
                :key="item.appItemId"
                :class="[
                  'group transition-colors hover:bg-slate-50/90',
                  item.isUpdatedInRevision ? 'bg-amber-50/60' : '',
                ]"
              >
                <td v-if="showAllColumns" class="whitespace-nowrap px-4 py-3.5 font-mono text-slate-600">{{ displayValue(item.papCode) }}</td>
                <td v-if="showAllColumns" class="whitespace-nowrap px-4 py-3.5 font-mono text-slate-600">{{ displayValue(item.objectCode) }}</td>

                <td class="sticky left-0 z-10 max-w-xs bg-white px-4 py-3.5 font-semibold text-slate-900 shadow-[1px_0_0_0_rgb(241,245,249)] group-hover:bg-slate-50">
                  <p class="line-clamp-2" :title="getProjectName(item) || undefined">
                    {{ displayValue(getProjectName(item)) }}
                  </p>
                  <div v-if="item.isUpdatedInRevision || item.isEarlyProcurementActivity || item.isPSDBMCSE" class="mt-1 flex flex-wrap gap-1">
                    <span v-if="item.isUpdatedInRevision" class="rounded bg-amber-100 px-1.5 py-0.5 text-[10px] font-bold text-amber-800">Updated</span>
                    <span v-if="item.isEarlyProcurementActivity" class="rounded bg-blue-100 px-1.5 py-0.5 text-[10px] font-bold text-blue-800">EPA</span>
                    <span v-if="item.isPSDBMCSE" class="rounded bg-emerald-100 px-1.5 py-0.5 text-[10px] font-bold text-emerald-800">CSE</span>
                  </div>
                </td>

                <td class="max-w-xs px-4 py-3.5 text-slate-600">
                  <p class="line-clamp-2" :title="getGeneralDescription(item) || undefined">
                    {{ displayValue(getGeneralDescription(item)) }}
                  </p>
                </td>

                <td class="whitespace-nowrap px-4 py-3.5 text-slate-700">
                  {{ displayValue(getEndUser(item)) }}
                </td>

                <td class="whitespace-nowrap px-4 py-3.5 text-slate-600">
                  {{ displayValue(getClassification(item, getCategoryName(category.categoryId))) }}
                </td>

                <td class="whitespace-nowrap px-4 py-3.5 text-slate-600">
                  {{ displayValue(getModeOfProcurement(item)) }}
                </td>

                <td v-if="showAllColumns" class="whitespace-nowrap px-4 py-3.5 text-slate-600">{{ item.isEarlyProcurementActivity ? 'Yes' : 'No' }}</td>
                <td v-if="showAllColumns" class="whitespace-nowrap px-4 py-3.5 text-slate-600">{{ item.isPSDBMCSE ? 'Yes' : 'No' }}</td>
                <td v-if="showAllColumns" class="whitespace-nowrap px-4 py-3.5 text-slate-600">{{ displayValue(item.bidEvaluationCriteria) }}</td>
                <td v-if="showAllColumns" class="whitespace-nowrap px-4 py-3.5 text-slate-600">{{ displayYesNo(item.marginalizedSectorConsideration) }}</td>
                <td v-if="showAllColumns" class="whitespace-nowrap px-4 py-3.5 text-slate-600">{{ displayYesNo(item.greenTechnicalSpecifications) }}</td>
                <td v-if="showAllColumns" class="whitespace-nowrap px-4 py-3.5 text-slate-600">{{ displayValue(item.targetPRSubmissionDate) }}</td>

                <td class="whitespace-nowrap px-4 py-3.5 text-slate-600 tabular-nums">
                  {{ displayValue(getActivityStart(item)) }}
                </td>
                <td class="whitespace-nowrap px-4 py-3.5 text-slate-600 tabular-nums">
                  {{ displayValue(getActivityEnd(item)) }}
                </td>
                <td class="whitespace-nowrap px-4 py-3.5 text-slate-600">
                  {{ displayValue(getSourceOfFunds(item)) }}
                </td>

                <td class="whitespace-nowrap px-4 py-3.5 text-right font-bold text-slate-900 tabular-nums">
                  {{ formatPHP(item.estimatedBudget) }}
                </td>

                <td v-if="showAllColumns" class="whitespace-nowrap px-4 py-3.5 text-right text-slate-600 tabular-nums">{{ item.mooe === null ? '—' : formatPHP(item.mooe) }}</td>
                <td v-if="showAllColumns" class="whitespace-nowrap px-4 py-3.5 text-right text-slate-600 tabular-nums">{{ item.capitalOutlay === null ? '—' : formatPHP(item.capitalOutlay) }}</td>
                <td v-if="showAllColumns" class="whitespace-nowrap px-4 py-3.5 text-right text-slate-600 tabular-nums">{{ item.multiYearContractCost === null ? '—' : formatPHP(item.multiYearContractCost) }}</td>
                <td v-if="showAllColumns" class="whitespace-nowrap px-4 py-3.5 text-right text-slate-600 tabular-nums">{{ item.lifeCycleCost === null ? '—' : formatPHP(item.lifeCycleCost) }}</td>
                <td v-if="showAllColumns" class="whitespace-nowrap px-4 py-3.5 text-slate-600">{{ displayValue(item.procurementStrategyTools) }}</td>
                <td v-if="showAllColumns" class="whitespace-nowrap px-4 py-3.5 text-slate-600">{{ displayValue(item.prospectiveBidders) }}</td>
                <td v-if="showAllColumns" class="whitespace-nowrap px-4 py-3.5 text-slate-600">{{ displayValue(item.potentialObservers) }}</td>
                <td v-if="showAllColumns" class="whitespace-nowrap px-4 py-3.5 text-slate-600">{{ displayValue(item.procurementAgent) }}</td>
                <td v-if="showAllColumns" class="whitespace-nowrap px-4 py-3.5 text-slate-600">{{ displayValue(item.collaboratingEntities) }}</td>

                <td class="max-w-44 px-4 py-3.5 text-slate-600">
                  <p class="line-clamp-2" :title="item.remarks || undefined">
                    {{ displayValue(item.remarks) }}
                  </p>
                </td>

                <td class="whitespace-nowrap px-4 py-3.5">
                  <div class="flex flex-wrap gap-1.5">
                    <template v-for="source in getItemSources(item)" :key="source.appItemSourceId">
                      <RouterLink
                        v-if="source.ppmpId > 0"
                        :to="{ name: 'ppmp-details', params: { id: source.ppmpId } }"
                        class="rounded-md bg-brand-50 px-2 py-0.5 text-xs font-semibold text-brand-700 ring-1 ring-inset ring-brand-600/20 hover:bg-brand-100"
                        :title="
                          source.contributedBudget !== undefined
                            ? `${source.contributedQuantity ?? ''} · ${formatPHP(source.contributedBudget)}`
                            : source.ppmpReference
                        "
                      >
                        {{ source.ppmpReference }}
                      </RouterLink>
                      <span
                        v-else
                        class="rounded-md bg-slate-100 px-2 py-0.5 text-xs font-semibold text-slate-700"
                      >
                        {{ source.ppmpReference }}
                      </span>
                    </template>

                    <span v-if="getItemSources(item).length === 0" class="text-xs text-slate-400">
                      —
                    </span>
                  </div>
                </td>

                <td class="whitespace-nowrap px-4 py-3.5 text-center">
                  <div class="inline-flex items-center gap-1.5">
                    <button
                      type="button"
                      class="inline-flex items-center gap-1 rounded-lg border border-blue-200 bg-blue-50/70 px-2.5 py-1 text-xs font-semibold text-blue-700 transition hover:bg-blue-100"
                      @click="selectedAppItem = { item, categoryName: getCategoryName(category.categoryId) }"
                    >
                      <Eye :size="13" />
                      Details
                    </button>
                    <button
                      v-if="isAPPPreparer && app?.status === 'Draft'"
                      type="button"
                      class="inline-flex items-center gap-1 rounded-lg border border-brand-200 bg-brand-50/80 px-2.5 py-1 text-xs font-semibold text-brand-700 transition hover:bg-brand-100"
                      @click="selectedAppItem = { item, categoryName: getCategoryName(category.categoryId) }; startEditingAppItem()"
                    >
                      Edit
                    </button>
                  </div>
                </td>
              </tr>

              <tr v-if="category.items.length === 0">
                <td :colspan="showAllColumns ? 27 : 12" class="px-4 py-8 text-center text-sm text-slate-500">
                  No items in this category.
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <div
        v-if="app.categories.length > 0 && filteredCategories.length === 0"
        class="drmc-card p-10 text-center"
      >
        <p class="text-sm font-semibold text-slate-700">No consolidated items match "{{ itemSearch }}".</p>
        <button
          type="button"
          class="drmc-btn-secondary mt-3 text-xs"
          @click="itemSearch = ''"
        >
          Clear search
        </button>
      </div>

      <div v-if="app.categories.length === 0" class="drmc-card p-10 text-center text-sm text-slate-500">
        This APP draft has no category data.
      </div>
      </div>
    </template>
  </div>

  <!-- ================================================================ -->
  <!-- APP ITEM FULL DETAILS MODAL                                      -->
  <!-- ================================================================ -->
  <Teleport to="body">
    <div
      v-if="selectedAppItem"
      class="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/60 p-4 backdrop-blur-2xs"
      @click.self="closeAppItemModal"
    >
      <div
        role="dialog"
        aria-modal="true"
        aria-labelledby="app-item-modal-title"
        class="flex max-h-[88vh] w-full max-w-3xl flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-2xl"
      >
        <div class="flex items-start justify-between gap-4 border-b border-slate-200 bg-slate-50/80 px-6 py-4">
          <div>
            <span class="rounded-lg bg-brand-50 px-2.5 py-0.5 text-xs font-semibold text-brand-800 ring-1 ring-inset ring-brand-700/20">
              {{ selectedAppItem.categoryName }}
            </span>
            <h3 id="app-item-modal-title" class="mt-1.5 text-base font-bold text-slate-900">
              Consolidated APP Line Item Details
            </h3>
          </div>

          <button
            type="button"
            aria-label="Close item details modal"
            class="rounded-lg p-1.5 text-slate-600 transition hover:bg-slate-200/70 hover:text-slate-900"
            @click="closeAppItemModal"
          >
            <X :size="20" aria-hidden="true" />
          </button>
        </div>

        <div class="flex-1 space-y-5 overflow-y-auto p-6 text-xs">
          <!-- PROJECT & DESCRIPTION -->
          <div class="rounded-xl border border-slate-200/80 bg-slate-50/60 p-4">
            <p class="text-[11px] font-semibold uppercase tracking-wider text-slate-600">
              Procurement Project
            </p>
            <p class="mt-1 whitespace-pre-wrap text-sm font-bold text-slate-900">
              {{ displayValue(getProjectName(selectedAppItem.item)) }}
            </p>

            <div class="mt-3 border-t border-slate-200/80 pt-3">
              <p class="text-[11px] font-semibold uppercase tracking-wider text-slate-600">
                General Description
              </p>
              <p class="mt-1 whitespace-pre-wrap leading-relaxed text-slate-700">
                {{ displayValue(getGeneralDescription(selectedAppItem.item)) }}
              </p>
            </div>
          </div>

          <!-- BUDGET SUMMARY -->
          <div class="grid grid-cols-2 gap-3 sm:grid-cols-5">
            <div class="rounded-xl border border-brand-200 bg-brand-50/40 p-3">
              <p class="text-[10px] font-semibold uppercase tracking-wider text-brand-800">ABC Total</p>
              <p class="mt-1 text-sm font-extrabold text-brand-800 tabular-nums">
                {{ formatPHP(selectedAppItem.item.estimatedBudget) }}
              </p>
            </div>
            <div class="rounded-xl border border-slate-200/80 p-3">
              <p class="text-[10px] font-semibold uppercase tracking-wider text-slate-600">MOOE</p>
              <p class="mt-1 font-semibold text-slate-800 tabular-nums">
                {{ selectedAppItem.item.mooe === null ? '—' : formatPHP(selectedAppItem.item.mooe) }}
              </p>
            </div>
            <div class="rounded-xl border border-slate-200/80 p-3">
              <p class="text-[10px] font-semibold uppercase tracking-wider text-slate-400">Capital Outlay</p>
              <p class="mt-1 font-semibold text-slate-800 tabular-nums">
                {{ selectedAppItem.item.capitalOutlay === null ? '—' : formatPHP(selectedAppItem.item.capitalOutlay) }}
              </p>
            </div>
            <div class="rounded-xl border border-slate-200/80 p-3">
              <p class="text-[10px] font-semibold uppercase tracking-wider text-slate-400">Multi-Year Cost</p>
              <p class="mt-1 font-semibold text-slate-800 tabular-nums">
                {{ selectedAppItem.item.multiYearContractCost === null ? '—' : formatPHP(selectedAppItem.item.multiYearContractCost) }}
              </p>
            </div>
            <div class="rounded-xl border border-slate-200/80 p-3">
              <p class="text-[10px] font-semibold uppercase tracking-wider text-slate-400">Life Cycle Cost</p>
              <p class="mt-1 font-semibold text-slate-800 tabular-nums">
                {{ selectedAppItem.item.lifeCycleCost === null ? '—' : formatPHP(selectedAppItem.item.lifeCycleCost) }}
              </p>
            </div>
          </div>

          <!-- PROCUREMENT & SCHEDULE FIELDS -->
          <div class="grid grid-cols-1 gap-3 rounded-xl border border-slate-200/80 p-4 sm:grid-cols-2">
            <div>
              <span class="font-semibold text-slate-500">End-User / Implementing Unit:</span>
              <p class="mt-0.5 font-medium text-slate-900">{{ displayValue(getEndUser(selectedAppItem.item)) }}</p>
            </div>
            <div>
              <span class="font-semibold text-slate-500">Classification:</span>
              <p class="mt-0.5 font-medium text-slate-900">
                {{ displayValue(getClassification(selectedAppItem.item, selectedAppItem.categoryName)) }}
              </p>
            </div>
            <div>
              <span class="font-semibold text-slate-500">PAP Code / Object Code (UACS):</span>
              <p class="mt-0.5 font-mono font-medium text-slate-900">
                {{ displayValue(selectedAppItem.item.papCode) }} / {{ displayValue(selectedAppItem.item.objectCode) }}
              </p>
            </div>
            <div>
              <span class="font-semibold text-slate-500">Mode of Procurement:</span>
              <p class="mt-0.5 font-medium text-slate-900">{{ displayValue(getModeOfProcurement(selectedAppItem.item)) }}</p>
            </div>
            <div>
              <span class="font-semibold text-slate-500">Activity Timeline:</span>
              <p class="mt-0.5 font-medium tabular-nums text-slate-900">
                {{ displayValue(getActivityStart(selectedAppItem.item)) }} to {{ displayValue(getActivityEnd(selectedAppItem.item)) }}
              </p>
            </div>
            <div>
              <span class="font-semibold text-slate-500">Target PR Submission Date:</span>
              <p class="mt-0.5 font-medium text-slate-900">{{ displayValue(selectedAppItem.item.targetPRSubmissionDate) }}</p>
            </div>
            <div>
              <span class="font-semibold text-slate-500">Source of Funds:</span>
              <p class="mt-0.5 font-medium text-slate-900">{{ displayValue(getSourceOfFunds(selectedAppItem.item)) }}</p>
            </div>
            <div>
              <span class="font-semibold text-slate-500">Bid Evaluation Criteria:</span>
              <p class="mt-0.5 font-medium text-slate-900">{{ displayValue(selectedAppItem.item.bidEvaluationCriteria) }}</p>
            </div>
            <div>
              <span class="font-semibold text-slate-500">Marginalized Sector / Green Specs:</span>
              <p class="mt-0.5 font-medium text-slate-900">
                Marginalized: {{ displayYesNo(selectedAppItem.item.marginalizedSectorConsideration) }} ·
                Green Specs: {{ displayYesNo(selectedAppItem.item.greenTechnicalSpecifications) }}
              </p>
            </div>
            <div>
              <span class="font-semibold text-slate-500">Strategy / Tools:</span>
              <p class="mt-0.5 font-medium text-slate-900">{{ displayValue(selectedAppItem.item.procurementStrategyTools) }}</p>
            </div>
            <div>
              <span class="font-semibold text-slate-500">Prospective Bidders / Observers:</span>
              <p class="mt-0.5 font-medium text-slate-900">
                {{ displayValue(selectedAppItem.item.prospectiveBidders) }} · {{ displayValue(selectedAppItem.item.potentialObservers) }}
              </p>
            </div>
            <div>
              <span class="font-semibold text-slate-500">Procurement Agent / Collaborating Entities:</span>
              <p class="mt-0.5 font-medium text-slate-900">
                {{ displayValue(selectedAppItem.item.procurementAgent) }} · {{ displayValue(selectedAppItem.item.collaboratingEntities) }}
              </p>
            </div>
            <div class="sm:col-span-2">
              <span class="font-semibold text-slate-500">Remarks:</span>
              <p class="mt-0.5 whitespace-pre-wrap font-medium text-slate-900">{{ displayValue(selectedAppItem.item.remarks) }}</p>
            </div>
          </div>

          <!-- EDIT RA 12009 APP FIELDS (DRAFT ONLY) -->
          <div v-if="isEditingAppItem && editAppItemForm" class="space-y-3 rounded-xl border border-brand-200 bg-brand-50/30 p-4">
            <h4 class="text-xs font-bold uppercase tracking-wider text-brand-800">
              Edit RA 12009 APP Fields (HOP-QR-PRO-002)
            </h4>
            <div class="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <label class="text-xs font-medium text-slate-700">PAP Code
                <input v-model="editAppItemForm.papCode" type="text" class="drmc-input mt-1 text-xs" />
              </label>
              <label class="text-xs font-medium text-slate-700">Object Code (UACS)
                <input v-model="editAppItemForm.objectCode" type="text" class="drmc-input mt-1 text-xs" />
              </label>
              <label class="text-xs font-medium text-slate-700">Criteria for Bid Evaluation
                <select v-model="editAppItemForm.bidEvaluationCriteria" class="drmc-input mt-1 text-xs">
                  <option :value="null">Select criteria</option>
                  <option value="LCRB">Lowest Calculated and Responsive Bid (LCRB)</option>
                  <option value="MEARB">Most Economically Advantageous Responsive Bid (MEARB)</option>
                  <option value="MARB/HRRB">Most Advantageous / Highest Rated Responsive Bid (MARB/HRRB)</option>
                  <option value="LCCRB">Lowest Comparative or Competitive Responsive Bid (LCCRB)</option>
                </select>
              </label>
              <label class="text-xs font-medium text-slate-700">Procurement Strategy / Tools
                <input
                  v-model="editAppItemForm.procurementStrategyTools"
                  type="text"
                  placeholder="e.g., Framework Agreement, Pooled Procurement, LCA/LCCA"
                  class="drmc-input mt-1 text-xs"
                />
              </label>
              <label class="text-xs font-medium text-slate-700">MOOE (PhP)
                <input v-model.number="editAppItemForm.mooe" type="number" step="0.01" min="0" class="drmc-input mt-1 text-xs" />
              </label>
              <label class="text-xs font-medium text-slate-700">Capital Outlay (PhP)
                <input v-model.number="editAppItemForm.capitalOutlay" type="number" step="0.01" min="0" class="drmc-input mt-1 text-xs" />
              </label>
              <label class="flex items-center gap-2 pt-2 text-xs font-medium text-slate-700">
                <input v-model="editAppItemForm.isEarlyProcurementActivity" type="checkbox" class="h-4 w-4 rounded border-slate-300" />
                Early Procurement Activity (EPA)
              </label>
              <label class="flex items-center gap-2 pt-2 text-xs font-medium text-slate-700">
                <input v-model="editAppItemForm.isPSDBMCSE" type="checkbox" class="h-4 w-4 rounded border-slate-300" />
                PS-DBM Common-Use Supplies &amp; Equipment (CSE)
              </label>
              <label class="text-xs font-medium text-slate-700 sm:col-span-2">Remarks
                <textarea v-model="editAppItemForm.remarks" rows="2" class="drmc-input mt-1 text-xs" />
              </label>
            </div>
            <div class="flex justify-end gap-2 pt-2">
              <button type="button" class="drmc-btn-secondary px-3 py-1.5 text-xs" @click="isEditingAppItem = false">
                Cancel
              </button>
              <button type="button" :disabled="isSavingAppItem" class="drmc-btn-primary px-3 py-1.5 text-xs" @click="saveAppItemEdit">
                {{ isSavingAppItem ? 'Saving...' : 'Save Changes' }}
              </button>
            </div>
          </div>

          <!-- SOURCE PPMPS -->
          <div>
            <h4 class="mb-2 text-xs font-bold uppercase tracking-wider text-slate-500">
              Source PPMP Contributions ({{ getItemSources(selectedAppItem.item).length }})
            </h4>

            <div
              v-if="getItemSources(selectedAppItem.item).length > 0"
              class="overflow-hidden rounded-xl border border-slate-200"
            >
              <table class="w-full text-left text-xs">
                <thead class="bg-slate-50 text-[11px] font-semibold uppercase tracking-wider text-slate-500">
                  <tr>
                    <th class="px-3.5 py-2">PPMP Reference</th>
                    <th class="px-3.5 py-2 text-right">Contributed Qty</th>
                    <th class="px-3.5 py-2 text-right">Contributed Budget</th>
                  </tr>
                </thead>
                <tbody class="divide-y divide-slate-100">
                  <tr v-for="src in getItemSources(selectedAppItem.item)" :key="src.appItemSourceId">
                    <td class="px-3.5 py-2 font-semibold text-brand-700">
                      <RouterLink
                        v-if="src.ppmpId > 0"
                        :to="{ name: 'ppmp-details', params: { id: src.ppmpId } }"
                        class="hover:underline"
                        @click="selectedAppItem = null"
                      >
                        {{ src.ppmpReference }}
                      </RouterLink>
                      <span v-else>{{ src.ppmpReference }}</span>
                    </td>
                    <td class="px-3.5 py-2 text-right tabular-nums text-slate-700">
                      {{ src.contributedQuantity ?? '—' }}
                    </td>
                    <td class="px-3.5 py-2 text-right font-semibold tabular-nums text-slate-900">
                      {{ src.contributedBudget !== undefined ? formatPHP(src.contributedBudget) : '—' }}
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>

            <p v-else class="rounded-xl bg-slate-50 p-3 text-slate-500">
              No source PPMP breakdown recorded for this item.
            </p>
          </div>
        </div>

        <div class="flex justify-between gap-2 border-t border-slate-200 bg-slate-50 px-6 py-3.5">
          <div>
            <button
              v-if="app && app.status === 'Draft' && isAPPPreparer && !isEditingAppItem"
              type="button"
              class="drmc-btn-primary px-4 py-2 text-sm"
              @click="startEditingAppItem"
            >
              Edit RA 12009 Fields
            </button>
          </div>
          <button
            type="button"
            class="drmc-btn-secondary px-4 py-2 text-sm"
            @click="closeAppItemModal"
          >
            Close
          </button>
        </div>
      </div>
    </div>
  </Teleport>

  <!-- CONFIRMATION MODAL -->
  <Teleport to="body">
    <div
      v-if="pendingConfirmAction"
      class="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/55 p-4 backdrop-blur-2xs"
      @click.self="pendingConfirmAction = null"
    >
      <div
        role="dialog"
        aria-modal="true"
        :aria-label="pendingConfirmAction.title"
        class="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl"
      >
        <h3 class="text-lg font-bold text-slate-900">
          {{ pendingConfirmAction.title }}
        </h3>
        <p class="mt-2 text-sm leading-relaxed text-slate-600">
          {{ pendingConfirmAction.description }}
        </p>

        <div class="mt-6 flex justify-end gap-2.5">
          <button
            type="button"
            class="drmc-btn-secondary px-4 py-2 text-sm"
            @click="pendingConfirmAction = null"
          >
            Cancel
          </button>
          <button
            type="button"
            class="drmc-btn-primary px-4 py-2 text-sm"
            @click="confirmPendingAction"
          >
            {{ pendingConfirmAction.confirmLabel }}
          </button>
        </div>
      </div>
    </div>
  </Teleport>
</template>