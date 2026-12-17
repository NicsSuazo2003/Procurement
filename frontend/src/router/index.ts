
import { createRouter, createWebHistory } from 'vue-router'

import MainLayout from '@/app/layouts/MainLayout.vue'
import LoginView from '@/features/auth/views/LoginView.vue'
import CatalogueItemsView from '@/features/catalogue-management/views/CatalogueItemsView.vue'

import DashboardView from '@/features/dashboard/views/DashboardView.vue'
import PPMPListView from '@/features/ppmp-app/views/PPMPListView.vue'
import ProcurementProjectsView from '@/features/procurement-projects/views/ProcurementProjectsView.vue'
import CreatePPMPView from '@/features/ppmp-app/views/CreatePPMPView.vue'
import PPMPDetailsView from '@/features/ppmp-app/views/PPMPDetailsView.vue'
import ProcurementPPMPReviewView from '@/features/ppmp-app/views/ProcurementPPMPReviewView.vue'
import ProcurementEditPPMPView from '@/features/ppmp-app/views/ProcurementEditPPMPView.vue'
import UnitHeadApprovalQueueView from '@/features/ppmp-app/views/UnitHeadApprovalQueueView.vue'
import ManagePreferredCategoriesView from '@/features/ppmp-app/views/ManagePreferredCategoriesView.vue'
import MyTeamsView from '@/features/ppmp-app/views/MyTeamsView.vue'
import APPManagementView from '@/features/app-planning/views/APPManagementView.vue'
import PlanningLifecycleView from '@/features/planning-lifecycle/views/PlanningLifecycleView.vue'
import PlanningSetupView from '@/features/planning-lifecycle/views/PlanningSetupView.vue'
import PurchaseRequestsView from '@/features/purchase-requests/views/PurchaseRequestsView.vue'
import ProcurementExecutionView from '@/features/procurement-execution/views/ProcurementExecutionView.vue'

import { useAuthStore } from '@/stores/auth'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),

  routes: [
    {
      path: '/login',
      name: 'login',
      component: LoginView,
      meta: {
        requiresAuth: false,
      },
    },

    {
      path: '/',
      component: MainLayout,
      children: [
        {
          path: '',
          redirect: '/dashboard',
        },
        {
          path: 'dashboard',
          name: 'dashboard',
          component: DashboardView,
        },
        {
          path: 'ppmp',
          name: 'ppmp',
          component: PPMPListView,
          meta: {
            roles: ['End-user', 'Unit Head', 'Procurement Staff', 'System Administrator'],
          },
        },
        {
          path: 'ppmp/create/:id?',
          name: 'ppmp-create',
          component: CreatePPMPView,
          meta: {
            roles: ['End-user', 'System Administrator'],
          },
        },
        {
          path: 'ppmp/:id/revise',
          name: 'ppmp-revise',
          component: ProcurementEditPPMPView,
          meta: {
            roles: ['End-user'],
          },
        },
        {
          path: 'ppmp/:id',
          name: 'ppmp-details',
          component: PPMPDetailsView,
        },
        {
          path: 'procurement-review',
          name: 'procurement-review',
          component: ProcurementPPMPReviewView,
          meta: {
            roles: ['Procurement Staff'],
          },
        },
        {
          path: 'procurement-review/:id/edit',
          name: 'procurement-edit-ppmp',
          component: ProcurementEditPPMPView,
          meta: {
            roles: ['Procurement Staff'],
          },
        },
        {
  path: 'catalogue/items',
  name: 'catalogue-items',
  component: CatalogueItemsView,
  meta: {
    roles: ['Procurement Staff', 'System Administrator'],
  },
},
        {
          path: 'planning-setup',
          name: 'planning-setup',
          component: PlanningSetupView,
          meta: {
            roles: ['Procurement Staff', 'System Administrator'],
          },
        },
        {
          path: 'procurement-projects',
          name: 'procurement-projects',
          component: ProcurementProjectsView,
          meta: {
            roles: [
              'Procurement Staff',
              'Bids and Awards Committee Secretariat',
              'Bids and Awards Committee Chairperson',
              'BAC',
              'System Administrator',
            ],
          },
        },
        {
          path: 'procurement-projects/:id',
          name: 'procurement-project-detail',
          component: ProcurementProjectsView,
          meta: {
            roles: [
              'Procurement Staff',
              'Bids and Awards Committee Secretariat',
              'Bids and Awards Committee Chairperson',
              'BAC',
              'System Administrator',
            ],
          },
        },
        {
          path: 'procurement-execution',
          name: 'procurement-execution',
          component: ProcurementExecutionView,
          meta: {
            roles: [
              'Procurement Staff',
              'Bids and Awards Committee Secretariat',
              'Bids and Awards Committee Chairperson',
              'BAC',
              'Head of the Procuring Entity',
              'Medical Center Chief',
              'System Administrator',
            ],
          },
        },
        {
          path: 'procurement-execution/:id',
          name: 'procurement-execution-detail',
          component: ProcurementExecutionView,
          meta: {
            roles: [
              'Procurement Staff',
              'Bids and Awards Committee Secretariat',
              'Bids and Awards Committee Chairperson',
              'BAC',
              'Head of the Procuring Entity',
              'Medical Center Chief',
              'System Administrator',
            ],
          },
        },
        {
          path: 'app',
          name: 'app-management',
          component: APPManagementView,
          meta: {
            roles: [
              'Procurement Staff',
              'System Administrator',
              'Bids and Awards Committee Secretariat',
              'Chief Administrative Officer',
              'Bids and Awards Committee Chairperson',
              'BAC',
              'Head of the Procuring Entity',
              'Medical Center Chief',
            ],
          },
        },
        {
          path: 'app/:id',
          name: 'app-detail',
          component: APPManagementView,
          meta: {
            roles: [
              'Procurement Staff',
              'System Administrator',
              'Bids and Awards Committee Secretariat',
              'Chief Administrative Officer',
              'Bids and Awards Committee Chairperson',
              'BAC',
              'Head of the Procuring Entity',
              'Medical Center Chief',
            ],
          },
        },
        {
          path: 'purchase-requests',
          name: 'purchase-requests',
          component: PurchaseRequestsView,
          meta: {
            roles: [
              'End-user',
              'Unit Head',
              'PBDC',
              'Chief Administrative Officer',
              'Head of the Procuring Entity',
              'Medical Center Chief',
              'Procurement Staff',
              'Bids and Awards Committee Secretariat',
              'System Administrator',
            ],
          },
        },
        {
          path: 'purchase-requests/:id',
          name: 'purchase-request-detail',
          component: PurchaseRequestsView,
          meta: {
            roles: [
              'End-user',
              'Unit Head',
              'PBDC',
              'Chief Administrative Officer',
              'Head of the Procuring Entity',
              'Medical Center Chief',
              'Procurement Staff',
              'Bids and Awards Committee Secretariat',
              'System Administrator',
            ],
          },
        },
        {
          path: 'planning-lifecycle',
          name: 'planning-lifecycle',
          component: PlanningLifecycleView,
          meta: {
            roles: [
              'PBDC',
              'Procurement Staff',
              'System Administrator',
              'Bids and Awards Committee Secretariat',
              'Chief Administrative Officer',
              'Bids and Awards Committee Chairperson',
              'Head of the Procuring Entity',
              'BAC',
              'Medical Center Chief',
            ],
          },
        },
        {
          path: 'unit-head/ppmp-approvals',
          name: 'unit-head-ppmp-approvals',
          component: UnitHeadApprovalQueueView,
          meta: {
            roles: ['Unit Head'],
          },
        },
        {
  path: 'ppmp/preferences',
  name: 'ppmp-preferences',
  component: ManagePreferredCategoriesView,
  meta: {
    roles: ['End-user'],
  },
},
        {
          path: 'ppmp/teams',
          name: 'ppmp-teams',
          component: MyTeamsView,
          meta: {
            roles: ['Unit PPMP Coordinator', 'System Administrator', 'End-user'],
          },
        },
      ],
    },
  ],
})

