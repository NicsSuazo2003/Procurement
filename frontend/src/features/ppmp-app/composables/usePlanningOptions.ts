import { computed, onMounted, ref } from 'vue'
import type { PlanningOptionDto } from '../models/master-data.types'
import {
  PPMP_FUND_SOURCES,
  PPMP_PROCUREMENT_MODES,
} from '../models/ppmp-template.defaults'
import { masterDataApiService } from '../services/masterDataApiService'

const allOptions = ref<PlanningOptionDto[]>([])
const hasLoaded = ref(false)
const isLoading = ref(false)

async function loadPlanningOptions(force = false): Promise<void> {
  if (isLoading.value || (hasLoaded.value && !force)) return
  isLoading.value = true
  try {
    allOptions.value = await masterDataApiService.getPlanningOptions()
    hasLoaded.value = true
  } catch {
    // Keep static fallbacks if backend migration hasn't been applied yet
  } finally {
    isLoading.value = false
  }
}

export function usePlanningOptions() {
  onMounted(() => {
    void loadPlanningOptions(false)
  })

  const procurementModes = computed<string[]>(() => {
    const active = allOptions.value
      .filter((o) => o.optionType === 'ProcurementMode' && o.isActive)
      .map((o) => o.value)
    return active.length > 0 ? active : [...PPMP_PROCUREMENT_MODES]
  })

  const fundSources = computed<string[]>(() => {
    const active = allOptions.value
      .filter((o) => o.optionType === 'FundSource' && o.isActive)
      .map((o) => o.value)
    return active.length > 0 ? active : [...PPMP_FUND_SOURCES]
  })

  return {
    allOptions,
    procurementModes,
    fundSources,
    isLoadingOptions: isLoading,
    reloadPlanningOptions: () => loadPlanningOptions(true),
  }
}
