<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { Check, Minus, Plus, Search, ShoppingCart, Sparkles } from '@lucide/vue'
import type { PlanningYearCategoryDto } from '../models/master-data.types'
import type { CreatePPMPViewModel } from '../viewmodels/useCreatePPMPViewModel'

type QuickCartViewModel = Pick<
  CreatePPMPViewModel,
  | 'catalogueItems'
  | 'catalogueSearch'
  | 'filteredCatalogueItems'
  | 'formatCurrency'
  | 'isLoadingCatalogueItems'
  | 'isSaving'
  | 'quickAddCatalogueItems'
>

const props = defineProps<{
  viewModel: QuickCartViewModel
  activeCategory: PlanningYearCategoryDto
}>()

const emit = defineEmits<{
  added: [count: number]
}>()

const {
  catalogueSearch,
  filteredCatalogueItems,
  formatCurrency,
  isLoadingCatalogueItems,
  isSaving,
  quickAddCatalogueItems,
} = props.viewModel

const quantities = ref<Record<number, number>>({})
const customPrices = ref<Record<number, number>>({})
const validationWarning = ref('')

watch(
  () => props.activeCategory.categoryId,
  () => {
    quantities.value = {}
    customPrices.value = {}
    validationWarning.value = ''
  },
)

function getQty(itemId: number): number {
  return quantities.value[itemId] ?? 0
}

function setQty(itemId: number, raw: number): void {
  validationWarning.value = ''
  const clean = Number.isFinite(raw) ? Math.max(0, Math.floor(raw)) : 0
  if (clean === 0) {
    delete quantities.value[itemId]
  } else {
    quantities.value[itemId] = clean
  }
}

function stepQty(itemId: number, delta: number): void {
  setQty(itemId, getQty(itemId) + delta)
}

function getEffectivePrice(itemId: number, defaultPrice: number): number {
  if (defaultPrice > 0) return defaultPrice
  return Number(customPrices.value[itemId] ?? 0)
}

const selectedEntries = computed(() => {
  const result: Array<{ itemId: number; quantity: number; unitPrice: number; subtotal: number }> = []
  for (const item of props.viewModel.catalogueItems.value) {
    const qty = getQty(item.itemId)
    if (qty > 0) {
      const price = getEffectivePrice(item.itemId, item.abcPerUnit)
      result.push({
        itemId: item.itemId,
        quantity: qty,
        unitPrice: price,
        subtotal: qty * price,
      })
    }
  }
  return result
})

const selectedCount = computed(() => selectedEntries.value.length)
const cartSubtotal = computed(() =>
  selectedEntries.value.reduce((sum, entry) => sum + entry.subtotal, 0),
)

function handleAddSelected(): void {
  validationWarning.value = ''
  if (selectedEntries.value.length === 0) {
    validationWarning.value = 'Enter a quantity of at least 1 for any item you want to add.'
    return
  }

  const count = quickAddCatalogueItems(
    props.activeCategory,
    selectedEntries.value.map((e) => ({
      itemId: e.itemId,
      quantity: e.quantity,
      unitPrice: e.unitPrice,
    })),
  )

  if (count > 0) {
    quantities.value = {}
    customPrices.value = {}
    emit('added', count)
  }
}
</script>

