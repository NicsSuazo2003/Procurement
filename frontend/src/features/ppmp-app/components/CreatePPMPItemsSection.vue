<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { Plus, Search, Settings, ShoppingCart, X } from '@lucide/vue'
import { RouterLink } from 'vue-router'
import CreatePPMPCatalogueEntryForm from './CreatePPMPCatalogueEntryForm.vue'
import CreatePPMPManualEntryForm from './CreatePPMPManualEntryForm.vue'
import CreatePPMPQuickCartForm from './CreatePPMPQuickCartForm.vue'
import CreatePPMPItemList from './CreatePPMPItemList.vue'

import type { CreatePPMPViewModel } from '../viewmodels/useCreatePPMPViewModel'

type ItemsViewModel = Pick<
  CreatePPMPViewModel,
  | 'activeCategories'
  | 'activeCategory'
  | 'activeCategoryId'
  | 'addDraftSection'
  | 'addDraftTeamAllocation'
  | 'addItemSection'
  | 'addItemTeamAllocation'
  | 'addManualItem'
  | 'allocationTotal'
  | 'cancelEditingItem'
  | 'categoryTotal'
  | 'addCatalogueDraftSection'
  | 'addCatalogueItem'
  | 'quickAddCatalogueItems'
  | 'availableTeams'
  | 'catalogueItems'
  | 'catalogueItemsCategoryId'
  | 'catalogueSearch'
  | 'draftTotalQuantity'
  | 'editingLineId'
  | 'expandedAllocationRows'
  | 'formatCurrency'
  | 'getAvailableSections'
  | 'getAvailableTeamsForAllocations'
  | 'getDescription'
  | 'getItemDraft'
  | 'getItemTeamAllocations'
  | 'getItemEntryLabel'
  | 'getItemsForCategory'
  | 'getCatalogueItemDraft'
  | 'getProjectType'
  | 'filteredCatalogueItems'
  | 'isLoadingCatalogueItems'
  | 'isAllocationBalanced'
  | 'isSaving'
  | 'isSectionScopedUser'
  | 'loadAvailableTeams'
  | 'removeDraftSection'
  | 'removeDraftTeamAllocation'
  | 'removeItem'
  | 'removeItemSection'
  | 'removeItemTeamAllocation'
  | 'removeItemUploadedDocument'
  | 'selectCategoryTab'
  | 'selectedItemsInCategory'
  | 'itemEntryMode'
  | 'removeCatalogueDraftSection'
  | 'addCatalogueDraftTeamAllocation'
  | 'removeCatalogueDraftTeamAllocation'
  | 'selectCatalogueItem'
  | 'setItemEntryMode'
  | 'startEditingItem'
  | 'toggleAllocationRow'
  | 'updateItemField'
  | 'updateItemPlanningFields'
  | 'updateQuantityFromAllocations'
>

const props = defineProps<{ viewModel: ItemsViewModel }>()
const {
  activeCategories,
  activeCategory,
  activeCategoryId,
  categoryTotal,
  catalogueItemsCategoryId,
  itemEntryMode,
  formatCurrency,
  getItemsForCategory,
  selectCategoryTab,
  setItemEntryMode,
  selectedItemsInCategory,
  isSaving,
} = props.viewModel

const isAddModalOpen = ref(false)
const modalTab = ref<'quick-cart' | 'catalogue' | 'manual'>('quick-cart')
const categorySearch = ref('')
const categoryFilterMode = ref<'all' | 'with-items'>('all')

const categoriesWithItemsCount = computed(() =>
  activeCategories.value.filter(
    (category) => getItemsForCategory(category.categoryId).length > 0,
  ).length,
)

const filteredCategoryTabs = computed(() => {
  const q = categorySearch.value.trim().toLowerCase()
  return activeCategories.value.filter((category) => {
    const matchesSearch =
      !q ||
      category.categoryName.toLowerCase().includes(q) ||
      (category.categoryCode?.toLowerCase().includes(q) ?? false)
    const matchesMode =
      categoryFilterMode.value === 'all' ||
      getItemsForCategory(category.categoryId).length > 0
    return matchesSearch && matchesMode
  })
})

function openAddModal(mode: 'quick-cart' | 'catalogue' | 'manual' = 'quick-cart'): void {
  modalTab.value = mode
  setItemEntryMode(mode === 'manual' ? 'manual' : 'catalogue')
  isAddModalOpen.value = true

  if (
    mode !== 'manual' &&
    activeCategory.value &&
    !props.viewModel.isLoadingCatalogueItems.value &&
    catalogueItemsCategoryId.value !== activeCategory.value.categoryId
  ) {
    void selectCategoryTab(activeCategory.value.categoryId)
  }
}

function switchModalTab(tab: 'quick-cart' | 'catalogue' | 'manual'): void {
  modalTab.value = tab
  setItemEntryMode(tab === 'manual' ? 'manual' : 'catalogue')
}

function closeAddModal(): void {
  isAddModalOpen.value = false
}

watch(
  () =>
    activeCategory.value
      ? getItemsForCategory(activeCategory.value.categoryId).length
      : 0,
  (newCount, oldCount) => {
    if (isAddModalOpen.value && newCount > oldCount) {
      isAddModalOpen.value = false
    }
  },
)
</script>

