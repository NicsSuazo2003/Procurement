import { computed, onMounted, ref } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import type {
  PendingSupportingAttachment,
  PPMPItem,
  PPMPItemTeamAllocation,
  PPMPPlanningFields,
} from '../models/ppmp.types'
import type {
  PlanningYearCategoryDto,
  DepartmentSectionDto,
  PlanningYearCatalogueItemDto,
} from '../models/master-data.types'
import type {
  CreatePPMPRequest,
  PPMPDetailApi,
  PPMPSubmissionType,
} from '../models/ppmp-api.types'
import {
  getPPMPTemplateDefaults,
  isPPMPProjectType,
  normalizePPMPProjectType,
} from '../models/ppmp-template.defaults'
import type { TeamDto } from '../models/team.types'

import { useAuthStore } from '@/stores/auth'
import { ppmpApiService } from '../services/ppmpApiService'
import { teamApiService } from '../services/teamApiService'
import { userCategoryPreferenceApiService } from '../services/userCategoryPreferenceApiService'

import { usePPMPFormViewModel } from './usePPMPFormViewModel'
import { usePPMPMasterData } from './usePPMPMasterData'

interface SectionAllocationDraft {
  sectionId: string
  sectionName: string
  quantity: number
}

type TeamAllocationDraft = Pick<PPMPItemTeamAllocation, 'teamId' | 'quantity'>

interface ManualItemDraft {
  teamAllocations: TeamAllocationDraft[]
  generalDescriptionAndObjective: string
  projectType: string
  preProcurementConference: boolean | null
  recommendedModeOfProcurement: string
  startOfProcurementActivity: string
  endOfProcurementActivity: string
  expectedDeliveryImplementationPeriod: string
  sourceOfFunds: string
  attachedSupportingDocuments: string
  pendingAttachments: PendingSupportingAttachment[]
  unit: string
  unitPrice: number
  sectionAllocations: SectionAllocationDraft[]
}

interface CatalogueItemDraft extends ManualItemDraft {
  catalogueItemId: number | null
}

const ADDITIONAL_SHEET_CATEGORY_ID = -1

export type CreatePPMPViewModel = ReturnType<typeof useCreatePPMPViewModel>