<template>
  <div class="space-y-4 p-5 sm:p-6">
    <!-- Plain-English Quick-Add Banner -->
    <div class="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-brand-200/80 bg-brand-50/50 px-4 py-3 text-xs text-brand-950">
      <div class="flex items-center gap-2">
        <Sparkles :size="15" class="shrink-0 text-brand-700" />
        <span>
          <strong>Fast Multi-Item Add:</strong> Type whole-number quantities beside all items you need, then click
          <strong>Add to PPMP</strong> once. Mode, Fund Source, and Schedule automatically use Procurement's approved defaults.
        </span>
      </div>
    </div>

    <!-- Search Bar -->
    <div class="relative">
      <Search :size="16" class="pointer-events-none absolute top-1/2 left-3.5 -translate-y-1/2 text-slate-400" />
      <input
        v-model="catalogueSearch"
        type="text"
        placeholder="Search items by name, code, unit, or specs..."
        class="drmc-input bg-white py-2.5 pl-10 text-sm"
      />
    </div>

    <div
      v-if="validationWarning"
      role="alert"
      class="rounded-xl border border-amber-200 bg-amber-50 px-4 py-2.5 text-xs font-semibold text-amber-900"
    >
      {{ validationWarning }}
    </div>

    <!-- Loading -->
    <div v-if="isLoadingCatalogueItems" class="py-12 text-center text-sm text-slate-500">
      Loading Procurement catalogue items...
    </div>

    <!-- Empty -->
    <div
      v-else-if="filteredCatalogueItems.length === 0"
      class="rounded-xl border border-dashed border-slate-300 bg-slate-50/70 px-6 py-10 text-center text-sm text-slate-600"
    >
      No matching catalogue items found for <strong>{{ activeCategory.categoryName }}</strong>.
      Switch to <strong>Additional Sheet</strong> above to encode an unlisted item.
    </div>

    <!-- Grocery-Cart Style Item List -->
    <div v-else class="max-h-[420px] divide-y divide-slate-100 overflow-y-auto rounded-xl border border-slate-200 bg-white">
      <div
        v-for="item in filteredCatalogueItems"
        :key="item.itemId"
        class="flex flex-col gap-3 px-4 py-3 transition sm:flex-row sm:items-center sm:justify-between"
        :class="getQty(item.itemId) > 0 ? 'bg-emerald-50/50' : 'hover:bg-slate-50/70'"
      >
        <div class="min-w-0 flex-1">
          <div class="flex flex-wrap items-center gap-2">
            <span
              v-if="getQty(item.itemId) > 0"
              class="inline-flex h-5 w-5 shrink-0 items-center justify-center rounded-full bg-emerald-600 text-white"
            >
              <Check :size="12" />
            </span>
            <p class="text-sm font-semibold text-slate-900">
              {{ item.itemName }}
            </p>
          </div>
          <p class="mt-0.5 text-xs text-slate-500">
            <span class="font-mono text-[11px] font-semibold text-slate-600">{{ item.itemCode }}</span>
            · {{ item.unit }}
            ·
            <span v-if="item.abcPerUnit > 0" class="font-semibold text-slate-700">
              {{ formatCurrency(item.abcPerUnit) }} / {{ item.unit }}
            </span>
            <span v-else class="font-semibold text-amber-700">
              Price not set yet (enter estimate →)
            </span>
          </p>
        </div>

        <!-- Quantity & Optional Price Controls -->
        <div class="flex shrink-0 flex-wrap items-center gap-2.5">
          <div v-if="item.abcPerUnit <= 0" class="flex items-center gap-1">
            <span class="text-[11px] font-semibold text-slate-500">₱</span>
            <input
              :value="customPrices[item.itemId] ?? ''"
              type="number"
              min="0"
              step="0.01"
              placeholder="Unit ₱"
              class="drmc-input w-24 py-1.5 text-right text-xs tabular-nums"
              @input="customPrices[item.itemId] = Number(($event.target as HTMLInputElement).value) || 0"
            />
          </div>

          <div class="flex items-center rounded-xl border border-slate-300 bg-white">
            <button
              type="button"
              class="flex h-9 w-8 items-center justify-center rounded-l-xl text-slate-600 transition hover:bg-slate-100 disabled:opacity-40"
              :disabled="getQty(item.itemId) <= 0"
              aria-label="Decrease quantity"
              @click="stepQty(item.itemId, -1)"
            >
              <Minus :size="14" />
            </button>
            <input
              :value="getQty(item.itemId) || ''"
              type="number"
              min="0"
              step="1"
              placeholder="0"
              aria-label="Quantity"
              class="h-9 w-16 border-x border-slate-200 text-center text-sm font-bold text-slate-900 tabular-nums focus:outline-none"
              @input="setQty(item.itemId, Number(($event.target as HTMLInputElement).value))"
            />
            <button
              type="button"
              class="flex h-9 w-8 items-center justify-center rounded-r-xl text-slate-600 transition hover:bg-slate-100"
              aria-label="Increase quantity"
              @click="stepQty(item.itemId, 1)"
            >
              <Plus :size="14" />
            </button>
          </div>

          <div class="w-28 text-right text-xs font-bold tabular-nums">
            <span v-if="getQty(item.itemId) > 0" class="text-emerald-700">
              {{ formatCurrency(getQty(item.itemId) * getEffectivePrice(item.itemId, item.abcPerUnit)) }}
            </span>
            <span v-else class="text-slate-300">₱0.00</span>
          </div>
        </div>
      </div>
    </div>

    <!-- Sticky Cart Summary & Confirm Button -->
    <div class="flex flex-col justify-between gap-3 rounded-xl border border-slate-200 bg-slate-50 px-4 py-3.5 sm:flex-row sm:items-center">
      <div class="flex items-center gap-3">
        <div class="flex h-10 w-10 items-center justify-center rounded-xl bg-brand-700 text-white">
          <ShoppingCart :size="18" />
        </div>
        <div>
          <p class="text-sm font-bold text-slate-900 tabular-nums">
            {{ selectedCount }} item(s) ready to add
          </p>
          <p class="text-xs text-slate-600 tabular-nums">
            Estimated Subtotal: <strong class="text-brand-700">{{ formatCurrency(cartSubtotal) }}</strong>
          </p>
        </div>
      </div>

      <button
        type="button"
        class="drmc-btn-primary px-5 py-2.5 text-sm"
        :disabled="selectedCount === 0 || isSaving"
        @click="handleAddSelected"
      >
        <ShoppingCart :size="16" />
        Add {{ selectedCount > 0 ? `${selectedCount} Item(s)` : 'Selected Items' }} to PPMP
      </button>
    </div>
  </div>
</template>
