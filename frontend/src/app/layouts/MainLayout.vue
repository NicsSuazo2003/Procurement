<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from 'vue'
import { RouterLink, RouterView, useRoute, useRouter } from 'vue-router'

import {
  LayoutDashboard,
  ClipboardList,
  FolderKanban,
  Bell,
  Package,
  LogOut,
  Settings,
  Users,
  Menu,
  X,
  FileSpreadsheet,
  FileSearch,
  CheckSquare,
  ChevronLeft,
  ChevronRight,
  CalendarRange,
  Gavel,
} from '@lucide/vue'

import { useAuthStore } from '@/stores/auth'
import { useUnitHeadApprovalsStore } from '@/stores/unit-head-approvals'
import { useProcurementReviewCountStore } from '@/stores/procurement-review-count'
import { useAppApprovalsStore } from '@/stores/app-approvals'
import { usePurchaseRequestApprovalsStore } from '@/stores/purchase-request-approvals'
import { useProcurementProjectApprovalsStore } from '@/stores/procurement-project-approvals'
import { useProcurementExecutionApprovalsStore } from '@/stores/procurement-execution-approvals'

const route = useRoute()
const router = useRouter()
const authStore = useAuthStore()
const unitHeadApprovals = useUnitHeadApprovalsStore()
const procurementReview = useProcurementReviewCountStore()
const appApprovals = useAppApprovalsStore()
const prApprovals = usePurchaseRequestApprovalsStore()
const projectApprovals = useProcurementProjectApprovalsStore()
const executionApprovals = useProcurementExecutionApprovalsStore()

const isMobileMenuOpen = ref(false)
const isSidebarCollapsed = ref(false)

const currentUser = computed(() => authStore.user)

const userInitials = computed(() => {
  const name = currentUser.value?.fullName ?? 'User'

  return name
    .split(' ')
    .filter(Boolean)
    .slice(0, 2)
    .map(part => part.charAt(0).toUpperCase())
    .join('')
})

const isProcurementOrAdmin = computed(() =>
  authStore.hasAnyRole([
    'Procurement Staff',
    'System Administrator',
  ]),
)

const canAccessAPPManagement = computed(() =>
  authStore.hasAnyRole([
    'Procurement Staff',
    'System Administrator',
    'Bids and Awards Committee Secretariat',
    'Chief Administrative Officer',
    'Bids and Awards Committee Chairperson',
    'BAC',
    'Head of the Procuring Entity',
    'Medical Center Chief',
  ]),
)

const isEndUser = computed(() =>
  authStore.hasRole('End-user'),
)

const isUnitHead = computed(() =>
  authStore.hasRole('Unit Head'),
)

const isTeamManager = computed(() =>
  authStore.hasAnyRole(['Unit PPMP Coordinator', 'System Administrator', 'End-user']),
)

const isProcurementStaff = computed(() =>
  authStore.hasRole('Procurement Staff'),
)
const isPbdcUser = computed(() =>
  authStore.hasRole('PBDC'),
)
const isAppApproverRole = computed(() =>
  appApprovals.actionableAppStatuses.size > 0,
)

const unitHeadPendingCount = computed(() =>
  isUnitHead.value ? unitHeadApprovals.pendingCount : 0,
)

const procurementPendingCount = computed(() =>
  isProcurementStaff.value ? procurementReview.pendingCount : 0,
)

const pbdcPendingCount = computed(() =>
  isPbdcUser.value ? appApprovals.pendingPbdcCount : 0,
)

const appPendingCount = computed(() =>
  isAppApproverRole.value ? appApprovals.pendingAppCount : 0,
)

const returnedPpmpCount = computed(() =>
  isEndUser.value ? appApprovals.pendingReturnedPpmpCount : 0,
)

const isPrActionRole = computed(() =>
  prApprovals.actionableStatuses.size > 0,
)

const prPendingCount = computed(() =>
  isPrActionRole.value ? prApprovals.pendingCount : 0,
)