<template>
  <!-- 2-COLUMN SPLIT WORKSPACE: SEARCHABLE CATEGORIES (LEFT) + ITEMS (RIGHT) -->
  <div
    v-if="activeCategories.length > 0"
    class="print:hidden grid grid-cols-1 items-start gap-5 lg:grid-cols-[300px_minmax(0,1fr)]"
  >
    <!-- LEFT PANEL: COMPACT SEARCHABLE CATEGORY LIST -->
    <aside class="drmc-card flex flex-col overflow-hidden lg:sticky lg:top-20">
      <div class="space-y-2.5 border-b border-slate-200/80 bg-slate-50/70 p-3.5">
        <div class="flex items-center justify-between gap-2">
          <span class="text-xs font-bold uppercase tracking-wider text-slate-600">
            Categories ({{ activeCategories.length }})
          </span>
          <RouterLink
            to="/ppmp/preferences"
            class="inline-flex items-center gap-1 text-[11px] font-semibold text-brand-700 hover:text-brand-900"
            title="Choose which categories your unit frequently uses"
          >
            <Settings :size="12" />
            Customize
          </RouterLink>
        </div>

        <!-- Search Category -->
        <div class="relative">
          <Search :size="14" class="pointer-events-none absolute top-1/2 left-3 -translate-y-1/2 text-slate-400" />
          <input
            v-model="categorySearch"
            type="text"
            placeholder="Search category..."
            class="drmc-input bg-white py-1.5 pr-7 pl-8 text-xs"
          />
          <button
            v-if="categorySearch"
            type="button"
            class="absolute top-1/2 right-2 -translate-y-1/2 text-slate-400 hover:text-slate-600"
            @click="categorySearch = ''"
          >
            <X :size="13" />
          </button>
        </div>

        <!-- Filter Tabs: All / With Items -->
        <div class="grid grid-cols-2 gap-1 rounded-lg bg-slate-200/70 p-0.5 text-[11px] font-semibold">
          <button
            type="button"
            class="rounded-md py-1 transition"
            :class="categoryFilterMode === 'all' ? 'bg-white text-slate-900 shadow-2xs' : 'text-slate-600 hover:text-slate-900'"
            @click="categoryFilterMode = 'all'"
          >
            All ({{ activeCategories.length }})
          </button>
          <button
            type="button"
            class="rounded-md py-1 transition"
            :class="categoryFilterMode === 'with-items' ? 'bg-white text-brand-700 shadow-2xs' : 'text-slate-600 hover:text-slate-900'"
            @click="categoryFilterMode = 'with-items'"
          >
            With Items ({{ categoriesWithItemsCount }})
          </button>
        </div>
      </div>

      <!-- Scrollable Category Rows -->
      <div class="max-h-[460px] divide-y divide-slate-100 overflow-y-auto p-2">
        <p
          v-if="filteredCategoryTabs.length === 0"
          class="px-3 py-6 text-center text-xs text-slate-500"
        >
          {{ categoryFilterMode === 'with-items' ? 'No categories have items added yet.' : 'No matching categories.' }}
        </p>

        <button
          v-for="category in filteredCategoryTabs"
          :key="category.categoryId"
          type="button"
          class="flex w-full items-center justify-between gap-2 rounded-xl px-3 py-2.5 text-left text-xs font-semibold transition-all"
          :class="
            activeCategoryId === category.categoryId
              ? 'bg-brand-700 text-white shadow-xs'
              : 'text-slate-700 hover:bg-slate-100'
          "
          @click="selectCategoryTab(category.categoryId)"
        >
          <span class="truncate">{{ category.categoryName }}</span>
          <span
            class="shrink-0 rounded-full px-2 py-0.5 text-[11px] font-bold tabular-nums"
            :class="
              activeCategoryId === category.categoryId
                ? 'bg-white/20 text-white'
                : getItemsForCategory(category.categoryId).length > 0
                  ? 'bg-emerald-100 text-emerald-800'
                  : 'bg-slate-100 text-slate-400'
            "
          >
            {{ selectedItemsInCategory(category.categoryId) }}
          </span>
        </button>
      </div>
    </aside>

    <!-- RIGHT PANEL: CATEGORY ADDED ITEMS WORKSPACE -->
    <section
      v-if="activeCategory"
      class="drmc-card min-w-0 overflow-hidden"
    >
      <div
        class="flex flex-col gap-3 border-b border-slate-200/80 bg-slate-50/70 px-6 py-5 sm:flex-row sm:items-center sm:justify-between"
      >
        <div class="min-w-0">
          <h3 class="text-lg font-bold tracking-tight text-slate-900 sm:text-xl">
            {{ activeCategory.categoryName }}
          </h3>
          <p class="mt-1 text-sm text-slate-500 tabular-nums">
            {{ getItemsForCategory(activeCategory.categoryId).length }} item(s) added ·
            <span class="font-semibold text-brand-700">
              {{ selectedItemsInCategory(activeCategory.categoryId) }} with quantity
            </span>
          </p>
        </div>
        <button
          v-if="getItemsForCategory(activeCategory.categoryId).length > 0"
          type="button"
          class="drmc-btn-primary shrink-0 px-4 py-2.5 text-sm"
          :disabled="isSaving"
          @click="openAddModal('quick-cart')"
        >
          <Plus :size="16" />
          Add Items
        </button>
      </div>

      <CreatePPMPItemList
        :view-model="props.viewModel"
        :active-category="activeCategory"
        @open-add-modal="openAddModal('quick-cart')"
      />

      <!-- CATEGORY TOTAL -->
      <div class="flex flex-wrap items-center justify-between gap-2 border-t border-slate-200/80 bg-slate-50/90 px-6 py-4">
        <span class="text-sm font-bold uppercase tracking-wider text-slate-600">
          Category Total
        </span>
        <span class="text-xl font-extrabold text-brand-700 tabular-nums">
          {{ formatCurrency(categoryTotal(activeCategory.categoryId)) }}
        </span>
      </div>
    </section>
  </div>

  <!-- ADD ITEM MODAL -->
  <Teleport to="body">
    <div
      v-if="isAddModalOpen && activeCategory"
      class="print:hidden fixed inset-0 z-50 flex items-center justify-center overflow-y-auto bg-slate-900/55 p-4 backdrop-blur-2xs"
      @click.self="closeAddModal"
    >
      <div
        role="dialog"
        aria-modal="true"
        :aria-label="`Add item to ${activeCategory.categoryName}`"
        class="my-auto flex max-h-[92vh] w-full max-w-5xl flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-2xl"
      >
        <!-- MODAL HEADER -->
        <div class="flex items-start justify-between gap-4 border-b border-slate-200/80 bg-slate-50/80 px-6 py-5 sm:px-7">
          <div>
            <span class="inline-flex items-center rounded-full bg-brand-50 px-3 py-1 text-xs font-bold uppercase tracking-wider text-brand-700 ring-1 ring-inset ring-brand-600/20">
              {{ activeCategory.categoryName }}
            </span>
            <h4 class="mt-2 text-xl font-bold tracking-tight text-slate-900">
              Add Procurement Item
            </h4>
            <p class="mt-1 text-sm text-slate-500">
              Select from Procurement's default catalogue items or encode an unlisted item on the Additional Sheet.
            </p>
          </div>

          <button
            type="button"
            class="rounded-xl p-2 text-slate-400 transition hover:bg-slate-200/70 hover:text-slate-700"
            title="Close modal"
            @click="closeAddModal"
          >
            <X :size="22" />
          </button>
        </div>

        <!-- MODE SWITCHER -->
        <div class="flex flex-wrap gap-2.5 border-b border-slate-200/80 bg-white px-6 py-3.5 sm:px-7">
          <button
            type="button"
            class="inline-flex items-center gap-1.5 rounded-xl px-4 py-2.5 text-sm font-semibold transition"
            :class="
              modalTab === 'quick-cart'
                ? 'bg-brand-700 text-white shadow-2xs'
                : 'bg-slate-100 text-slate-700 hover:bg-slate-200/80'
            "
            @click="switchModalTab('quick-cart')"
          >
            <ShoppingCart :size="15" />
            Quick-Add Cart (Multiple)
          </button>
          <button
            type="button"
            class="rounded-xl px-4 py-2.5 text-sm font-semibold transition"
            :class="
              modalTab === 'catalogue'
                ? 'bg-brand-700 text-white shadow-2xs'
                : 'bg-slate-100 text-slate-700 hover:bg-slate-200/80'
            "
            @click="switchModalTab('catalogue')"
          >
            Single Item (Detailed / Split)
          </button>
          <button
            type="button"
            class="rounded-xl px-4 py-2.5 text-sm font-semibold transition"
            :class="
              modalTab === 'manual'
                ? 'bg-brand-700 text-white shadow-2xs'
                : 'bg-slate-100 text-slate-700 hover:bg-slate-200/80'
            "
            @click="switchModalTab('manual')"
          >
            Additional Sheet (Unlisted)
          </button>
        </div>

        <!-- SCROLLABLE FORM BODY -->
        <div class="overflow-y-auto p-1">
          <CreatePPMPQuickCartForm
            v-if="modalTab === 'quick-cart'"
            :view-model="props.viewModel"
            :active-category="activeCategory"
            @added="closeAddModal"
          />
          <CreatePPMPCatalogueEntryForm
            v-else-if="modalTab === 'catalogue'"
            :view-model="props.viewModel"
            :active-category="activeCategory"
          />
          <CreatePPMPManualEntryForm
            v-else
            :view-model="props.viewModel"
            :active-category="activeCategory"
          />
        </div>

        <!-- MODAL FOOTER -->
        <div class="flex items-center justify-end border-t border-slate-200/80 bg-slate-50/80 px-6 py-4 sm:px-7">
          <button
            type="button"
            class="drmc-btn-secondary px-5 py-2.5 text-sm"
            @click="closeAddModal"
          >
            Close
          </button>
        </div>
      </div>
    </div>
  </Teleport>
</template>