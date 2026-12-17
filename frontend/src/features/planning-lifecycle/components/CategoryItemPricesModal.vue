<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { AlertTriangle, CheckCircle2, Coins, Save, Search, X } from '@lucide/vue'

import { masterDataApiService } from '@/features/ppmp-app/services/masterDataApiService'
import type { PlanningYearCategoryDto } from '@/features/ppmp-app/models/master-data.types'
import PPMPConfirmModal from '@/features/ppmp-app/components/PPMPConfirmModal.vue'

interface PriceRow {
  itemId: number
  itemCode: string
  itemName: string
  unit: string
  planningYearItemId: number | null
  originalPrice: number
  currentPrice: number
}

const props = defineProps<{
  category: PlanningYearCategoryDto | null
}>()

const emit = defineEmits<{
  close: []
  saved: [message: string]
}>()

const isLoading = ref(false)
const isSaving = ref(false)
const errorMessage = ref('')
const searchQuery = ref('')
const priceFilter = ref<'all' | 'unpriced' | 'priced'>('all')
const rows = ref<PriceRow[]>([])
const showConfirmModal = ref(false)

const changedRows = computed(() =>
  rows.value.filter((r) => Number(r.currentPrice) !== Number(r.originalPrice)),
)

const pricedCount = computed(() => rows.value.filter((r) => r.currentPrice > 0).length)
const unpricedCount = computed(() => rows.value.length - pricedCount.value)

const filteredRows = computed(() => {
  const q = searchQuery.value.trim().toLowerCase()
  return rows.value.filter((r) => {
    const matchesSearch =
      !q ||
      r.itemCode.toLowerCase().includes(q) ||
      r.itemName.toLowerCase().includes(q) ||
      r.unit.toLowerCase().includes(q)
    const matchesFilter =
      priceFilter.value === 'all' ||
      (priceFilter.value === 'priced' && r.currentPrice > 0) ||
      (priceFilter.value === 'unpriced' && r.currentPrice <= 0)
    return matchesSearch && matchesFilter
  })
})

async function loadItems(): Promise<void> {
  if (!props.category) return
  isLoading.value = true
  errorMessage.value = ''
  searchQuery.value = ''
  priceFilter.value = 'all'
  rows.value = []

  try {
    const [masterItems, assignedItems] = await Promise.all([
      masterDataApiService.getItemsByCategory(props.category.categoryId),
      masterDataApiService.getPlanningYearItemsByCategory(props.category.planningYearCategoryId),
    ])

    const assignedMap = new Map(assignedItems.map((a) => [a.itemId, a]))

    rows.value = masterItems
      .filter((i) => i.isActive)
      .sort((a, b) => a.itemCode.localeCompare(b.itemCode))
      .map((item) => {
        const assigned = assignedMap.get(item.itemId)
        const price = assigned ? Number(assigned.abcPerUnit) : 0
        return {
          itemId: item.itemId,
          itemCode: item.itemCode,
          itemName: item.itemName,
          unit: item.unit,
          planningYearItemId: assigned?.planningYearItemId ?? null,
          originalPrice: price,
          currentPrice: price,
        }
      })
  } catch (err) {
    errorMessage.value =
      err instanceof Error ? err.message : 'Unable to load items for this category.'
  } finally {
    isLoading.value = false
  }
}

function requestSave(): void {
  errorMessage.value = ''
  const invalid = changedRows.value.find(
    (r) => Number.isNaN(Number(r.currentPrice)) || Number(r.currentPrice) < 0,
  )
  if (invalid) {
    errorMessage.value = `Price for "${invalid.itemName}" cannot be negative.`
    return
  }
  showConfirmModal.value = true
}

async function confirmSave(): Promise<void> {
  if (!props.category || changedRows.value.length === 0) return
  showConfirmModal.value = false
  isSaving.value = true
  errorMessage.value = ''

  try {
    let savedCount = 0
    for (const row of changedRows.value) {
      const price = Math.round(Number(row.currentPrice) * 100) / 100
      if (row.planningYearItemId) {
        await masterDataApiService.updatePlanningYearItem(row.planningYearItemId, {
          abcPerUnit: price,
        })
      } else {
        const created = await masterDataApiService.assignPlanningYearItem({
          planningYearCategoryId: props.category.planningYearCategoryId,
          itemId: row.itemId,
          abcPerUnit: price,
        })
        row.planningYearItemId = created.planningYearItemId
      }
      row.originalPrice = price
      row.currentPrice = price
      savedCount++
    }

    emit(
      'saved',
      `Updated ABC/Unit price for ${savedCount} item(s) in ${props.category.categoryName} (FY ${props.category.year}).`,
    )
    emit('close')
  } catch (err) {
    errorMessage.value =
      err instanceof Error ? err.message : 'Unable to save item prices.'
  } finally {
    isSaving.value = false
  }
}

watch(
  () => props.category?.planningYearCategoryId,
  (id) => {
    if (id) {
      void loadItems()
    }
  },
  { immediate: true },
)
</script>

