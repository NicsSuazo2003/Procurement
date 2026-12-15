import { computed, ref } from 'vue'
import { defineStore } from 'pinia'

import { procurementProjectApiService } from '@/features/procurement-projects/services/procurementProjectApiService'
import { useAuthStore } from './auth'

export const useProcurementProjectApprovalsStore = defineStore(
  'procurement-project-approvals',
  () => {
    const pendingCount = ref(0)
    const isRefreshing = ref(false)
    const authStore = useAuthStore()

    const canActOnProjects = computed(() =>
      authStore.hasAnyRole([
        'Procurement Staff',
        'Bids and Awards Committee Secretariat',
        'Bids and Awards Committee Chairperson',
        'BAC',
        'System Administrator',
      ]),
    )

    async function refresh(): Promise<void> {
      if (isRefreshing.value) return
      if (!canActOnProjects.value) {
        pendingCount.value = 0
        return
      }

      isRefreshing.value = true
      try {
        const projects = await procurementProjectApiService.getAll()
        pendingCount.value = projects.filter(
          p => p.status === 'For Pre-Procurement' || p.status === 'Mandatory Review',
        ).length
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
      canActOnProjects,
      isRefreshing,
      refresh,
      reset,
    }
  },
)