const canAccessPpmpDirectory = computed(() =>
  authStore.hasAnyRole([
    'End-user',
    'Unit Head',
    'Procurement Staff',
    'System Administrator',
  ]),
)

const canAccessPurchaseRequests = computed(() =>
  authStore.hasAnyRole([
    'End-user',
    'Unit Head',
    'PBDC',
    'Chief Administrative Officer',
    'Head of the Procuring Entity',
    'Medical Center Chief',
    'Procurement Staff',
    'Bids and Awards Committee Secretariat',
    'System Administrator',
  ]),
)

const canAccessProcurementProjects = computed(() =>
  authStore.hasAnyRole([
    'Procurement Staff',
    'Bids and Awards Committee Secretariat',
    'Bids and Awards Committee Chairperson',
    'BAC',
    'System Administrator',
  ]),
)

const canAccessBiddingExecution = computed(() =>
  authStore.hasAnyRole([
    'Procurement Staff',
    'Bids and Awards Committee Secretariat',
    'Bids and Awards Committee Chairperson',
    'BAC',
    'Head of the Procuring Entity',
    'Medical Center Chief',
    'System Administrator',
  ]),
)

const projectPendingCount = computed(() =>
  projectApprovals.canActOnProjects ? projectApprovals.pendingCount : 0,
)

const executionPendingCount = computed(() =>
  executionApprovals.actionableStatuses.size > 0 ? executionApprovals.pendingCount : 0,
)

const totalPendingAlerts = computed(
  () =>
    unitHeadPendingCount.value +
    procurementPendingCount.value +
    pbdcPendingCount.value +
    appPendingCount.value +
    prPendingCount.value +
    projectPendingCount.value +
    executionPendingCount.value +
    returnedPpmpCount.value,
)

const notificationTargetRoute = computed(() => {
  if (unitHeadPendingCount.value > 0) return '/unit-head/ppmp-approvals'
  if (procurementPendingCount.value > 0) return '/procurement-review'
  if (pbdcPendingCount.value > 0) return '/planning-lifecycle'
  if (appPendingCount.value > 0) return '/app'
  if (prPendingCount.value > 0) return '/purchase-requests'
  if (projectPendingCount.value > 0) return '/procurement-projects'
  if (executionPendingCount.value > 0) return '/procurement-execution'
  if (returnedPpmpCount.value > 0) return '/ppmp'
  if (isUnitHead.value) return '/unit-head/ppmp-approvals'
  if (isProcurementStaff.value) return '/procurement-review'
  if (isPbdcUser.value) return '/planning-lifecycle'
  if (canAccessAPPManagement.value) return '/app'
  return '/purchase-requests'
})

