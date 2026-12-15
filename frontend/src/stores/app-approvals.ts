import { computed, ref } from 'vue'
import { defineStore } from 'pinia'

import { appApiService } from '@/features/app-planning/services/appApiService'
import { ppmpApiService } from '@/features/ppmp-app/services/ppmpApiService'
import { useAuthStore } from './auth'

export const useAppApprovalsStore = defineStore('app-approvals', () => {
  const pendingAppCount = ref(0)
  const pendingPbdcCount = ref(0)
  const pendingReturnedPpmpCount = ref(0)
  const isRefreshing = ref(false)

  const authStore = useAuthStore()

  const actionableAppStatuses = computed(() => {
    const statuses = new Set<string>()
    if (
      authStore.hasAnyRole([
        'Bids and Awards Committee Secretariat',
        'Procurement Staff',
      ])
    ) {
      statuses.add('Draft')
    }
    if (authStore.hasRole('Chief Administrative Officer')) {
      statuses.add('Prepared')
    }
    if (authStore.hasAnyRole(['Bids and Awards Committee Chairperson', 'BAC'])) {
      statuses.add('CAO Recommended')
    }
    if (authStore.hasAnyRole(['Head of the Procuring Entity', 'Medical Center Chief'])) {
      statuses.add('Recommended')
    }
    return statuses
  })

  async function refreshAppApprovals(): Promise<void> {
    if (actionableAppStatuses.value.size === 0) {
      pendingAppCount.value = 0
      return
    }
    try {
      const apps = await appApiService.getAll()
      pendingAppCount.value = apps.filter(app =>
        actionableAppStatuses.value.has(app.status),
      ).length
    } catch {
      // Keep previous count on failure.
    }
  }

  async function refreshPbdcCount(): Promise<void> {
    if (!authStore.hasRole('PBDC')) {
      pendingPbdcCount.value = 0
      return
    }
    try {
      const summary = await ppmpApiService.getSummary()
      pendingPbdcCount.value = summary.byStatus['Reviewed'] ?? 0
    } catch {
      // Keep previous count on failure.
    }
  }

  async function refreshReturnedPpmpCount(): Promise<void> {
    if (!authStore.hasRole('End-user')) {
      pendingReturnedPpmpCount.value = 0
      return
    }
    try {
      const summary = await ppmpApiService.getSummary()
      pendingReturnedPpmpCount.value =
        (summary.byStatus['Returned'] ?? 0) +
        (summary.byStatus['Rejected'] ?? 0)
    } catch {
      // Keep previous count on failure.
    }
  }

  async function refresh(): Promise<void> {
    if (isRefreshing.value) return
    isRefreshing.value = true
    try {
      await Promise.all([
        refreshAppApprovals(),
        refreshPbdcCount(),
        refreshReturnedPpmpCount(),
      ])
    } finally {
      isRefreshing.value = false
    }
  }

  function reset(): void {
    pendingAppCount.value = 0
    pendingPbdcCount.value = 0
    pendingReturnedPpmpCount.value = 0
  }

  return {
    pendingAppCount,
    pendingPbdcCount,
    pendingReturnedPpmpCount,
    actionableAppStatuses,
    isRefreshing,
    refresh,
    reset,
  }
})
