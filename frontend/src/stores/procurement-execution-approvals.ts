import { computed, ref } from 'vue'
import { defineStore } from 'pinia'

import { procurementExecutionApiService } from '@/features/procurement-execution/services/procurementExecutionApiService'
import { useAuthStore } from './auth'

export const useProcurementExecutionApprovalsStore = defineStore(
  'procurement-execution-approvals',
  () => {
    const pendingCount = ref(0)
    const isRefreshing = ref(false)
    const authStore = useAuthStore()

    const actionableStatuses = computed(() => {
      const statuses = new Set<string>()
      if (
        authStore.hasAnyRole([
          'Procurement Staff',
          'Bids and Awards Committee Secretariat',
          'System Administrator',
        ])
      ) {
        statuses.add('Posting & Solicitation')
        statuses.add('Opening & Evaluation')
        statuses.add('Post-Qualification')
      }
      if (
        authStore.hasAnyRole([
          'Bids and Awards Committee Chairperson',
          'BAC',
          'System Administrator',
        ])
      ) {
        statuses.add('For BAC Resolution')
      }
      if (
        authStore.hasAnyRole([
          'Head of the Procuring Entity',
          'Medical Center Chief',
          'System Administrator',
        ])
      ) {
        statuses.add('For HoPE NOA')
      }
      return statuses
    })

    async function refresh(): Promise<void> {
      if (isRefreshing.value) return
      if (actionableStatuses.value.size === 0) {
        pendingCount.value = 0
        return
      }
      isRefreshing.value = true
      try {
        const rows = await procurementExecutionApiService.getAll()
        pendingCount.value = rows.filter(r => actionableStatuses.value.has(r.status)).length
      } catch {
        // Keep previous count on transient failure.
      } finally {
        isRefreshing.value = false
      }
    }

    function reset(): void {
      pendingCount.value = 0
    }

    return {
      pendingCount,
      actionableStatuses,
      isRefreshing,
      refresh,
      reset,
    }
  },
)