export function useCreatePPMPViewModel() {
  const router = useRouter()
  const route = useRoute()
  const authStore = useAuthStore()

  const isEditMode = computed(() => Boolean(route.params.id))
  const currentUserName = computed(() => authStore.user?.fullName ?? '')
  const currentUserPosition = computed(() => authStore.user?.position ?? '')

  async function navigateToPPMPList(): Promise<void> {
    await router.push('/ppmp')
  }

  const {
    form,
    errors,
    isSaving,
    estimatedBudget,
    addItem: addFormItem,
    updateItem: updateFormItem,
  } = usePPMPFormViewModel()

  const {
    departments,
    planningYears,
    planningYearCategories,
    sections,
    isLoading,
    error: masterDataError,
    loadInitialData,
    loadSections,
    loadCategories,
    loadItems,
  } = usePPMPMasterData()

  const selectedPlanningYearId = ref<number | null>(null)
  const submissionType = ref<PPMPSubmissionType>('Initial')
  const planType = ref<'Indicative' | 'Final'>('Indicative')
  const isAddendum = ref(false)
  const carriedFromReference = ref<string | null>(null)
  const editingDraftReference = ref<string | null>(null)
  const showSubmitConfirmModal = ref(false)
  const availableTeams = ref<TeamDto[]>([])
  const preferredCategories = ref<PlanningYearCategoryDto[]>([])
  const hasLoadedPreferences = ref(false)
  const isLoadingCategories = ref(false)

  const activeCategoryId = ref<number | null>(null)
  const itemEntryMode = ref<'catalogue' | 'manual'>('catalogue')
  const catalogueItems = ref<PlanningYearCatalogueItemDto[]>([])
  const catalogueItemsCategoryId = ref<number | null>(null)
  const isLoadingCatalogueItems = ref(false)
  const catalogueSearch = ref('')
  const catalogueItemDrafts = ref<Record<number, CatalogueItemDraft>>({})
  const expandedAllocationRows = ref<number[]>([])
  const pageError = ref('')

  const itemDrafts = ref<Record<number, ManualItemDraft>>({})
  const editingLineId = ref<number | null>(null)

  let nextLineId = Date.now()
  let catalogueRequestId = 0

  const currentDepartment = computed(() => {
    const departmentId = authStore.user?.departmentId

    return departments.value.find((department) => department.departmentId === departmentId)
  })
  const activeSections = computed(() => sections.value.filter((section) => section.isActive))
  const isSectionScopedUser = computed(() => authStore.user?.sectionId != null)
  const currentEndUserUnit = computed(() => {
    const assignedSection = activeSections.value.find(
      (section) => section.sectionId === authStore.user?.sectionId,
    )

    return (
      authStore.user?.sectionName?.trim() ||
      assignedSection?.sectionName ||
      currentDepartment.value?.departmentName ||
      form.value.department ||
      ''
    )
  })

  const activeCategories = computed(() => preferredCategories.value)

  const selectedItems = computed(() => form.value.items.filter((item) => Number(item.quantity) > 0))
  const printCategories = computed(() => [
    ...activeCategories.value,
    ...(selectedItems.value.some((item) => item.catalogItemId === null)
      ? [{ categoryId: ADDITIONAL_SHEET_CATEGORY_ID, categoryName: 'Additional Sheet' }]
      : []),
  ])

  const errorMessage = computed(
    () => pageError.value || errors.value[0] || masterDataError.value || '',
  )

  const activeCategory = computed(
    () =>
      activeCategories.value.find((category) => category.categoryId === activeCategoryId.value) ??
      null,
  )

  function getCategoryName(categoryId: number): string {
    return activeCategories.value.find((category) => category.categoryId === categoryId)
      ?.categoryName ?? ''
  }

  function getDefaultSectionAllocations(): SectionAllocationDraft[] {
    if (!isSectionScopedUser.value) return []

    const assignedSection = activeSections.value.find(
      (section) => section.sectionId === authStore.user?.sectionId,
    )
    if (!assignedSection) return []

    return [{
      sectionId: String(assignedSection.sectionId),
      sectionName: assignedSection.sectionName,
      quantity: 0,
    }]
  }

  async function loadAvailableTeams(): Promise<void> {
    const sectionId = authStore.user?.sectionId
    if (!isSectionScopedUser.value || sectionId == null) return

    try {
      availableTeams.value = await teamApiService.getBySection(sectionId)
      pageError.value = ''
    } catch (error) {
      pageError.value =
        error instanceof Error ? error.message : 'Unable to load your unit teams.'
    }
  }

  function createEmptyDraft(categoryId: number): ManualItemDraft {
    return {
      teamAllocations: [],
      generalDescriptionAndObjective: '',
      projectType: 'Goods',
      preProcurementConference: null,
      ...getPPMPTemplateDefaults(getCategoryName(categoryId)),
      pendingAttachments: [],
      unit: '',
      unitPrice: 0,
      sectionAllocations: getDefaultSectionAllocations(),
    }
  }

  function createEmptyCatalogueDraft(categoryId: number): CatalogueItemDraft {
    return {
      catalogueItemId: null,
      teamAllocations: [],
      generalDescriptionAndObjective: '',
      projectType: 'Goods',
      preProcurementConference: null,
      ...getPPMPTemplateDefaults(getCategoryName(categoryId)),
      pendingAttachments: [],
      unit: '',
      unitPrice: 0,
      sectionAllocations: getDefaultSectionAllocations(),
    }
  }

  function getCatalogueItemDraft(categoryId: number): CatalogueItemDraft {
    if (!catalogueItemDrafts.value[categoryId]) {
      catalogueItemDrafts.value[categoryId] = createEmptyCatalogueDraft(categoryId)
    }

    return catalogueItemDrafts.value[categoryId]!
  }

  function getItemDraft(categoryId: number): ManualItemDraft {
    if (!itemDrafts.value[categoryId]) {
      itemDrafts.value[categoryId] = createEmptyDraft(categoryId)
    }

    return itemDrafts.value[categoryId]!
  }

  function resetItemDraft(categoryId: number): void {
    itemDrafts.value[categoryId] = createEmptyDraft(categoryId)
  }

  async function selectCategoryTab(categoryId: number): Promise<void> {
    activeCategoryId.value = categoryId
    editingLineId.value = null
    pageError.value = ''

    const planningYear = planningYears.value.find(
      (year) => year.planningYearId === selectedPlanningYearId.value,
    )
    if (planningYear) {
      await loadCatalogueItems(planningYear.planningYearId, categoryId)
    }
  }

  function setItemEntryMode(mode: 'catalogue' | 'manual'): void {
    itemEntryMode.value = mode
    pageError.value = ''
  }

  async function loadCatalogueItems(planningYearId: number, categoryId: number): Promise<void> {
    const requestId = ++catalogueRequestId
    isLoadingCatalogueItems.value = true
    catalogueItems.value = []
    catalogueItemsCategoryId.value = null

    try {
      const planningYear = planningYears.value.find(
        (year) => year.planningYearId === planningYearId,
      )
      if (!planningYear) {
        throw new Error('The selected planning year could not be found.')
      }

      const result = await loadItems(planningYear.year, categoryId)
      if (requestId !== catalogueRequestId) return

      catalogueItems.value = result
      catalogueItemsCategoryId.value = categoryId
      if (masterDataError.value) {
        pageError.value = masterDataError.value
      }
    } catch (error) {
      if (requestId !== catalogueRequestId) return

      pageError.value =
        error instanceof Error ? error.message : 'Unable to load planning year catalogue items.'
    } finally {
      if (requestId === catalogueRequestId) {
        isLoadingCatalogueItems.value = false
      }
    }
  }

  const filteredCatalogueItems = computed(() => {
    const search = catalogueSearch.value.trim().toLowerCase()
    if (!search) return catalogueItems.value

    return catalogueItems.value.filter((item) =>
      [item.itemCode, item.itemName, item.itemType, item.unit, item.specifications].some((value) =>
        value?.toLowerCase().includes(search),
      ),
    )
  })

  function selectCatalogueItem(
    category: PlanningYearCategoryDto,
    catalogueItem: PlanningYearCatalogueItemDto,
  ): void {
    const draft = getCatalogueItemDraft(category.categoryId)
    draft.catalogueItemId = catalogueItem.itemId
    draft.generalDescriptionAndObjective = catalogueItem.itemName
    draft.unit = catalogueItem.unit
    draft.unitPrice = catalogueItem.abcPerUnit
    draft.projectType = 'Goods'
    pageError.value = ''
  }

  function addCatalogueItem(category: PlanningYearCategoryDto): void {
    pageError.value = ''
    const draft = getCatalogueItemDraft(category.categoryId)
    const catalogueItem = catalogueItems.value.find((item) => item.itemId === draft.catalogueItemId)
    const monthPattern = /^\d{4}-(0[1-9]|1[0-2])$/

    if (!catalogueItem) {
      pageError.value = 'Please select an item from the catalogue.'
      return
    }

    if (!validateDraftTeamAllocations(draft)) return

    if (!draft.generalDescriptionAndObjective.trim()) {
      pageError.value =
        'Please enter the general description and objective of the project to be procured.'
      return
    }

    if (!isPPMPProjectType(draft.projectType)) {
      pageError.value =
        'Please choose a valid project type: Goods, Infrastructure, or Consulting Services.'
      return
    }

    if (draft.preProcurementConference === null) {
      pageError.value = 'Please indicate whether a pre-procurement conference is applicable.'
      return
    }

    if (!draft.unit.trim()) {
      pageError.value = 'Please enter the unit of issue.'
      return
    }

    if (
      String(draft.unitPrice).trim().length === 0 ||
      !Number.isFinite(Number(draft.unitPrice)) ||
      Number(draft.unitPrice) < 0
    ) {
      pageError.value = 'ABC per unit must be a valid non-negative amount.'
      return
    }

    if (
      Math.abs(Number(draft.unitPrice) * 100 - Math.round(Number(draft.unitPrice) * 100)) >
      0.000001
    ) {
      pageError.value = 'ABC per unit must have no more than two decimal places.'
      return
    }

    if (!draft.recommendedModeOfProcurement.trim()) {
      pageError.value = 'Please enter the recommended mode of procurement.'
      return
    }

    if (
      !monthPattern.test(draft.startOfProcurementActivity) ||
      !monthPattern.test(draft.endOfProcurementActivity)
    ) {
      pageError.value = 'Please enter valid start and end months for procurement activity.'
      return
    }

    if (draft.endOfProcurementActivity < draft.startOfProcurementActivity) {
      pageError.value = 'Procurement activity cannot end before it starts.'
      return
    }

    if (!draft.expectedDeliveryImplementationPeriod.trim()) {
      pageError.value = 'Please enter the expected delivery or implementation period.'
      return
    }

    if (!draft.sourceOfFunds.trim()) {
      pageError.value = 'Please enter the source of funds.'
      return
    }

    if (!isSectionScopedUser.value && draft.sectionAllocations.length === 0) {
      pageError.value = 'Please select at least one department section for this item.'
      return
    }

    const invalidAllocation =
      !isSectionScopedUser.value &&
      draft.sectionAllocations.some(
        (allocation) =>
          !Number.isFinite(Number(allocation.quantity)) ||
          Number(allocation.quantity) <= 0 ||
          Math.abs(
            Number(allocation.quantity) * 100 -
              Math.round(Number(allocation.quantity) * 100),
          ) > 0.000001,
      )

    if (invalidAllocation) {
      pageError.value =
        'Section quantities must be positive numbers with no more than two decimal places.'
      return
    }

    const quantity = draftTotalQuantity(draft)
    if (quantity <= 0) {
      pageError.value = 'The total requested quantity must be greater than zero.'
      return
    }

    addFormItem({
      lineId: nextLineId++,
      catalogItemId: catalogueItem.itemId,
      categoryId: category.categoryId,
      teamId: draft.teamAllocations[0]?.teamId ?? null,
      teamAllocations: draft.teamAllocations.map((allocation) => ({ ...allocation })),
      code: catalogueItem.itemCode,
      name: catalogueItem.itemName,
      category: category.categoryName,
      itemType: catalogueItem.itemType,
      unit: draft.unit.trim(),
      specifications: catalogueItem.specifications ?? '',
      generalDescriptionAndObjective: draft.generalDescriptionAndObjective.trim(),
      projectType: draft.projectType.trim(),
      preProcurementConference: draft.preProcurementConference,
      recommendedModeOfProcurement: draft.recommendedModeOfProcurement.trim(),
      startOfProcurementActivity: draft.startOfProcurementActivity,
      endOfProcurementActivity: draft.endOfProcurementActivity,
      expectedDeliveryImplementationPeriod: draft.expectedDeliveryImplementationPeriod.trim(),
      sourceOfFunds: draft.sourceOfFunds.trim(),
      attachedSupportingDocuments: draft.attachedSupportingDocuments.trim(),
      pendingAttachments: [...draft.pendingAttachments],
      uploadedDocuments: [],
      quantity,
      unitPrice: Number(draft.unitPrice),
      sectionAllocations: draftSectionAllocations(draft),
    })

    catalogueItemDrafts.value[category.categoryId] = createEmptyCatalogueDraft(category.categoryId)
    catalogueSearch.value = ''
    errors.value = []
  }

  function quickAddCatalogueItems(
    category: PlanningYearCategoryDto,
    entries: Array<{ itemId: number; quantity: number; unitPrice?: number }>,
  ): number {
    pageError.value = ''
    const validEntries = entries.filter((entry) => Number(entry.quantity) > 0)
    if (validEntries.length === 0) {
      pageError.value = 'Enter a whole-number quantity of at least 1 for at least one item.'
      return 0
    }

    for (const entry of validEntries) {
      const qty = Number(entry.quantity)
      if (!Number.isFinite(qty) || qty <= 0 || Math.floor(qty) !== qty) {
        pageError.value = 'Quantities must be whole numbers (per DRMC HOP-GL-PRO-004).'
        return 0
      }
      if (entry.unitPrice !== undefined && (!Number.isFinite(Number(entry.unitPrice)) || Number(entry.unitPrice) < 0)) {
        pageError.value = 'ABC per unit must be a valid non-negative amount.'
        return 0
      }
    }

    const fallbackSection = isSectionScopedUser.value
      ? activeSections.value.find((section) => section.sectionId === authStore.user?.sectionId) ??
        activeSections.value[0]
      : activeSections.value[0]

    const templateDefaults = getPPMPTemplateDefaults(category.categoryName)
    const mode = category.defaultModeOfProcurement?.trim() || templateDefaults.recommendedModeOfProcurement
    const startMonth = category.defaultStartOfProcurementActivity?.trim() || templateDefaults.startOfProcurementActivity
    const endMonth = category.defaultEndOfProcurementActivity?.trim() || templateDefaults.endOfProcurementActivity
    const deliveryPeriod =
      category.defaultExpectedDeliveryImplementationPeriod?.trim() ||
      templateDefaults.expectedDeliveryImplementationPeriod
    const sourceOfFunds = category.defaultSourceOfFunds?.trim() || templateDefaults.sourceOfFunds

    let added = 0
    for (const entry of validEntries) {
      const catalogueItem = catalogueItems.value.find((item) => item.itemId === entry.itemId)
      if (!catalogueItem) continue

      const qty = Math.floor(Number(entry.quantity))
      const unitPrice =
        catalogueItem.abcPerUnit > 0
          ? Number(catalogueItem.abcPerUnit)
          : Number(entry.unitPrice ?? 0)
      const projectType = normalizePPMPProjectType(catalogueItem.itemType || 'Goods')
      const totalAmount = qty * unitPrice
      const preProcThreshold =
        projectType === 'Infrastructure'
          ? 10_000_000
          : projectType === 'Consulting Services'
            ? 2_000_000
            : 5_000_000

      const sectionAllocations = fallbackSection
        ? [
            {
              sectionId: String(fallbackSection.sectionId),
              sectionName: fallbackSection.sectionName,
              quantity: qty,
            },
          ]
        : []

      addFormItem({
        lineId: nextLineId++,
        catalogItemId: catalogueItem.itemId,
        categoryId: category.categoryId,
        teamId: null,
        teamAllocations: [],
        code: catalogueItem.itemCode,
        name: catalogueItem.itemName,
        category: category.categoryName,
        itemType: catalogueItem.itemType,
        unit: catalogueItem.unit,
        specifications: catalogueItem.specifications ?? '',
        generalDescriptionAndObjective: catalogueItem.itemName,
        projectType,
        preProcurementConference: totalAmount > preProcThreshold,
        recommendedModeOfProcurement: mode,
        startOfProcurementActivity: startMonth,
        endOfProcurementActivity: endMonth,
        expectedDeliveryImplementationPeriod: deliveryPeriod,
        sourceOfFunds,
        attachedSupportingDocuments: '',
        pendingAttachments: [],
        uploadedDocuments: [],
        quantity: qty,
        unitPrice,
        sectionAllocations,
      })
      added++
    }

    errors.value = []
    return added
  }

  const previousPPMPs = ref<
    Array<{
      ppmpId: number
      ppmpReference: string
      planningYear: number
      planType: string
      ppmpType: string
      status: string
      itemCount: number
      estimatedBudget: number
    }>
  >([])
  const isLoadingPreviousPPMPs = ref(false)
  const isCloningPPMP = ref(false)
  const cloneSummary = ref<string | null>(null)

  async function loadPreviousPPMPs(): Promise<void> {
    isLoadingPreviousPPMPs.value = true
    pageError.value = ''
    try {
      const paged = await ppmpApiService.getPaged({ page: 1, pageSize: 30 })
      previousPPMPs.value = paged.items
        .filter((row) => row.itemCount > 0)
        .map((row) => ({
          ppmpId: row.ppmpId,
          ppmpReference: row.ppmpReference,
          planningYear: row.planningYear,
          planType: row.planType,
          ppmpType: row.ppmpType,
          status: row.status,
          itemCount: row.itemCount,
          estimatedBudget: row.estimatedBudget,
        }))
    } catch (error) {
      pageError.value =
        error instanceof Error ? error.message : 'Unable to load previous PPMPs for cloning.'
    } finally {
      isLoadingPreviousPPMPs.value = false
    }
  }

  async function cloneFromPreviousPPMP(
    sourcePpmpId: number,
  ): Promise<{ addedCount: number; repricedCount: number; skippedCount: number; reference: string } | null> {
    const targetYear = planningYears.value.find(
      (year) => year.planningYearId === selectedPlanningYearId.value,
    )
    if (!targetYear) {
      pageError.value = 'Please select a target Planning Year before cloning.'
      return null
    }

    isCloningPPMP.value = true
    pageError.value = ''
    cloneSummary.value = null

    try {
      const source = await ppmpApiService.getById(sourcePpmpId)
      const validCategoriesById = new Map(
        planningYearCategories.value.map((cat) => [cat.categoryId, cat]),
      )

      // Fetch latest catalogue prices for every category present in the source PPMP
      const distinctCategoryIds = [
        ...new Set(
          source.items
            .filter((item) => item.itemId !== null && validCategoriesById.has(item.categoryId))
            .map((item) => item.categoryId),
        ),
      ]

      const latestItemsByCategory = new Map<number, Map<number, PlanningYearCatalogueItemDto>>()
      await Promise.all(
        distinctCategoryIds.map(async (catId) => {
          try {
            const catItems = await loadItems(targetYear.year, catId)
            latestItemsByCategory.set(
              catId,
              new Map(catItems.map((ci) => [ci.itemId, ci])),
            )
          } catch {
            latestItemsByCategory.set(catId, new Map())
          }
        }),
      )

      const fallbackSection = isSectionScopedUser.value
        ? activeSections.value.find((section) => section.sectionId === authStore.user?.sectionId) ??
          activeSections.value[0]
        : activeSections.value[0]

      let addedCount = 0
      let repricedCount = 0
      let skippedCount = 0

      for (const item of source.items) {
        const targetCategory = validCategoriesById.get(item.categoryId)
        if (!targetCategory) {
          skippedCount++
          continue
        }

        let unitPrice = Number(item.unitPrice)
        let unit = item.unit
        let itemName = (item.generalDescriptionAndObjective || item.itemDescription || '').trim()

        if (item.itemId !== null) {
          const latestMap = latestItemsByCategory.get(item.categoryId)
          const latestCatalogueItem = latestMap?.get(item.itemId)
          if (!latestCatalogueItem) {
            // Item is no longer active in this planning year's catalogue
            skippedCount++
            continue
          }
          if (latestCatalogueItem.abcPerUnit > 0) {
            if (Math.abs(latestCatalogueItem.abcPerUnit - unitPrice) > 0.005) {
              repricedCount++
            }
            unitPrice = Number(latestCatalogueItem.abcPerUnit)
          }
          unit = latestCatalogueItem.unit || unit
          itemName = latestCatalogueItem.itemName || itemName
        }

        const wholeQty = Math.max(1, Math.round(Number(item.quantity)))
        const sectionAllocations =
          item.sectionAllocations.length > 0
            ? item.sectionAllocations.map((allocation) => ({
                sectionId: String(allocation.sectionId),
                sectionName: allocation.sectionName,
                quantity: Math.max(1, Math.round(Number(allocation.quantity))),
              }))
            : fallbackSection
              ? [
                  {
                    sectionId: String(fallbackSection.sectionId),
                    sectionName: fallbackSection.sectionName,
                    quantity: wholeQty,
                  },
                ]
              : []

        const totalQty =
          sectionAllocations.length > 0
            ? sectionAllocations.reduce((sum, a) => sum + a.quantity, 0)
            : wholeQty

        const templateDefaults = getPPMPTemplateDefaults(targetCategory.categoryName)
        const projectType = normalizePPMPProjectType(item.projectType || item.itemType)

        addFormItem({
          lineId: nextLineId++,
          catalogItemId: item.itemId,
          categoryId: item.categoryId,
          teamId: item.teamAllocations?.[0]?.teamId ?? item.teamId ?? null,
          teamAllocations: (item.teamAllocations ?? []).map((a) => ({
            teamId: a.teamId,
            quantity: Math.max(1, Math.round(Number(a.quantity))),
          })),
          code: item.itemCode,
          name: itemName,
          category: targetCategory.categoryName,
          itemType: projectType,
          unit,
          specifications: item.specifications ?? '',
          generalDescriptionAndObjective: itemName,
          projectType,
          preProcurementConference: item.preProcurementConference,
          recommendedModeOfProcurement:
            targetCategory.defaultModeOfProcurement?.trim() ||
            templateDefaults.recommendedModeOfProcurement,
          startOfProcurementActivity:
            targetCategory.defaultStartOfProcurementActivity?.trim() ||
            templateDefaults.startOfProcurementActivity,
          endOfProcurementActivity:
            targetCategory.defaultEndOfProcurementActivity?.trim() ||
            templateDefaults.endOfProcurementActivity,
          expectedDeliveryImplementationPeriod:
            targetCategory.defaultExpectedDeliveryImplementationPeriod?.trim() ||
            templateDefaults.expectedDeliveryImplementationPeriod,
          sourceOfFunds:
            targetCategory.defaultSourceOfFunds?.trim() ||
            templateDefaults.sourceOfFunds,
          attachedSupportingDocuments: item.attachedSupportingDocuments,
          pendingAttachments: [],
          uploadedDocuments: [],
          quantity: totalQty,
          unitPrice,
          sectionAllocations,
        })
        addedCount++
      }

      carriedFromReference.value = source.ppmpReference
      const summaryParts = [
        `Cloned ${addedCount} item(s) from ${source.ppmpReference} (FY ${source.planningYear}) into this draft.`,
      ]
      if (repricedCount > 0) {
        summaryParts.push(`${repricedCount} item(s) updated to FY ${targetYear.year} Procurement prices.`)
      }
      if (skippedCount > 0) {
        summaryParts.push(`${skippedCount} inactive/unassigned item(s) skipped.`)
      }
      cloneSummary.value = summaryParts.join(' ')

      // Jump to the first category that has cloned items
      const firstClonedCat = form.value.items[0]?.categoryId
      if (firstClonedCat) {
        await selectCategoryTab(firstClonedCat)
      }

      return { addedCount, repricedCount, skippedCount, reference: source.ppmpReference }
    } catch (error) {
      pageError.value =
        error instanceof Error ? error.message : 'Unable to clone items from the selected PPMP.'
      return null
    } finally {
      isCloningPPMP.value = false
    }
  }

  function getItemEntryLabel(item: PPMPItem): string {
    return item.catalogItemId === null ? 'Additional Sheet item' : 'Procurement default item'
  }

  function getItemsForCategory(categoryId: number): PPMPItem[] {
    return form.value.items.filter((item) => item.categoryId === categoryId)
  }

  function selectedItemsInCategory(categoryId: number): number {
    return getItemsForCategory(categoryId).filter((item) => Number(item.quantity) > 0).length
  }

  function categoryTotal(categoryId: number): number {
    return getItemsForCategory(categoryId).reduce(
      (sum, item) => sum + Number(item.quantity || 0) * Number(item.unitPrice || 0),
      0,
    )
  }

  function getItemsForPrintCategory(categoryId: number): PPMPItem[] {
    return form.value.items.filter((item) =>
      categoryId === ADDITIONAL_SHEET_CATEGORY_ID
        ? item.catalogItemId === null
        : item.categoryId === categoryId && item.catalogItemId !== null,
    )
  }

  function printCategoryTotal(categoryId: number): number {
    return getItemsForPrintCategory(categoryId).reduce(
      (sum, item) => sum + Number(item.quantity || 0) * Number(item.unitPrice || 0),
      0,
    )
  }

  function toggleAllocationRow(lineId: number): void {
    if (expandedAllocationRows.value.includes(lineId)) {
      expandedAllocationRows.value = expandedAllocationRows.value.filter((id) => id !== lineId)
    } else {
      expandedAllocationRows.value.push(lineId)
    }
  }

  function getAvailableSections(allocations: SectionAllocationDraft[]): DepartmentSectionDto[] {
    const selectedIds = new Set(allocations.map((allocation) => Number(allocation.sectionId)))

    return activeSections.value.filter((section) => !selectedIds.has(section.sectionId))
  }

  function addSectionToDraft(draft: ManualItemDraft, event: Event): void {
    const select = event.target as HTMLSelectElement
    const sectionId = Number(select.value)

    if (!sectionId) return

    if (draft.sectionAllocations.some((allocation) => Number(allocation.sectionId) === sectionId)) {
      select.value = ''
      return
    }

    const section = activeSections.value.find((entry) => entry.sectionId === sectionId)

    if (!section) return

    draft.sectionAllocations.push({
      sectionId: String(section.sectionId),
      sectionName: section.sectionName,
      quantity: 0,
    })

    select.value = ''
  }

  function addDraftSection(categoryId: number, event: Event): void {
    if (isSectionScopedUser.value) return
    addSectionToDraft(getItemDraft(categoryId), event)
  }

  function addCatalogueDraftSection(categoryId: number, event: Event): void {
    if (isSectionScopedUser.value) return
    addSectionToDraft(getCatalogueItemDraft(categoryId), event)
  }

  function getAvailableTeamsForAllocations(
    allocations: readonly TeamAllocationDraft[],
  ): TeamDto[] {
    const selectedTeamIds = new Set(allocations.map((allocation) => allocation.teamId))
    return availableTeams.value.filter((team) => !selectedTeamIds.has(team.teamId))
  }

  function addTeamToDraft(draft: ManualItemDraft, event: Event): void {
    const select = event.target as HTMLSelectElement
    const teamId = Number(select.value)

    if (!teamId || draft.teamAllocations.some((allocation) => allocation.teamId === teamId)) {
      select.value = ''
      return
    }

    if (!availableTeams.value.some((team) => team.teamId === teamId)) return

    draft.teamAllocations.push({ teamId, quantity: 0 })
    select.value = ''
  }

  function addDraftTeamAllocation(categoryId: number, event: Event): void {
    if (!isSectionScopedUser.value) return
    addTeamToDraft(getItemDraft(categoryId), event)
  }

  function addCatalogueDraftTeamAllocation(categoryId: number, event: Event): void {
    if (!isSectionScopedUser.value) return
    addTeamToDraft(getCatalogueItemDraft(categoryId), event)
  }

  function removeDraftTeamAllocation(categoryId: number, teamId: number): void {
    const draft = getItemDraft(categoryId)
    draft.teamAllocations = draft.teamAllocations.filter(
      (allocation) => allocation.teamId !== teamId,
    )
  }

  function removeCatalogueDraftTeamAllocation(categoryId: number, teamId: number): void {
    const draft = getCatalogueItemDraft(categoryId)
    draft.teamAllocations = draft.teamAllocations.filter(
      (allocation) => allocation.teamId !== teamId,
    )
  }

  function removeDraftSection(categoryId: number, sectionId: string): void {
    if (isSectionScopedUser.value) return
    const draft = getItemDraft(categoryId)

    draft.sectionAllocations = draft.sectionAllocations.filter(
      (allocation) => allocation.sectionId !== sectionId,
    )
  }

  function removeCatalogueDraftSection(categoryId: number, sectionId: string): void {
    if (isSectionScopedUser.value) return
    const draft = getCatalogueItemDraft(categoryId)

    draft.sectionAllocations = draft.sectionAllocations.filter(
      (allocation) => allocation.sectionId !== sectionId,
    )
  }

  function draftTotalQuantity(draft: ManualItemDraft): number {
    if (isSectionScopedUser.value) {
      return draft.teamAllocations.reduce(
        (sum, allocation) => sum + Number(allocation.quantity || 0),
        0,
      )
    }

    return draft.sectionAllocations.reduce(
      (sum, allocation) => sum + Number(allocation.quantity || 0),
      0,
    )
  }

  function draftSectionAllocations(draft: ManualItemDraft): SectionAllocationDraft[] {
    const quantity = draftTotalQuantity(draft)
    return draft.sectionAllocations.map((allocation) => ({
      ...allocation,
      quantity: isSectionScopedUser.value ? quantity : Number(allocation.quantity),
    }))
  }

  function validateDraftTeamAllocations(draft: ManualItemDraft): boolean {
    if (!isSectionScopedUser.value) return true

    if (draft.teamAllocations.length === 0) {
      pageError.value = availableTeams.value.length
        ? 'Select at least one team for this item.'
        : 'Create a unit team before adding items to your PPMP.'
      return false
    }

    const teamIds = draft.teamAllocations.map((allocation) => allocation.teamId)
    if (new Set(teamIds).size !== teamIds.length) {
      pageError.value = 'A team cannot be selected more than once for the same item.'
      return false
    }

    if (
      draft.teamAllocations.some(
        (allocation) =>
          !availableTeams.value.some((team) => team.teamId === allocation.teamId),
      )
    ) {
      pageError.value = 'Select teams assigned to your unit.'
      return false
    }

    if (
      draft.teamAllocations.some(
        (allocation) =>
          !Number.isFinite(Number(allocation.quantity)) ||
          Number(allocation.quantity) <= 0 ||
          Math.abs(
            Number(allocation.quantity) * 100 -
              Math.round(Number(allocation.quantity) * 100),
          ) > 0.000001,
      )
    ) {
      pageError.value =
        'Each team quantity must be positive and have no more than two decimal places.'
      return false
    }

    return true
  }

  function addManualItem(category: PlanningYearCategoryDto): void {
    pageError.value = ''

    const draft = getItemDraft(category.categoryId)
    const monthPattern = /^\d{4}-(0[1-9]|1[0-2])$/

    if (!validateDraftTeamAllocations(draft)) return

    if (!draft.generalDescriptionAndObjective.trim()) {
      pageError.value =
        'Please enter the general description and objective of the project to be procured.'
      return
    }

    if (!isPPMPProjectType(draft.projectType)) {
      pageError.value =
        'Please choose a valid project type: Goods, Infrastructure, or Consulting Services.'
      return
    }

    if (draft.preProcurementConference === null) {
      pageError.value = 'Please indicate whether a pre-procurement conference is applicable.'
      return
    }

    if (!draft.unit.trim()) {
      pageError.value = 'Please enter the unit of issue.'
      return
    }

    if (
      String(draft.unitPrice).trim().length === 0 ||
      !Number.isFinite(Number(draft.unitPrice)) ||
      Number(draft.unitPrice) < 0
    ) {
      pageError.value = 'ABC per unit must be a valid non-negative amount.'
      return
    }

    if (
      Math.abs(Number(draft.unitPrice) * 100 - Math.round(Number(draft.unitPrice) * 100)) >
      0.000001
    ) {
      pageError.value = 'ABC per unit must have no more than two decimal places.'
      return
    }

    if (!draft.recommendedModeOfProcurement.trim()) {
      pageError.value = 'Please enter the recommended mode of procurement.'
      return
    }

    if (
      !monthPattern.test(draft.startOfProcurementActivity) ||
      !monthPattern.test(draft.endOfProcurementActivity)
    ) {
      pageError.value = 'Please enter valid start and end months for procurement activity.'
      return
    }

    if (draft.endOfProcurementActivity < draft.startOfProcurementActivity) {
      pageError.value = 'Procurement activity cannot end before it starts.'
      return
    }

    if (!draft.expectedDeliveryImplementationPeriod.trim()) {
      pageError.value = 'Please enter the expected delivery or implementation period.'
      return
    }

    if (!draft.sourceOfFunds.trim()) {
      pageError.value = 'Please enter the source of funds.'
      return
    }

    if ((draft.pendingAttachments?.length ?? 0) === 0 || !draft.attachedSupportingDocuments.trim()) {
      pageError.value =
        'Please attach at least one supporting document file (e.g. Purchase Request, Market Scoping Form).'
      return
    }

    if (!isSectionScopedUser.value && draft.sectionAllocations.length === 0) {
      pageError.value = 'Please select at least one department section for this item.'
      return
    }

    const invalidAllocation =
      !isSectionScopedUser.value &&
      draft.sectionAllocations.some(
        (allocation) =>
          !Number.isFinite(Number(allocation.quantity)) ||
          Number(allocation.quantity) <= 0 ||
          Math.abs(
            Number(allocation.quantity) * 100 -
              Math.round(Number(allocation.quantity) * 100),
          ) > 0.000001,
      )

    if (invalidAllocation) {
      pageError.value =
        'Section quantities must be positive numbers with no more than two decimal places.'
      return
    }

    const quantity = draftTotalQuantity(draft)

    if (quantity <= 0) {
      pageError.value = 'The total requested quantity must be greater than zero.'
      return
    }

    const item: PPMPItem = {
      lineId: nextLineId++,
      catalogItemId: null,
      categoryId: category.categoryId,
      teamId: draft.teamAllocations[0]?.teamId ?? null,
      teamAllocations: draft.teamAllocations.map((allocation) => ({ ...allocation })),

      // Legacy compatibility properties.
      code: '',
      name: draft.generalDescriptionAndObjective.trim(),
      category: category.categoryName,
      itemType: draft.projectType.trim(),
      unit: draft.unit.trim(),
      specifications: '',

      // Official PPMP fields.
      generalDescriptionAndObjective: draft.generalDescriptionAndObjective.trim(),
      projectType: draft.projectType.trim(),
      preProcurementConference: draft.preProcurementConference,
      recommendedModeOfProcurement: draft.recommendedModeOfProcurement.trim(),
      startOfProcurementActivity: draft.startOfProcurementActivity,
      endOfProcurementActivity: draft.endOfProcurementActivity,
      expectedDeliveryImplementationPeriod: draft.expectedDeliveryImplementationPeriod.trim(),
      sourceOfFunds: draft.sourceOfFunds.trim(),
      attachedSupportingDocuments: draft.attachedSupportingDocuments.trim(),
      pendingAttachments: [...draft.pendingAttachments],
      uploadedDocuments: [],
      quantity,
      unitPrice: Number(draft.unitPrice),

      sectionAllocations: draftSectionAllocations(draft),
    }

    addFormItem(item)

    resetItemDraft(category.categoryId)
    errors.value = []
  }

  function startEditingItem(item: PPMPItem): void {
    editingLineId.value = item.lineId
    pageError.value = ''
  }

  function cancelEditingItem(): void {
    editingLineId.value = null
    pageError.value = ''
  }

  async function removeItemUploadedDocument(item: PPMPItem, documentId: number): Promise<void> {
    if (isEditMode.value && route.params.id) {
      await ppmpApiService.deleteDocument(Number(route.params.id), documentId)
    }
    item.uploadedDocuments = (item.uploadedDocuments ?? []).filter(
      (doc) => doc.ppmpDocumentId !== documentId,
    )
  }

  function updateItemField(
    item: PPMPItem,
    field:
      | 'generalDescriptionAndObjective'
      | 'projectType'
      | 'teamId'
      | 'unit'
      | 'unitPrice'
      | 'preProcurementConference',
    value: string | number | boolean | null,
  ): void {
    if (field === 'teamId') {
      item.teamId = value == null ? null : Number(value)
      return
    }

    if (field === 'unitPrice') {
      item.unitPrice = Math.max(0, Number(value) || 0)
      return
    }

    if (field === 'preProcurementConference') {
      item.preProcurementConference = value === true
      return
    }

    if (field === 'generalDescriptionAndObjective') {
      const description = String(value ?? '')
      item.generalDescriptionAndObjective = description

      // Keep the legacy display property synchronized.
      item.name = description
      return
    }

    if (field === 'projectType') {
      const projectType = String(value ?? '')
      item.projectType = projectType

      // Keep the legacy display property synchronized.
      item.itemType = projectType || null
      return
    }

    if (field === 'unit') {
      item.unit = String(value ?? '')
    }
  }

  function updateItemPlanningFields(item: PPMPItem, fields: PPMPPlanningFields): void {
    updateFormItem(item.lineId, fields)
  }

  function addItemSection(item: PPMPItem, event: Event): void {
    if (isSectionScopedUser.value) return

    const select = event.target as HTMLSelectElement
    const sectionId = Number(select.value)

    if (!sectionId) return

    const allocations = item.sectionAllocations ?? []

    if (allocations.some((allocation) => Number(allocation.sectionId) === sectionId)) {
      select.value = ''
      return
    }

    const section = activeSections.value.find((entry) => entry.sectionId === sectionId)

    if (!section) return

    allocations.push({
      sectionId: String(section.sectionId),
      sectionName: section.sectionName,
      quantity: 0,
    })

    item.sectionAllocations = allocations
    updateQuantityFromAllocations(item)

    select.value = ''
  }

  function removeItemSection(item: PPMPItem, sectionId: string): void {
    if (isSectionScopedUser.value) return

    item.sectionAllocations = (item.sectionAllocations ?? []).filter(
      (allocation) => allocation.sectionId !== sectionId,
    )

    updateQuantityFromAllocations(item)
  }

  function getItemTeamAllocations(item: PPMPItem): PPMPItemTeamAllocation[] {
    if (!item.teamAllocations?.length && item.teamId !== null) {
      item.teamAllocations = [{ teamId: item.teamId, quantity: Number(item.quantity) }]
    }

    return item.teamAllocations ?? []
  }

  function addItemTeamAllocation(item: PPMPItem, event: Event): void {
    if (!isSectionScopedUser.value) return

    const select = event.target as HTMLSelectElement
    const teamId = Number(select.value)
    const allocations = getItemTeamAllocations(item)

    if (!teamId || allocations.some((allocation) => allocation.teamId === teamId)) {
      select.value = ''
      return
    }

    if (!availableTeams.value.some((team) => team.teamId === teamId)) return

    allocations.push({ teamId, quantity: 0 })
    item.teamAllocations = allocations
    item.teamId = allocations[0]?.teamId ?? null
    select.value = ''
  }

  function removeItemTeamAllocation(item: PPMPItem, teamId: number): void {
    if (!isSectionScopedUser.value) return

    item.teamAllocations = getItemTeamAllocations(item).filter(
      (allocation) => allocation.teamId !== teamId,
    )
    item.teamId = item.teamAllocations[0]?.teamId ?? null
    updateQuantityFromAllocations(item)
  }

  function updateQuantityFromAllocations(item: PPMPItem): void {
    const total = isSectionScopedUser.value
      ? getItemTeamAllocations(item).reduce(
          (sum, allocation) => sum + Number(allocation.quantity || 0),
          0,
        )
      : item.sectionAllocations?.reduce(
          (sum, allocation) => sum + Number(allocation.quantity || 0),
          0,
        ) ?? 0

    item.quantity = total

    if (isSectionScopedUser.value && item.sectionAllocations?.length) {
      item.sectionAllocations = item.sectionAllocations.map((allocation) => ({
        ...allocation,
        quantity: total,
      }))
    }
  }

  function allocationTotal(item: PPMPItem): number {
    return (item.sectionAllocations ?? []).reduce(
      (sum, allocation) => sum + Number(allocation.quantity || 0),
      0,
    )
  }

  function isAllocationBalanced(item: PPMPItem): boolean {
    return Math.abs(allocationTotal(item) - Number(item.quantity || 0)) < 0.000001
  }

  function removeItem(lineId: number): void {
    form.value.items = form.value.items.filter((item) => item.lineId !== lineId)

    expandedAllocationRows.value = expandedAllocationRows.value.filter((id) => id !== lineId)

    if (editingLineId.value === lineId) {
      editingLineId.value = null
    }

    errors.value = []
    pageError.value = ''
  }

  function validateItems(): boolean {
    if (selectedItems.value.length === 0) {
      pageError.value = 'Please add at least one item with a quantity greater than zero.'
      return false
    }

    for (let index = 0; index < selectedItems.value.length; index++) {
      const item = selectedItems.value[index]!

      const description = item.generalDescriptionAndObjective ?? item.name

      const projectType = item.projectType ?? item.itemType ?? ''

      if (!description.trim()) {
        pageError.value = `Item ${index + 1}: General description and objective are required.`
        return false
      }

      if (!isPPMPProjectType(projectType.trim())) {
        pageError.value =
          `Item ${index + 1}: Type of project must be Goods, Infrastructure, or Consulting Services.`
        return false
      }

      if (item.preProcurementConference === null || item.preProcurementConference === undefined) {
        pageError.value = `Item ${index + 1}: Please indicate Yes or No for the pre-procurement conference.`
        return false
      }

      if (!item.unit.trim()) {
        pageError.value = `Item ${index + 1}: Unit of issue is required.`
        return false
      }

      if (!Number.isFinite(Number(item.quantity)) || Number(item.quantity) <= 0) {
        pageError.value = `Item ${index + 1}: Total quantity must be greater than zero.`
        return false
      }

      if (!Number.isFinite(Number(item.unitPrice)) || Number(item.unitPrice) < 0) {
        pageError.value = `Item ${index + 1}: ABC per unit must be a valid non-negative amount.`
        return false
      }

      if (
        Math.abs(Number(item.unitPrice) * 100 - Math.round(Number(item.unitPrice) * 100)) >
        0.000001
      ) {
        pageError.value = `Item ${index + 1}: ABC per unit must have no more than two decimal places.`
        return false
      }

      if (
        item.catalogItemId === null &&
        (item.pendingAttachments?.length ?? 0) + (item.uploadedDocuments?.length ?? 0) === 0
      ) {
        pageError.value =
          `Item ${index + 1}: Please attach at least one supporting document file for Additional Sheet items (e.g. Purchase Request, Market Scoping Form).`
        return false
      }
    }

    return true
  }

  function validateSubmissionFields(): boolean {
    const monthPattern = /^\d{4}-(0[1-9]|1[0-2])$/

    for (let index = 0; index < selectedItems.value.length; index++) {
      const item = selectedItems.value[index]!

      if (!item.recommendedModeOfProcurement.trim()) {
        pageError.value = `Item ${index + 1}: Recommended mode of procurement is required.`
        return false
      }

      if (!monthPattern.test(item.startOfProcurementActivity)) {
        pageError.value = `Item ${index + 1}: Enter a valid start month for procurement activity.`
        return false
      }

      if (!monthPattern.test(item.endOfProcurementActivity)) {
        pageError.value = `Item ${index + 1}: Enter a valid end month for procurement activity.`
        return false
      }

      if (item.endOfProcurementActivity < item.startOfProcurementActivity) {
        pageError.value = `Item ${index + 1}: Procurement activity cannot end before it starts.`
        return false
      }

      if (!item.expectedDeliveryImplementationPeriod.trim()) {
        pageError.value = `Item ${index + 1}: Expected delivery or implementation period is required.`
        return false
      }

      if (!item.sourceOfFunds.trim()) {
        pageError.value = `Item ${index + 1}: Source of funds is required.`
        return false
      }
    }

    return true
  }

  function validateAllocations(): boolean {
    for (let index = 0; index < selectedItems.value.length; index++) {
      const item = selectedItems.value[index]!
      const allocations = item.sectionAllocations ?? []

      if (isSectionScopedUser.value) {
        const teamAllocations = getItemTeamAllocations(item)

        if (teamAllocations.length === 0) {
          pageError.value = `Item ${index + 1}: Select at least one team.`
          return false
        }

        const teamIds = teamAllocations.map((allocation) => allocation.teamId)
        if (new Set(teamIds).size !== teamIds.length) {
          pageError.value = `Item ${index + 1}: A team cannot be selected more than once.`
          return false
        }

        const invalidTeamAllocation = teamAllocations.some(
          (allocation) =>
            !availableTeams.value.some((team) => team.teamId === allocation.teamId) ||
            !Number.isFinite(Number(allocation.quantity)) ||
            Number(allocation.quantity) <= 0 ||
            Math.abs(
              Number(allocation.quantity) * 100 -
                Math.round(Number(allocation.quantity) * 100),
            ) > 0.000001,
        )

        if (invalidTeamAllocation) {
          pageError.value =
            `Item ${index + 1}: Each team must be assigned once with a positive quantity ` +
            'having no more than two decimal places.'
          return false
        }

        const teamQuantity = teamAllocations.reduce(
          (sum, allocation) => sum + Number(allocation.quantity),
          0,
        )
        if (Math.abs(teamQuantity - Number(item.quantity)) > 0.000001) {
          pageError.value = `Item ${index + 1}: The total quantity must equal the sum of its team quantities.`
          return false
        }
      }

      if (allocations.length === 0) {
        pageError.value = `Item ${index + 1}: Select at least one department section.`
        return false
      }

      const sectionIds = allocations.map((allocation) => Number(allocation.sectionId))

      if (new Set(sectionIds).size !== sectionIds.length) {
        pageError.value = `Item ${index + 1}: A department section cannot be selected more than once.`
        return false
      }

      const invalidAllocation = allocations.some(
        (allocation) =>
          !Number.isFinite(Number(allocation.quantity)) ||
          Number(allocation.quantity) <= 0 ||
          Math.abs(Number(allocation.quantity) * 100 -
            Math.round(Number(allocation.quantity) * 100)) > 0.000001,
      )

      if (invalidAllocation) {
        pageError.value = `Item ${index + 1}: Section quantities must be positive numbers with no more than two decimal places.`
        return false
      }

      const hasPositiveAllocation = allocations.some(
        (allocation) => Number(allocation.quantity) > 0,
      )

      if (!hasPositiveAllocation) {
        pageError.value = `Item ${index + 1}: Allocate a positive quantity to at least one section.`
        return false
      }

      const allocated = allocationTotal(item)

      if (Math.abs(allocated - Number(item.quantity)) > 0.000001) {
        pageError.value = `Item ${index + 1}: The total quantity must equal the sum of its section quantities.`
        return false
      }
    }

    return true
  }

  async function loadPreferredCategories(planningYearId: number): Promise<void> {
    preferredCategories.value = []
    hasLoadedPreferences.value = false
    activeCategoryId.value = null
    pageError.value = ''
    isLoadingCategories.value = true

    try {
      const preferences = await userCategoryPreferenceApiService.getPreferences(planningYearId)

      const preferredCategoryIds = new Set(
        preferences.map((preference) => preference.planningYearCategoryId),
      )

      preferredCategories.value =
        preferences.length === 0
          ? planningYearCategories.value
          : planningYearCategories.value.filter((category) =>
              preferredCategoryIds.has(category.planningYearCategoryId),
            )

      hasLoadedPreferences.value = true

      const firstCategory = preferredCategories.value[0]

      if (firstCategory) {
        activeCategoryId.value = firstCategory.categoryId
        const planningYear = planningYears.value.find(
          (year) => year.planningYearId === planningYearId,
        )
        if (planningYear) {
          await loadCatalogueItems(planningYear.planningYearId, firstCategory.categoryId)
        }
      }
    } catch (error) {
      pageError.value =
        error instanceof Error ? error.message : 'Unable to load your preferred categories.'
    } finally {
      isLoadingCategories.value = false
    }
  }

  onMounted(async () => {
    await loadInitialData()

    if (masterDataError.value) return

    const departmentId = authStore.user?.departmentId

    if (!departmentId) {
      pageError.value =
        'Your account does not have an assigned department. Please contact the System Administrator.'
      return
    }

    const department = departments.value.find((entry) => entry.departmentId === departmentId)

    if (!department) {
      pageError.value = 'Your assigned department could not be found or is inactive.'
      return
    }

    form.value.department = department.departmentName

    await loadSections(departmentId)

    if (masterDataError.value) return

    if (activeSections.value.length === 0) {
      pageError.value = 'No active sections are configured for your department.'
      return
    }

    if (isSectionScopedUser.value) {
      if (!activeSections.value.some((section) => section.sectionId === authStore.user?.sectionId)) {
        pageError.value = 'Your assigned sub-unit is not active or could not be found.'
        return
      }

      await loadAvailableTeams()
    }

    const editDraftId = isEditMode.value ? Number(route.params.id) : 0
    const sourcePpmpId = editDraftId > 0 ? editDraftId : Number(route.query.fromPpmpId)
    let sourcePpmp = null
    if (Number.isInteger(sourcePpmpId) && sourcePpmpId > 0) {
      try {
        sourcePpmp = await ppmpApiService.getById(sourcePpmpId)
        if (isEditMode.value && sourcePpmp.status !== 'Draft') {
          pageError.value = 'Only Draft PPMPs can be edited here.'
          return
        }
      } catch (error) {
        pageError.value =
          error instanceof Error
            ? error.message
            : 'Unable to load the selected PPMP record.'
        if (isEditMode.value) return
      }
    }

    const initialPlanningYear =
      (sourcePpmp
        ? planningYears.value.find((year) => year.planningYearId === sourcePpmp.planningYearId)
        : undefined) ?? planningYears.value[0]

    if (!initialPlanningYear) {
      pageError.value = 'There are no open planning years available.'
      return
    }

    selectedPlanningYearId.value = initialPlanningYear.planningYearId

    form.value.planningYear = initialPlanningYear.year

    await loadCategories(initialPlanningYear.planningYearId)

    if (masterDataError.value) return

    await loadPreferredCategories(initialPlanningYear.planningYearId)

    if (sourcePpmp) {
      applySourcePPMP(sourcePpmp, initialPlanningYear.planningYearId, isEditMode.value)
    }
  })

  function applySourcePPMP(
    source: Awaited<ReturnType<typeof ppmpApiService.getById>>,
    targetPlanningYearId: number,
    preserveDraftMetadata = false,
  ): void {
    if (preserveDraftMetadata) {
      editingDraftReference.value = source.ppmpReference
      carriedFromReference.value = null
      planType.value = source.planType
      submissionType.value = source.ppmpType
      isAddendum.value = source.isAddendum ?? false
    } else {
      carriedFromReference.value = source.ppmpReference
      planType.value = 'Final'
      submissionType.value = 'Supplemental'
      isAddendum.value = false
    }

    const fallbackSection = isSectionScopedUser.value
      ? activeSections.value.find((section) => section.sectionId === authStore.user?.sectionId) ??
        activeSections.value[0]
      : activeSections.value[0]

    const validCategoryIds = new Set(planningYearCategories.value.map((cat) => cat.categoryId))

    for (const item of source.items) {
      if (!validCategoryIds.has(item.categoryId)) continue

      const sectionAllocations =
        item.sectionAllocations.length > 0
          ? item.sectionAllocations.map((allocation) => ({
              sectionId: String(allocation.sectionId),
              sectionName: allocation.sectionName,
              quantity: Number(allocation.quantity),
            }))
          : fallbackSection
            ? [
                {
                  sectionId: String(fallbackSection.sectionId),
                  sectionName: fallbackSection.sectionName,
                  quantity: Number(item.quantity),
                },
              ]
            : []

      const teamAllocations = (item.teamAllocations ?? []).map((allocation) => ({
        teamId: allocation.teamId,
        quantity: Number(allocation.quantity),
      }))

      const description = (item.generalDescriptionAndObjective || item.itemDescription || '').trim()
      const projectType = normalizePPMPProjectType(item.projectType || item.itemType)

      addFormItem({
        lineId: nextLineId++,
        catalogItemId: item.itemId,
        categoryId: item.categoryId,
        teamId: teamAllocations[0]?.teamId ?? item.teamId ?? null,
        teamAllocations,
        code: item.itemCode,
        name: description,
        category: item.categoryName,
        itemType: projectType,
        unit: item.unit,
        specifications: item.specifications ?? '',
        generalDescriptionAndObjective: description,
        projectType,
        preProcurementConference: item.preProcurementConference,
        recommendedModeOfProcurement: item.recommendedModeOfProcurement,
        startOfProcurementActivity: item.startOfProcurementActivity,
        endOfProcurementActivity: item.endOfProcurementActivity,
        expectedDeliveryImplementationPeriod: item.expectedDeliveryImplementationPeriod,
        sourceOfFunds: item.sourceOfFunds,
        attachedSupportingDocuments: item.attachedSupportingDocuments,
        pendingAttachments: [],
        uploadedDocuments: (source.documents ?? []).filter(
          (doc) => doc.ppmpItemId === item.ppmpItemId,
        ),
        quantity: Number(item.quantity),
        unitPrice: Number(item.unitPrice),
        sectionAllocations,
      })
    }

    const firstPopulatedCategory = selectedItems.value[0]?.categoryId
    if (
      firstPopulatedCategory &&
      preferredCategories.value.some((cat) => cat.categoryId === firstPopulatedCategory)
    ) {
      activeCategoryId.value = firstPopulatedCategory
      void loadCatalogueItems(targetPlanningYearId, firstPopulatedCategory)
    }
  }

  async function onPlanningYearChange(): Promise<void> {
    const planningYear = planningYears.value.find(
      (year) => year.planningYearId === selectedPlanningYearId.value,
    )

    if (!planningYear) return

    pageError.value = ''
    errors.value = []
    carriedFromReference.value = null
    form.value.planningYear = planningYear.year
    form.value.items = []
    itemDrafts.value = {}
    catalogueItems.value = []
    catalogueItemDrafts.value = {}
    catalogueSearch.value = ''
    expandedAllocationRows.value = []
    editingLineId.value = null

    await loadCategories(planningYear.planningYearId)

    if (masterDataError.value) return

    await loadPreferredCategories(planningYear.planningYearId)
  }

  function buildCreateRequest(): CreatePPMPRequest {
    const departmentId = authStore.user?.departmentId
    const planningYearId = selectedPlanningYearId.value

    if (!departmentId || !planningYearId) {
      throw new Error('Your department or planning year is not available.')
    }

    return {
      departmentId,
      planningYearId,
      ppmpType: submissionType.value,
      planType: planType.value,
      isAddendum: submissionType.value === 'Supplemental' && isAddendum.value,
      items: selectedItems.value.map((item) => {
        const quantity = allocationTotal(item)

        const description = item.generalDescriptionAndObjective ?? item.name

        const projectType = normalizePPMPProjectType(item.projectType ?? item.itemType)

        return {
          itemId: item.catalogItemId,
          categoryId: item.categoryId,
          teamId: item.teamId,
          teamAllocations: getItemTeamAllocations(item).map((allocation) => ({
            teamId: allocation.teamId,
            quantity: Number(allocation.quantity),
          })),

          // Legacy backend compatibility fields.
          // The End-User form does not display these separately.
          itemCode: item.code,
          itemDescription: description.trim(),
          itemType: item.itemType,
          unit: item.unit.trim(),
          specifications: item.specifications || null,

          // Official PPMP fields.
          generalDescriptionAndObjective: description.trim(),
          projectType: projectType.trim(),
          preProcurementConference: item.preProcurementConference === true,
          recommendedModeOfProcurement: item.recommendedModeOfProcurement.trim(),
          startOfProcurementActivity: item.startOfProcurementActivity,
          endOfProcurementActivity: item.endOfProcurementActivity,
          expectedDeliveryImplementationPeriod:
            item.expectedDeliveryImplementationPeriod.trim(),
          sourceOfFunds: item.sourceOfFunds.trim(),
          attachedSupportingDocuments: item.attachedSupportingDocuments.trim(),

          quantity,
          unitPrice: Number(item.unitPrice),

          sectionAllocations: (item.sectionAllocations ?? [])
            .filter((allocation) => Number(allocation.quantity) > 0)
            .map((allocation) => ({
              sectionId: Number(allocation.sectionId),
              quantity: Number(allocation.quantity),
            })),
        }
      }),
    }
  }

  async function savePPMP(shouldSubmit = false, confirmed = false): Promise<void> {
    errors.value = []
    pageError.value = ''

    if (!selectedPlanningYearId.value) {
      pageError.value = 'Please select a planning year.'
      return
    }

    if (!validateItems()) return
    if (!validateAllocations()) return
    if (shouldSubmit && !validateSubmissionFields()) return

    if (shouldSubmit && !confirmed) {
      showSubmitConfirmModal.value = true
      return
    }

    showSubmitConfirmModal.value = false
    isSaving.value = true
    let targetPPMPId: number | null = isEditMode.value ? Number(route.params.id) : null

    try {
      const request = buildCreateRequest()
      let savedPPMP: PPMPDetailApi
      if (isEditMode.value && targetPPMPId) {
        savedPPMP = await ppmpApiService.updateDraft(targetPPMPId, {
          reason: 'Draft updated',
          items: request.items.map((item) => ({
            ppmpItemId: null,
            ...item,
          })),
        })
      } else {
        savedPPMP = await ppmpApiService.create(request)
        targetPPMPId = savedPPMP.ppmpId
      }

      if (targetPPMPId) {
        for (let index = 0; index < selectedItems.value.length; index++) {
          const item = selectedItems.value[index]
          const pending = item?.pendingAttachments ?? []
          if (pending.length === 0) continue

          const savedItemId = savedPPMP.items[index]?.ppmpItemId ?? null
          for (const attachment of pending) {
            await ppmpApiService.uploadDocument(targetPPMPId, {
              file: attachment.file,
              documentType: attachment.documentType,
              ppmpItemId: savedItemId,
            })
          }
          if (item) {
            item.pendingAttachments = []
          }
        }
      }

      if (shouldSubmit && targetPPMPId) {
        await ppmpApiService.submit(targetPPMPId)
      }

      if (targetPPMPId) {
        await router.push({
          name: 'ppmp-details',
          params: { id: targetPPMPId },
          query: { saved: shouldSubmit ? 'submitted' : 'draft' },
        })
      } else {
        await navigateToPPMPList()
      }
    } catch (error) {
      if (targetPPMPId !== null && shouldSubmit && !isEditMode.value) {
        pageError.value = `The PPMP was created as a Draft (ID: ${targetPPMPId}), but submission failed.`
      } else {
        pageError.value = error instanceof Error ? error.message : 'Unable to save the PPMP.'
      }
    } finally {
      isSaving.value = false
    }
  }

  function confirmSubmitPPMP(): void {
    void savePPMP(true, true)
  }

  function cancelSubmitConfirm(): void {
    showSubmitConfirmModal.value = false
  }

  function formatCurrency(amount: number): string {
    return new Intl.NumberFormat('en-PH', {
      style: 'currency',
      currency: 'PHP',
      minimumFractionDigits: 2,
    }).format(Number(amount) || 0)
  }

  function getDescription(item: PPMPItem): string {
    return item.generalDescriptionAndObjective ?? item.name
  }

  function getProjectType(item: PPMPItem): string {
    return normalizePPMPProjectType(item.projectType ?? item.itemType)
  }

  return {
    activeCategories,
    activeCategory,
    activeCategoryId,
    availableTeams,
    addCatalogueDraftSection,
    addCatalogueDraftTeamAllocation,
    addCatalogueItem,
    quickAddCatalogueItems,
    previousPPMPs,
    isLoadingPreviousPPMPs,
    isCloningPPMP,
    cloneSummary,
    loadPreviousPPMPs,
    cloneFromPreviousPPMP,
    addDraftSection,
    addDraftTeamAllocation,
    addItemSection,
    addItemTeamAllocation,
    addManualItem,
    allocationTotal,
    cancelEditingItem,
    catalogueItems,
    catalogueItemsCategoryId,
    catalogueSearch,
    categoryTotal,
    currentEndUserUnit,
    departments,
    draftTotalQuantity,
    editingLineId,
    errorMessage,
    estimatedBudget,
    expandedAllocationRows,
    filteredCatalogueItems,
    form,
    formatCurrency,
    getAvailableSections,
    getAvailableTeamsForAllocations,
    getCatalogueItemDraft,
    getDescription,
    getItemDraft,
    getItemTeamAllocations,
    getItemEntryLabel,
    getItemsForCategory,
    getItemsForPrintCategory,
    getProjectType,
    hasLoadedPreferences,
    isAllocationBalanced,
    isLoading,
    isEditMode,
    editingDraftReference,
    showSubmitConfirmModal,
    confirmSubmitPPMP,
    cancelSubmitConfirm,
    isLoadingCatalogueItems,
    loadAvailableTeams,
    isLoadingCategories,
    isSaving,
    isSectionScopedUser,
    itemEntryMode,
    printCategories,
    printCategoryTotal,
    onPlanningYearChange,
    planningYearCategories,
    planningYears,
    preferredCategories,
    removeCatalogueDraftSection,
    removeCatalogueDraftTeamAllocation,
    removeDraftSection,
    removeDraftTeamAllocation,
    removeItem,
    removeItemSection,
    removeItemTeamAllocation,
    removeItemUploadedDocument,
    currentUserName,
    currentUserPosition,
    navigateToPPMPList,
    savePPMP,
    sections,
    selectCatalogueItem,
    selectCategoryTab,
    setItemEntryMode,
    selectedItems,
    selectedItemsInCategory,
    selectedPlanningYearId,
    submissionType,
    planType,
    isAddendum,
    carriedFromReference,
    startEditingItem,
    toggleAllocationRow,
    updateItemField,
    updateItemPlanningFields,
    updateQuantityFromAllocations,
  }
}