router.beforeEach((to) => {
  const authStore = useAuthStore()

  const isPublicRoute = to.matched.some(
    record => record.meta.requiresAuth === false,
  )

  if (!authStore.isAuthenticated && !isPublicRoute) {
    return {
      name: 'login',
      query: {
        redirect: to.fullPath,
      },
    }
  }

  if (authStore.isAuthenticated && to.name === 'login') {
    return { name: 'dashboard' }
  }

  if (authStore.isAuthenticated) {
    const requiredRoles = to.matched.flatMap(record => {
      const roles = record.meta.roles

      return Array.isArray(roles)
        ? roles as string[]
        : []
    })

    if (
      requiredRoles.length > 0 &&
      !authStore.hasAnyRole(requiredRoles)
    ) {
      return { name: 'dashboard' }
    }
  }

  return true
})

const ROUTE_TITLES: Record<string, string> = {
  login: 'Sign In',
  dashboard: 'Dashboard',
  ppmp: 'PPMP Submissions',
  'ppmp-create': 'Create PPMP',
  'ppmp-revise': 'Revise PPMP',
  'ppmp-details': 'PPMP Details',
  'procurement-review': 'Procurement Review',
  'procurement-edit-ppmp': 'Edit PPMP',
  'catalogue-items': 'Catalogue Management',
  'planning-setup': 'Planning Year Setup',
  'procurement-projects': 'Procurement Projects',
  'app-management': 'Annual Procurement Plans',
  'app-detail': 'APP Details',
  'purchase-requests': 'Purchase Requests (PR)',
  'purchase-request-detail': 'Purchase Request Details',
  'planning-lifecycle': 'PBDC Reconciliation',
  'unit-head-ppmp-approvals': 'Unit Head Approval Queue',
  'ppmp-preferences': 'Preferred Categories',
  'ppmp-teams': 'Unit Teams',
}

router.afterEach((to) => {
  const pageTitle = typeof to.name === 'string' ? ROUTE_TITLES[to.name] : undefined
  document.title = pageTitle
    ? `${pageTitle} · DRMC Procurement System`
    : 'DRMC Procurement System'
})

export default router
