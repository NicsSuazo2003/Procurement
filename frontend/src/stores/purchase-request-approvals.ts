import { computed, ref } from 'vue'
import { defineStore } from 'pinia'

import { purchaseRequestApiService } from '@/features/purchase-requests/services/purchaseRequestApiService'
import { useAuthStore } from './auth'

export const usePurchaseRequestApprovalsStore = defineStore(
  'purchase-request-approvals',
  () => {
    const pendingCount = ref(0)
    const isRefreshing = ref(false)

    const authStore = useAuthStore()

    const actionableStatuses = computed(() => {
      const statuses = new Set<string>()
      if (authStore.hasRole('Unit Head')) {
        statuses.add('For Unit Head Approval')
      }
      if (
        authStore.hasAnyRole([
          'PBDC',
          'Chief Administrative Officer',
          'System Administrator',
        ])
      ) {
        statuses.add('For ALOBS Certification')
      }
      if (
        authStore.hasAnyRole([
          'Head of the Procuring Entity',
          'Medical Center Chief',
        ])
      ) {
        statuses.add('ALOBS Certified')
      }
      if (authStore.hasRole('End-user')) {
        statuses.add('Returned by Unit Head')
        statuses.add('Returned by Budget')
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
        const records = await purchaseRequestApiService.getAll()
        pendingCount.value = records.filter(record =>
          actionableStatuses.value.has(record.status),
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
      actionableStatuses,
      isRefreshing,
      refresh,
      reset,
    }
  },
)