const navSections = computed(() => [
  {
    title: 'Overview',
    items: [
      {
        label: 'Dashboard',
        to: '/dashboard',
        icon: LayoutDashboard,
        visible: true,
        badge: 0,
        badgeAria: '',
      },
    ],
  },
  {
    title: '1. Planning (PPMP → APP)',
    items: [
      {
        label: 'PPMP Submissions',
        to: '/ppmp',
        icon: ClipboardList,
        visible: canAccessPpmpDirectory.value,
        badge: returnedPpmpCount.value,
        badgeAria: `${returnedPpmpCount.value} returned PPMP(s) needing your action`,
      },
      {
        label: 'PPMP Approval Queue',
        to: '/unit-head/ppmp-approvals',
        icon: CheckSquare,
        visible: isUnitHead.value,
        badge: unitHeadPendingCount.value,
        badgeAria: `${unitHeadPendingCount.value} PPMP(s) awaiting your approval`,
      },
      {
        label: 'Procurement Review',
        to: '/procurement-review',
        icon: FileSearch,
        visible: isProcurementOrAdmin.value,
        badge: procurementPendingCount.value,
        badgeAria: `${procurementPendingCount.value} PPMP(s) awaiting Procurement review`,
      },
      {
        label: 'PBDC Reconciliation',
        to: '/planning-lifecycle',
        icon: ClipboardList,
        visible: authStore.hasAnyRole([
          'PBDC',
          'Procurement Staff',
          'System Administrator',
        ]),
        badge: pbdcPendingCount.value,
        badgeAria: `${pbdcPendingCount.value} PPMP(s) awaiting PBDC reconciliation`,
      },
      {
        label: 'Annual Procurement Plans',
        to: '/app',
        icon: FileSpreadsheet,
        visible: canAccessAPPManagement.value,
        badge: appPendingCount.value,
        badgeAria: `${appPendingCount.value} APP(s) awaiting your sign-off`,
      },
    ],
  },
  {
    title: '2. Requisition & Bidding',
    items: [
      {
        label: 'Purchase Requests (PR)',
        to: '/purchase-requests',
        icon: ClipboardList,
        visible: canAccessPurchaseRequests.value,
        badge: prPendingCount.value,
        badgeAria: `${prPendingCount.value} Purchase Request(s) awaiting your action`,
      },
      {
        label: 'Procurement Projects',
        to: '/procurement-projects',
        icon: FolderKanban,
        visible: canAccessProcurementProjects.value,
        badge: projectPendingCount.value,
        badgeAria: `${projectPendingCount.value} Procurement Project(s) awaiting Pre-Procurement or Mandatory Review`,
      },
      {
        label: 'Bidding & Canvassing',
        to: '/procurement-execution',
        icon: Gavel,
        visible: canAccessBiddingExecution.value,
        badge: executionPendingCount.value,
        badgeAria: `${executionPendingCount.value} Bidding or Canvassing record(s) awaiting your action`,
      },
    ],
  },
  {
    title: '3. Setup & Catalogue',
    items: [
      {
        label: 'Planning Year Setup',
        to: '/planning-setup',
        icon: CalendarRange,
        visible: isProcurementOrAdmin.value,
        badge: 0,
        badgeAria: '',
      },
      {
        label: 'Catalogue Management',
        to: '/catalogue/items',
        icon: Package,
        visible: isProcurementOrAdmin.value,
        badge: 0,
        badgeAria: '',
      },
      {
        label: 'Preferred Categories',
        to: '/ppmp/preferences',
        icon: Settings,
        visible: isEndUser.value,
        badge: 0,
        badgeAria: '',
      },
      {
        label: 'Unit Teams',
        to: '/ppmp/teams',
        icon: Users,
        visible: isTeamManager.value,
        badge: 0,
        badgeAria: '',
      },
    ],
  },
])

function isNavActive(to: string): boolean {
  if (to === '/ppmp') {
    return (
      route.path === '/ppmp' ||
      (route.path.startsWith('/ppmp/') &&
        !route.path.startsWith('/ppmp/preferences') &&
        !route.path.startsWith('/ppmp/teams'))
    )
  }
  return route.path === to || route.path.startsWith(`${to}/`)
}

let badgePollInterval: number | null = null

function closeMobileMenu() {
  isMobileMenuOpen.value = false
}

function handleLayoutKeydown(event: KeyboardEvent) {
  if (event.key === 'Escape' && isMobileMenuOpen.value) {
    closeMobileMenu()
  }
}

function refreshRoleBadges() {
  if (isUnitHead.value) {
    void unitHeadApprovals.refresh()
  }
  if (isProcurementStaff.value) {
    void procurementReview.refresh()
  }
  if (isPbdcUser.value || isAppApproverRole.value || isEndUser.value) {
    void appApprovals.refresh()
  }
  if (isPrActionRole.value) {
    void prApprovals.refresh()
  }
  if (projectApprovals.canActOnProjects) {
    void projectApprovals.refresh()
  }
  if (executionApprovals.actionableStatuses.size > 0) {
    void executionApprovals.refresh()
  }
}

watch(
  () => router.currentRoute.value.fullPath,
  closeMobileMenu,
)

watch(
  () => authStore.user?.userId,
  () => {
    refreshRoleBadges()
  },
)

function handleUnauthorized() {
  authStore.logout(false)
  unitHeadApprovals.reset()
  procurementReview.reset()
  appApprovals.reset()
  prApprovals.reset()
  projectApprovals.reset()
  executionApprovals.reset()
  closeMobileMenu()

  if (router.currentRoute.value.name !== 'login') {
    router.replace({
      name: 'login',
      query: {
        reason: 'session-expired',
      },
    })
  }
}