<template>
  <div
    v-if="category"
    class="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs"
    @click.self="!isSaving && emit('close')"
  >
    <div class="flex max-h-[90vh] w-full max-w-4xl flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-2xl">
      <!-- Header -->
      <div class="flex items-start justify-between gap-3 border-b border-slate-200 px-6 py-4">
        <div class="flex items-center gap-3">
          <div class="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-brand-50 text-brand-700">
            <Coins :size="20" />
          </div>
          <div>
            <p class="text-[11px] font-bold uppercase tracking-wider text-brand-700">
              FY {{ category.year }} · Standard Unit Prices (ABC / Unit)
            </p>
            <h2 class="text-lg font-bold text-slate-900">
              {{ category.categoryCode }} — {{ category.categoryName }}
            </h2>
          </div>
        </div>
        <button
          type="button"
          class="rounded-lg p-1.5 text-slate-400 hover:bg-slate-100 hover:text-slate-700"
          :disabled="isSaving"
          @click="emit('close')"
        >
          <X :size="18" />
        </button>
      </div>

      <!-- Toolbar -->
      <div class="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 bg-slate-50/70 px-6 py-3">
        <div class="inline-flex rounded-xl border border-slate-200 bg-slate-100/80 p-1 text-xs font-semibold">
          <button
            type="button"
            class="rounded-lg px-3 py-1 transition"
            :class="priceFilter === 'all' ? 'bg-white text-slate-900 shadow-2xs' : 'text-slate-600'"
            @click="priceFilter = 'all'"
          >
            All ({{ rows.length }})
          </button>
          <button
            type="button"
            class="rounded-lg px-3 py-1 transition"
            :class="priceFilter === 'unpriced' ? 'bg-white text-amber-800 shadow-2xs' : 'text-slate-600'"
            @click="priceFilter = 'unpriced'"
          >
            Unpriced ({{ unpricedCount }})
          </button>
          <button
            type="button"
            class="rounded-lg px-3 py-1 transition"
            :class="priceFilter === 'priced' ? 'bg-white text-emerald-700 shadow-2xs' : 'text-slate-600'"
            @click="priceFilter = 'priced'"
          >
            Priced ({{ pricedCount }})
          </button>
        </div>

        <div class="relative w-full sm:w-72">
          <Search :size="14" class="pointer-events-none absolute top-1/2 left-3 -translate-y-1/2 text-slate-400" />
          <input
            v-model="searchQuery"
            type="text"
            placeholder="Search item code or description..."
            class="drmc-input bg-white py-1.5 pl-8 text-xs"
          />
        </div>
      </div>

      <!-- Error -->
      <div
        v-if="errorMessage"
        class="mx-6 mt-4 flex items-center gap-2 rounded-xl border border-red-200 bg-red-50 px-4 py-2.5 text-xs font-medium text-red-800"
      >
        <AlertTriangle :size="15" class="shrink-0" />
        <span>{{ errorMessage }}</span>
      </div>

      <!-- Body -->
      <div class="flex-1 overflow-y-auto px-6 py-4">
        <div v-if="isLoading" class="py-12 text-center text-sm text-slate-500">
          Loading catalogue items and FY {{ category.year }} prices...
        </div>
        <div v-else-if="filteredRows.length === 0" class="py-12 text-center text-sm text-slate-500">
          No items found matching your filter.
        </div>
        <table v-else class="w-full text-left text-xs">
          <thead class="sticky top-0 border-b border-slate-200 bg-white font-semibold uppercase tracking-wider text-slate-500">
            <tr>
              <th class="py-2.5 pr-3">Code</th>
              <th class="py-2.5 pr-3">Item Description</th>
              <th class="py-2.5 pr-3">Unit</th>
              <th class="w-40 py-2.5 text-right">ABC / Unit (₱)</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100">
            <tr
              v-for="row in filteredRows"
              :key="row.itemId"
              :class="row.currentPrice !== row.originalPrice ? 'bg-amber-50/60' : ''"
            >
              <td class="py-2.5 pr-3 font-mono font-semibold text-slate-600">{{ row.itemCode }}</td>
              <td class="py-2.5 pr-3 font-medium text-slate-900">{{ row.itemName }}</td>
              <td class="py-2.5 pr-3 text-slate-600">{{ row.unit }}</td>
              <td class="py-2 text-right">
                <input
                  v-model.number="row.currentPrice"
                  type="number"
                  min="0"
                  step="0.01"
                  class="drmc-input w-36 bg-white py-1.5 text-right text-xs font-semibold tabular-nums"
                  :disabled="isSaving"
                />
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- Footer -->
      <div class="flex flex-wrap items-center justify-between gap-3 border-t border-slate-200 bg-slate-50 px-6 py-4">
        <p class="text-xs text-slate-600">
          <span v-if="changedRows.length > 0" class="inline-flex items-center gap-1 font-semibold text-amber-800">
            <CheckCircle2 :size="14" /> {{ changedRows.length }} item price(s) modified
          </span>
          <span v-else>Enter or edit ABC/Unit prices above, then click Save.</span>
        </p>

        <div class="flex items-center gap-2.5">
          <button
            type="button"
            class="drmc-btn-secondary"
            :disabled="isSaving"
            @click="emit('close')"
          >
            Close
          </button>
          <button
            type="button"
            class="drmc-btn-primary"
            :disabled="isSaving || changedRows.length === 0"
            @click="requestSave"
          >
            <Save :size="15" />
            {{ isSaving ? 'Saving Prices...' : `Save ${changedRows.length} Price(s)` }}
          </button>
        </div>
      </div>
    </div>

    <PPMPConfirmModal
      :open="showConfirmModal"
      title="Confirm Item Price Updates"
      :description="`Save updated FY ${category.year} ABC/Unit prices for ${changedRows.length} item(s) in ${category.categoryName}? End-Users will immediately see these fixed prices when creating PPMPs.`"
      confirm-label="Confirm & Save Prices"
      :busy="isSaving"
      @cancel="showConfirmModal = false"
      @confirm="confirmSave"
    />
  </div>
</template>