function handleLogout() {
  authStore.logout()
  unitHeadApprovals.reset()
  procurementReview.reset()
  appApprovals.reset()
  prApprovals.reset()
  projectApprovals.reset()
  executionApprovals.reset()
  closeMobileMenu()
  router.replace({ name: 'login' })
}

onMounted(() => {
  window.addEventListener('drmc:unauthorized', handleUnauthorized)
  window.addEventListener('keydown', handleLayoutKeydown)

  refreshRoleBadges()
  badgePollInterval = window.setInterval(refreshRoleBadges, 60_000)
})

onUnmounted(() => {
  window.removeEventListener('drmc:unauthorized', handleUnauthorized)
  window.removeEventListener('keydown', handleLayoutKeydown)

  if (badgePollInterval !== null) {
    window.clearInterval(badgePollInterval)
    badgePollInterval = null
  }
})
</script>

<template>
  <div class="min-h-screen bg-surface-muted text-slate-900">
    <!-- Skip Link (WCAG 2.4.1) -->
    <a
      href="#main-content"
      class="sr-only focus:not-sr-only focus:fixed focus:left-4 focus:top-4 focus:z-[100] focus:rounded-lg focus:bg-brand-800 focus:px-4 focus:py-2.5 focus:text-sm focus:font-semibold focus:text-white focus:shadow-lg"
    >
      Skip to main content
    </a>

    <!-- Mobile Sidebar Overlay -->
    <Transition name="fade">
      <div
        v-if="isMobileMenuOpen"
        class="print:hidden fixed inset-0 z-40 bg-slate-950/60 backdrop-blur-xs lg:hidden"
        @click="closeMobileMenu"
      />
    </Transition>

    <!-- Sidebar -->
    <aside
      class="print:hidden fixed inset-y-0 left-0 z-50 flex w-72 max-w-[85vw] flex-col bg-brand-950 text-white shadow-xl transition-[width,transform] duration-300 lg:z-30 lg:max-w-none lg:translate-x-0 lg:shadow-none"
      :class="[
        isMobileMenuOpen ? 'translate-x-0' : '-translate-x-full',
        isSidebarCollapsed ? 'lg:w-20' : 'lg:w-64',
      ]"
    >
      <!-- Sidebar Header -->
      <div
        class="flex h-16 shrink-0 items-center border-b border-brand-800/70"
        :class="isSidebarCollapsed ? 'justify-between px-5 lg:justify-center lg:px-2' : 'justify-between px-5'"
      >
        <RouterLink
          to="/dashboard"
          class="flex min-w-0 items-center gap-3"
          :class="{ 'lg:justify-center': isSidebarCollapsed }"
          :title="isSidebarCollapsed ? 'DRMC Procurement System' : undefined"
        >
          <div class="flex h-9 w-9 shrink-0 items-center justify-center rounded-full bg-white p-0.5 shadow-sm ring-1 ring-white/25">
            <img
              src="/images/DRMCLOGO.png"
              alt="Davao Regional Medical Center logo"
              class="h-full w-full object-contain"
            />
          </div>

          <div class="min-w-0" :class="{ 'lg:hidden': isSidebarCollapsed }">
            <p class="truncate text-sm font-bold tracking-tight text-white">DRMC</p>
            <p class="truncate text-[11px] text-brand-200">Procurement System</p>
          </div>
        </RouterLink>

        <!-- Mobile Close Button -->
        <button
          type="button"
          class="rounded-lg p-1.5 text-brand-300 transition hover:bg-brand-900 hover:text-white lg:hidden"
          aria-label="Close navigation menu"
          @click="closeMobileMenu"
        >
          <X :size="20" />
        </button>
      </div>

      <!-- Navigation -->
      <nav class="flex-1 space-y-6 overflow-y-auto px-3.5 py-5" aria-label="Sidebar Navigation">
        <template v-for="section in navSections" :key="section.title">
          <div v-if="section.items.some(item => item.visible)" class="space-y-1">
            <p
              class="px-3 pb-1.5 text-[10px] font-bold uppercase tracking-wider text-brand-200"
              :class="{ 'lg:hidden': isSidebarCollapsed }"
            >
              {{ section.title }}
            </p>

            <RouterLink
              v-for="item in section.items.filter(i => i.visible)"
              :key="item.to"
              :to="item.to"
              :aria-current="isNavActive(item.to) ? 'page' : undefined"
              :class="[
                'group relative flex items-center gap-3 rounded-xl px-3 py-2.5 text-sm font-medium transition-all duration-150',
                isSidebarCollapsed ? 'lg:justify-center' : '',
                isNavActive(item.to)
                  ? 'bg-brand-700 text-white shadow-xs ring-1 ring-white/20'
                  : 'text-brand-100 hover:bg-brand-900/90 hover:text-white',
              ]"
              :title="isSidebarCollapsed ? item.label : undefined"
            >
              <component
                :is="item.icon"
                :size="18"
                aria-hidden="true"
                :class="[
                  'shrink-0 transition-colors',
                  isNavActive(item.to)
                    ? 'text-white'
                    : 'text-brand-200 group-hover:text-white',
                ]"
              />

              <span
                class="flex-1 truncate"
                :class="{ 'lg:hidden': isSidebarCollapsed }"
              >{{ item.label }}</span>

              <span
                v-if="item.badge > 0"
                :class="[
                  'inline-flex min-w-[1.5rem] items-center justify-center rounded-full bg-amber-400 px-1.5 py-0.5 text-[11px] font-bold text-slate-950 shadow-xs tabular-nums',
                  isSidebarCollapsed
                    ? 'lg:absolute lg:-right-1 lg:-top-1 lg:min-w-4 lg:px-1 lg:text-[9px]'
                    : '',
                ]"
                :aria-label="item.badgeAria"
              >
                {{ item.badge > 99 ? '99+' : item.badge }}
              </span>
            </RouterLink>
          </div>
        </template>
      </nav>

      <!-- Sidebar Footer: NPC COR Seal -->
      <div
        class="shrink-0 border-t border-brand-800/70 p-4"
        :class="{ 'lg:p-2.5': isSidebarCollapsed }"
      >
        <div
          class="flex items-center gap-3"
          :class="{ 'lg:justify-center': isSidebarCollapsed }"
          title="National Privacy Commission DPO/DPS Seal of Registration"
        >
          <img
            src="/images/CORSeal-2026.png"
            alt="National Privacy Commission DPO/DPS Seal of Registration"
            class="h-20 w-auto shrink-0 object-contain transition-all"
            :class="{ 'lg:h-12': isSidebarCollapsed }"
          />
          <div class="min-w-0" :class="{ 'lg:hidden': isSidebarCollapsed }">
            <p class="truncate text-xs font-semibold text-white">
              NPC DPO / DPS
            </p>
            <p class="mt-0.5 truncate text-[11px] text-brand-200">
              Data Privacy Registered
            </p>
            <p class="mt-0.5 truncate text-[10px] text-brand-300">
              Valid until 08 July 2026
            </p>
          </div>
        </div>
      </div>
    </aside>

    <!-- Main Area -->
    <div
      class="flex min-h-screen flex-col print:pl-0"
      :class="isSidebarCollapsed ? 'lg:pl-20' : 'lg:pl-64'"
    >
      <!-- Topbar -->
      <header class="print:hidden sticky top-0 z-20 flex h-16 shrink-0 items-center justify-between gap-3 border-b border-slate-200/90 bg-white/90 px-4 backdrop-blur-md sm:px-6">
        <div class="flex min-w-0 items-center gap-3">
          <button
            type="button"
            class="hidden shrink-0 rounded-lg border border-slate-200 bg-white p-2 text-slate-600 transition hover:bg-slate-50 hover:text-brand-700 lg:inline-flex"
            :aria-label="isSidebarCollapsed ? 'Expand sidebar' : 'Collapse sidebar'"
            :aria-expanded="!isSidebarCollapsed"
            @click="isSidebarCollapsed = !isSidebarCollapsed"
          >
            <ChevronRight v-if="isSidebarCollapsed" :size="18" />
            <ChevronLeft v-else :size="18" />
          </button>

          <!-- Mobile Menu Button -->
          <button
            type="button"
            class="shrink-0 rounded-lg border border-slate-200 bg-white p-2 text-slate-600 transition hover:bg-slate-50 hover:text-brand-700 lg:hidden"
            aria-label="Open navigation menu"
            :aria-expanded="isMobileMenuOpen"
            @click="isMobileMenuOpen = !isMobileMenuOpen"
          >
            <Menu v-if="!isMobileMenuOpen" :size="20" />
            <X v-else :size="20" />
          </button>

          <div class="hidden shrink-0 items-center gap-1.5 sm:flex">
            <img
              src="/images/doh-logo.png"
              alt="Department of Health logo"
              class="h-8 w-8 rounded-full bg-white p-0.5 object-contain ring-1 ring-slate-200"
            />
            <img
              src="/images/PROCUREMENT%20LOGO.png"
              alt="DRMC Procurement Office logo"
              class="h-8 w-8 rounded-full bg-white p-0.5 object-contain ring-1 ring-slate-200"
            />
          </div>

          <div class="min-w-0">
            <p class="truncate text-xs font-semibold text-slate-900 sm:text-sm">
              Procurement Records and Monitoring System
            </p>
            <p class="truncate text-[11px] text-slate-600">
              Davao Regional Medical Center · Department of Health
            </p>
          </div>
        </div>

        <div class="flex shrink-0 items-center gap-2 sm:gap-3.5">
          <!-- Notifications Shortcut -->
          <RouterLink
            v-if="isUnitHead || isProcurementStaff || isPbdcUser || isAppApproverRole"
            :to="notificationTargetRoute"
            class="relative rounded-xl border border-transparent p-2 text-slate-500 transition hover:border-slate-200 hover:bg-slate-50 hover:text-brand-700"
            aria-label="Pending workflow notifications"
          >
            <Bell :size="19" />
            <span
              v-if="totalPendingAlerts > 0"
              class="absolute right-1.5 top-1.5 h-2 w-2 rounded-full bg-amber-500 ring-2 ring-white"
            />
          </RouterLink>

          <div class="hidden h-6 w-px bg-slate-200 sm:block" />

          <!-- User Profile Chip -->
          <div class="flex items-center gap-2.5 rounded-xl border border-slate-200/80 bg-slate-50/70 py-1.5 pl-3 pr-1.5">
            <div class="hidden text-right md:block">
              <p class="max-w-44 truncate text-xs font-semibold text-slate-900">
                {{ currentUser?.fullName }}
              </p>
              <p class="max-w-44 truncate text-[11px] text-slate-500">
                {{ currentUser?.roleNames?.join(', ') }}
              </p>
            </div>

            <div class="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-brand-700 text-xs font-bold text-white shadow-2xs">
              {{ userInitials }}
            </div>
          </div>

          <!-- Logout -->
          <button
            type="button"
            class="inline-flex items-center gap-1.5 rounded-xl border border-slate-200 bg-white px-2.5 py-2 text-xs font-semibold text-slate-600 transition hover:border-red-200 hover:bg-red-50 hover:text-red-700 sm:px-3"
            aria-label="Logout"
            @click="handleLogout"
          >
            <LogOut :size="15" />
            <span class="hidden sm:inline">Logout</span>
          </button>
        </div>
      </header>

      <!-- Page Content -->
      <main id="main-content" tabindex="-1" class="min-w-0 flex-1 p-4 focus:outline-none sm:p-6">
        <RouterView />
      </main>
    </div>
  </div>
</template>

<style scoped>
.fade-enter-active,
.fade-leave-active {
  transition: opacity 0.2s ease;
}

.fade-enter-from,
.fade-leave-to {
  opacity: 0;
}
</style>