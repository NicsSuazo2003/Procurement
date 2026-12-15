<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import {
  FileText,
  Upload,
  Download,
  Trash2,
  CheckCircle2,
  ChevronDown,
  Save,
  ClipboardCheck,
} from '@lucide/vue'

import { useAuthStore } from '@/stores/auth'
import { ppmpApiService } from '../services/ppmpApiService'
import { formatDatePH, formatPHP } from '@/shared/utilities/ppmpUiHelpers'
import type {
  MarketScopingResultStatus,
  PPMPDetailApi,
  PPMPDocumentApi,
  PPMPMarketScopingApi,
  UpsertPPMPMarketScopingRequest,
} from '../models/ppmp-api.types'

const props = defineProps<{
  ppmp: PPMPDetailApi
}>()

const emit = defineEmits<{
  'market-scoping-saved': [scoping: PPMPMarketScopingApi]
  'document-uploaded': [document: PPMPDocumentApi]
  'document-deleted': [documentId: number]
}>()

const authStore = useAuthStore()
const isEndUser = computed(() => authStore.hasRole('End-user'))
const isUnitHead = computed(() => authStore.hasRole('Unit Head'))
const isProcurementStaff = computed(() => authStore.hasRole('Procurement Staff'))

const canEditMarketScoping = computed(() => {
  const status = props.ppmp.status
  if (isProcurementStaff.value) {
    return status === 'Under Review' || status === 'Updated' || status === 'Returned by PBDC'
  }
  if (isUnitHead.value) {
    return status === 'For Unit Head Approval'
  }
  if (isEndUser.value) {
    return (
      status === 'Draft' ||
      status === 'Returned by Unit Head' ||
      status === 'Returned by PBDC'
    )
  }
  return false
})

const canManageDocuments = computed(() => {
  const status = props.ppmp.status
  if (isProcurementStaff.value) {
    return status === 'Under Review' || status === 'Updated' || status === 'Returned by PBDC'
  }
  if (isEndUser.value) {
    return (
      status === 'Draft' ||
      status === 'Returned by Unit Head' ||
      status === 'Returned by PBDC'
    )
  }
  return false
})

const isScopingOpen = ref(false)
const isSavingScoping = ref(false)
const scopingError = ref('')
const scopingSuccess = ref('')

const isUploading = ref(false)
const deletingDocId = ref<number | null>(null)
const docError = ref('')
const docSuccess = ref('')

const DOCUMENT_TYPES = [
  'Market Scoping Checklist',
  'Technical Specifications',
  'Scope of Work (SOW) / Terms of Reference (TOR)',
  'Canvass Request / Quotations (DRMC-QR-104)',
  'Emergency Purchase Justification (HOP-QR-PRO-093)',
  'Direct Contract Justification (HOP-QR-PRO-094)',
  'Other Supporting Document',
] as const

const selectedDocType = ref<string>(DOCUMENT_TYPES[0])
const selectedItemId = ref<number | null>(null)
const docRemarks = ref('')
const selectedFile = ref<File | null>(null)
const fileInputRef = ref<HTMLInputElement | null>(null)

function buildInitialScopingForm(ppmp: PPMPDetailApi): UpsertPPMPMarketScopingRequest {
  const existing = ppmp.marketScoping
  if (existing) {
    return {
      projectName: existing.projectName,
      estimatedBudget: existing.estimatedBudget,
      periodFrom: existing.periodFrom,
      periodTo: existing.periodTo,
      expectedDeliveryDate: existing.expectedDeliveryDate,
      representativeName: existing.representativeName,
      representativeDesignation: existing.representativeDesignation,
      activityConsultations: existing.activityConsultations,
      activitySummitsFora: existing.activitySummitsFora,
      activityTechnicalReports: existing.activityTechnicalReports,
      activityBrochuresPublications: existing.activityBrochuresPublications,
      activityPriceSourcing: existing.activityPriceSourcing,
      activityPhilGepsWebsite: existing.activityPhilGepsWebsite,
      activityOther: existing.activityOther,
      activityOtherText: existing.activityOtherText,
      costEstimateStatus: existing.costEstimateStatus,
      costEstimateRecommendation: existing.costEstimateRecommendation,
      designSpecStatus: existing.designSpecStatus,
      designSpecRecommendation: existing.designSpecRecommendation,
      technicalCriteriaStatus: existing.technicalCriteriaStatus,
      technicalCriteriaRecommendation: existing.technicalCriteriaRecommendation,
      deliveryLeadTimeStatus: existing.deliveryLeadTimeStatus,
      deliveryLeadTimeRecommendation: existing.deliveryLeadTimeRecommendation,
      storageWarehousingStatus: existing.storageWarehousingStatus,
      storageWarehousingRecommendation: existing.storageWarehousingRecommendation,
      identifiedRisksStatus: existing.identifiedRisksStatus,
      identifiedRisksRecommendation: existing.identifiedRisksRecommendation,
    }
  }

  return {
    projectName: `${ppmp.endUserUnitName || ppmp.departmentName} FY ${ppmp.planningYear} PPMP`,
    estimatedBudget: ppmp.estimatedBudget,
    periodFrom: '',
    periodTo: '',
    expectedDeliveryDate: '',
    representativeName: ppmp.createdByName || authStore.user?.fullName || '',
    representativeDesignation: ppmp.createdByPosition || authStore.user?.position || '',
    activityConsultations: false,
    activitySummitsFora: false,
    activityTechnicalReports: false,
    activityBrochuresPublications: false,
    activityPriceSourcing: false,
    activityPhilGepsWebsite: false,
    activityOther: false,
    activityOtherText: '',
    costEstimateStatus: 'Yes',
    costEstimateRecommendation: '',
    designSpecStatus: 'Yes',
    designSpecRecommendation: '',
    technicalCriteriaStatus: 'Yes',
    technicalCriteriaRecommendation: '',
    deliveryLeadTimeStatus: 'Yes',
    deliveryLeadTimeRecommendation: '',
    storageWarehousingStatus: 'Not Applicable',
    storageWarehousingRecommendation: '',
    identifiedRisksStatus: 'No',
    identifiedRisksRecommendation: '',
  }
}

const scopingForm = ref<UpsertPPMPMarketScopingRequest>(buildInitialScopingForm(props.ppmp))

watch(
  () => props.ppmp,
  (next) => {
    scopingForm.value = buildInitialScopingForm(next)
  },
  { deep: false },
)

const ACTIVITIES: Array<{
  key: keyof Pick<
    UpsertPPMPMarketScopingRequest,
    | 'activityConsultations'
    | 'activitySummitsFora'
    | 'activityTechnicalReports'
    | 'activityBrochuresPublications'
    | 'activityPriceSourcing'
    | 'activityPhilGepsWebsite'
    | 'activityOther'
  >
  label: string
  documentation: string
}> = [
  {
    key: 'activityConsultations',
    label: 'Consultations with suppliers / contractors / consultants / professional associations or industry groups',
    documentation: 'Highlights of consultations or meetings / Proof of attendance / Reports / Summaries / Price quotations / Canvass sheets / Market Analysis Report',
  },
  {
    key: 'activitySummitsFora',
    label: 'Participation in summits, fora, or conferences',
    documentation: 'Highlights of consultations or meetings / Proof of attendance / Reports',
  },
  {
    key: 'activityTechnicalReports',
    label: 'Review of technical, financial, or market/scientific reports',
    documentation: 'Reports / Summaries / Screenshots / Brochures / Publications / Market Analysis Report / Online Product Reviews',
  },
  {
    key: 'activityBrochuresPublications',
    label: 'Review of product or service brochures, marketing materials, industry journals and publications',
    documentation: 'Reports / Summaries / Screenshots / Brochures / Publications / Online Product Reviews',
  },
  {
    key: 'activityPriceSourcing',
    label: 'Price sourcing for quotations or cost estimates from suppliers, contractors, or consultants',
    documentation: 'Price quotations / Canvass sheets / Online Product Reviews',
  },
  {
    key: 'activityPhilGepsWebsite',
    label: 'Use of data from PhilGEPS or agency websites',
    documentation: 'Reports / Summaries / Screenshots / Price quotations / Canvass sheets / PhilGEPS Postings / Online Product Reviews',
  },
  {
    key: 'activityOther',
    label: 'Other analogous market scoping activity/ies undertaken',
    documentation: 'Attach supporting documentation below as applicable.',
  },
]

const RESULTS_PARAMETERS: Array<{
  statusKey: keyof Pick<
    UpsertPPMPMarketScopingRequest,
    | 'costEstimateStatus'
    | 'designSpecStatus'
    | 'technicalCriteriaStatus'
    | 'deliveryLeadTimeStatus'
    | 'storageWarehousingStatus'
    | 'identifiedRisksStatus'
  >
  recKey: keyof Pick<
    UpsertPPMPMarketScopingRequest,
    | 'costEstimateRecommendation'
    | 'designSpecRecommendation'
    | 'technicalCriteriaRecommendation'
    | 'deliveryLeadTimeRecommendation'
    | 'storageWarehousingRecommendation'
    | 'identifiedRisksRecommendation'
  >
  title: string
  prompt: string
}> = [
  {
    statusKey: 'costEstimateStatus',
    recKey: 'costEstimateRecommendation',
    title: 'Project Cost Estimate',
    prompt: 'Does the cost estimate align with current market prices?',
  },
  {
    statusKey: 'designSpecStatus',
    recKey: 'designSpecRecommendation',
    title: 'Project Design and Specification',
    prompt: 'Do available suppliers meet technical and financial requirements?',
  },
  {
    statusKey: 'technicalCriteriaStatus',
    recKey: 'technicalCriteriaRecommendation',
    title: 'Technical Criteria',
    prompt: 'Does the market support the proposed technical requirements?',
  },
  {
    statusKey: 'deliveryLeadTimeStatus',
    recKey: 'deliveryLeadTimeRecommendation',
    title: 'Delivery Lead Time',
    prompt: 'Are the timelines for delivery feasible?',
  },
  {
    statusKey: 'storageWarehousingStatus',
    recKey: 'storageWarehousingRecommendation',
    title: 'Storage and Warehousing Requirements',
    prompt: 'Can storage/warehousing needs be met (temperature, humidity, handling)?',
  },
  {
    statusKey: 'identifiedRisksStatus',
    recKey: 'identifiedRisksRecommendation',
    title: 'Identified Risk/s',
    prompt: 'Were any market risks identified (e.g., limited suppliers, price volatility)?',
  },
]

const STATUS_OPTIONS: MarketScopingResultStatus[] = ['Yes', 'No', 'Not Applicable']

async function saveMarketScoping(): Promise<void> {
  if (!canEditMarketScoping.value || isSavingScoping.value) return
  scopingError.value = ''
  scopingSuccess.value = ''
  isSavingScoping.value = true

  try {
    const saved = await ppmpApiService.upsertMarketScoping(props.ppmp.ppmpId, scopingForm.value)
    emit('market-scoping-saved', saved)
    scopingSuccess.value = isUnitHead.value
      ? 'Market Scoping Form approved and saved.'
      : 'RA 12009 Sec. 10 Market Scoping Form saved.'
  } catch (error) {
    scopingError.value =
      error instanceof Error ? error.message : 'Unable to save Market Scoping Form.'
  } finally {
    isSavingScoping.value = false
  }
}

function handleFileChange(event: Event): void {
  const input = event.target as HTMLInputElement
  selectedFile.value = input.files?.[0] ?? null
  docError.value = ''
}

async function uploadSelectedDocument(): Promise<void> {
  if (!canManageDocuments.value || !selectedFile.value || isUploading.value) return
  docError.value = ''
  docSuccess.value = ''
  isUploading.value = true

  try {
    const uploaded = await ppmpApiService.uploadDocument(props.ppmp.ppmpId, {
      file: selectedFile.value,
      documentType: selectedDocType.value,
      ppmpItemId: selectedItemId.value,
      remarks: docRemarks.value,
    })
    emit('document-uploaded', uploaded)
    docSuccess.value = `Uploaded "${uploaded.fileName}".`
    selectedFile.value = null
    docRemarks.value = ''
    selectedItemId.value = null
    if (fileInputRef.value) {
      fileInputRef.value.value = ''
    }
  } catch (error) {
    docError.value =
      error instanceof Error ? error.message : 'Unable to upload supporting document.'
  } finally {
    isUploading.value = false
  }
}

async function downloadDoc(doc: PPMPDocumentApi): Promise<void> {
  docError.value = ''
  try {
    await ppmpApiService.downloadDocument(props.ppmp.ppmpId, doc.ppmpDocumentId, doc.fileName)
  } catch (error) {
    docError.value =
      error instanceof Error ? error.message : 'Unable to download supporting document.'
  }
}

async function deleteDoc(doc: PPMPDocumentApi): Promise<void> {
  if (!canManageDocuments.value || deletingDocId.value) return
  docError.value = ''
  docSuccess.value = ''
  deletingDocId.value = doc.ppmpDocumentId

  try {
    await ppmpApiService.deleteDocument(props.ppmp.ppmpId, doc.ppmpDocumentId)
    emit('document-deleted', doc.ppmpDocumentId)
    docSuccess.value = `Removed "${doc.fileName}".`
  } catch (error) {
    docError.value =
      error instanceof Error ? error.message : 'Unable to remove supporting document.'
  } finally {
    deletingDocId.value = null
  }
}

function formatFileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(2)} MB`
}

function getItemLabel(ppmpItemId: number | null): string | null {
  if (!ppmpItemId) return null
  const found = props.ppmp.items.find(item => item.ppmpItemId === ppmpItemId)
  return found ? (found.generalDescriptionAndObjective || found.itemDescription) : null
}
</script>

<template>
  <div class="print:hidden space-y-6">
    <!-- RA 12009 SEC. 10 MARKET SCOPING FORM -->
    <section class="drmc-card overflow-hidden">
      <button
        type="button"
        class="flex w-full items-center justify-between gap-4 px-6 py-4 text-left transition hover:bg-slate-50/70"
        :aria-expanded="isScopingOpen"
        @click="isScopingOpen = !isScopingOpen"
      >
        <div class="flex items-center gap-3">
          <div class="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-brand-50 text-brand-700 ring-1 ring-inset ring-brand-600/20">
            <ClipboardCheck :size="19" aria-hidden="true" />
          </div>
          <div>
            <div class="flex flex-wrap items-center gap-2">
              <h2 class="text-base font-semibold text-slate-900">
                RA 12009 Sec. 10 Market Scoping Form
              </h2>
              <span
                v-if="ppmp.marketScoping"
                class="inline-flex items-center gap-1 rounded-full bg-emerald-50 px-2.5 py-0.5 text-xs font-semibold text-emerald-700 ring-1 ring-inset ring-emerald-600/20"
              >
                <CheckCircle2 :size="12" aria-hidden="true" />
                {{ ppmp.marketScoping.approvedAt ? 'Approved' : 'Recorded' }}
              </span>
              <span
                v-else
                class="inline-flex items-center rounded-full bg-amber-50 px-2.5 py-0.5 text-xs font-semibold text-amber-800 ring-1 ring-inset ring-amber-600/20"
              >
                Not yet encoded
              </span>
            </div>
            <p class="mt-0.5 text-xs text-slate-500">
              Document market scoping activities and Sec. 10.4 feasibility parameters supporting this PPMP.
            </p>
          </div>
        </div>

        <ChevronDown
          :size="18"
          aria-hidden="true"
          class="shrink-0 text-slate-400 transition-transform duration-200"
          :class="{ 'rotate-180': isScopingOpen }"
        />
      </button>

      <div v-if="isScopingOpen" class="border-t border-slate-200/80 p-6 space-y-6">
        <div
          v-if="scopingSuccess"
          role="status"
          aria-live="polite"
          class="rounded-xl border border-emerald-200 bg-emerald-50 p-3.5 text-sm font-medium text-emerald-900"
        >
          {{ scopingSuccess }}
        </div>
        <div
          v-if="scopingError"
          role="alert"
          class="rounded-xl border border-red-200 bg-red-50 p-3.5 text-sm font-medium text-red-800"
        >
          {{ scopingError }}
        </div>

        <!-- AGENCY & PROJECT OVERVIEW -->
        <div class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          <div class="sm:col-span-2 lg:col-span-3">
            <label class="text-xs font-semibold text-slate-700">
              Project Name
              <input
                v-model="scopingForm.projectName"
                type="text"
                :disabled="!canEditMarketScoping"
                class="drmc-input mt-1.5 disabled:bg-slate-50"
              />
            </label>
          </div>

          <label class="text-xs font-semibold text-slate-700">
            Estimated Budget (PhP)
            <input
              v-model.number="scopingForm.estimatedBudget"
              type="number"
              min="0"
              step="0.01"
              :disabled="!canEditMarketScoping"
              class="drmc-input mt-1.5 disabled:bg-slate-50"
            />
          </label>

          <label class="text-xs font-semibold text-slate-700">
            Period of Market Scoping — From (mm/yyyy)
            <input
              v-model="scopingForm.periodFrom"
              type="text"
              placeholder="e.g., 01/2026"
              :disabled="!canEditMarketScoping"
              class="drmc-input mt-1.5 disabled:bg-slate-50"
            />
          </label>

          <label class="text-xs font-semibold text-slate-700">
            Period of Market Scoping — To (mm/yyyy)
            <input
              v-model="scopingForm.periodTo"
              type="text"
              placeholder="e.g., 02/2026"
              :disabled="!canEditMarketScoping"
              class="drmc-input mt-1.5 disabled:bg-slate-50"
            />
          </label>

          <label class="text-xs font-semibold text-slate-700">
            Expected Date of Delivery (mm/yyyy)
            <input
              v-model="scopingForm.expectedDeliveryDate"
              type="text"
              placeholder="e.g., 06/2026"
              :disabled="!canEditMarketScoping"
              class="drmc-input mt-1.5 disabled:bg-slate-50"
            />
          </label>

          <label class="text-xs font-semibold text-slate-700">
            Name of Representative
            <input
              v-model="scopingForm.representativeName"
              type="text"
              :disabled="!canEditMarketScoping"
              class="drmc-input mt-1.5 disabled:bg-slate-50"
            />
          </label>

          <label class="text-xs font-semibold text-slate-700">
            Designation of Representative
            <input
              v-model="scopingForm.representativeDesignation"
              type="text"
              :disabled="!canEditMarketScoping"
              class="drmc-input mt-1.5 disabled:bg-slate-50"
            />
          </label>
        </div>

        <!-- MARKET SCOPING ACTIVITIES CONDUCTED -->
        <div class="space-y-3">
          <div>
            <h3 class="text-xs font-bold uppercase tracking-wider text-slate-700">
              Market Scoping Activity/ies Conducted (RA 12009 Sec. 10)
            </h3>
            <p class="mt-0.5 text-xs text-slate-500">
              Check all activities undertaken and upload matching supporting documents below.
            </p>
          </div>

          <div class="divide-y divide-slate-200/80 rounded-xl border border-slate-200">
            <label
              v-for="activity in ACTIVITIES"
              :key="activity.key"
              class="flex cursor-pointer items-start gap-3 p-3.5 transition hover:bg-slate-50/70"
            >
              <input
                v-model="scopingForm[activity.key]"
                type="checkbox"
                :disabled="!canEditMarketScoping"
                class="mt-0.5 h-4 w-4 rounded border-slate-300 text-brand-700"
              />
              <div class="min-w-0 flex-1 text-xs">
                <p class="font-semibold text-slate-900">{{ activity.label }}</p>
                <p class="mt-0.5 text-slate-500">Docs: {{ activity.documentation }}</p>
                <input
                  v-if="activity.key === 'activityOther' && scopingForm.activityOther"
                  v-model="scopingForm.activityOtherText"
                  type="text"
                  placeholder="Specify other market scoping activity..."
                  :disabled="!canEditMarketScoping"
                  class="drmc-input mt-2 text-xs disabled:bg-slate-50"
                />
              </div>
            </label>
          </div>
        </div>

        <!-- MARKET SCOPING RESULTS (SEC. 10.4) -->
        <div class="space-y-3">
          <h3 class="text-xs font-bold uppercase tracking-wider text-slate-700">
            Market Scoping Results (RA 12009 IRR Sec. 10.4)
          </h3>

          <div class="overflow-x-auto rounded-xl border border-slate-200">
            <table class="w-full text-left text-xs">
              <thead class="border-b border-slate-200 bg-slate-50 text-[11px] font-semibold uppercase tracking-wider text-slate-600">
                <tr>
                  <th class="px-4 py-3">Parameter</th>
                  <th class="w-44 px-4 py-3">Considered?</th>
                  <th class="px-4 py-3">Recommendations Based on Market Scoping</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-slate-100">
                <tr v-for="param in RESULTS_PARAMETERS" :key="param.statusKey">
                  <td class="px-4 py-3 align-top">
                    <p class="font-semibold text-slate-900">{{ param.title }}</p>
                    <p class="mt-0.5 text-slate-500">{{ param.prompt }}</p>
                  </td>
                  <td class="px-4 py-3 align-top">
                    <select
                      v-model="scopingForm[param.statusKey]"
                      :disabled="!canEditMarketScoping"
                      class="drmc-input text-xs disabled:bg-slate-50"
                    >
                      <option v-for="opt in STATUS_OPTIONS" :key="opt" :value="opt">
                        {{ opt }}
                      </option>
                    </select>
                  </td>
                  <td class="px-4 py-3 align-top">
                    <textarea
                      v-model="scopingForm[param.recKey]"
                      rows="2"
                      :disabled="!canEditMarketScoping"
                      placeholder="Enter findings or recommendations..."
                      class="drmc-input text-xs disabled:bg-slate-50"
                    />
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

        <!-- SIGNATORIES & SAVE -->
        <div class="flex flex-wrap items-center justify-between gap-4 border-t border-slate-200/80 pt-4">
          <div class="flex flex-wrap gap-6 text-xs text-slate-600">
            <div>
              <span class="font-semibold text-slate-700">Prepared by:</span>
              {{ ppmp.marketScoping?.preparedByName || scopingForm.representativeName || '—' }}
              <span v-if="ppmp.marketScoping?.preparedAt">
                ({{ formatDatePH(ppmp.marketScoping.preparedAt) }})
              </span>
            </div>
            <div>
              <span class="font-semibold text-slate-700">Approved by:</span>
              {{ ppmp.marketScoping?.approvedByName || 'Pending Unit Head sign-off' }}
              <span v-if="ppmp.marketScoping?.approvedAt">
                ({{ formatDatePH(ppmp.marketScoping.approvedAt) }})
              </span>
            </div>
            <div>
              <span class="font-semibold text-slate-700">Budget:</span>
              {{ formatPHP(scopingForm.estimatedBudget) }}
            </div>
          </div>

          <button
            v-if="canEditMarketScoping"
            type="button"
            :disabled="isSavingScoping"
            class="drmc-btn-primary"
            @click="saveMarketScoping"
          >
            <Save :size="16" aria-hidden="true" />
            {{
              isSavingScoping
                ? 'Saving...'
                : isUnitHead
                  ? 'Approve & Save Market Scoping'
                  : 'Save Market Scoping Form'
            }}
          </button>
        </div>
      </div>
    </section>

    <!-- SUPPORTING DOCUMENT FILE UPLOADS -->
    <section class="drmc-card p-6 space-y-5">
      <div class="flex flex-wrap items-start justify-between gap-3">
        <div class="flex items-center gap-3">
          <div class="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-slate-100 text-slate-700">
            <FileText :size="19" aria-hidden="true" />
          </div>
          <div>
            <h2 class="text-base font-semibold text-slate-900">
              Supporting Document Attachments ({{ ppmp.documents?.length ?? 0 }})
            </h2>
            <p class="mt-0.5 text-xs text-slate-500">
              Upload Market Scoping Checklists, Tech Specs, SOW/TOR, Canvass sheets, or Justifications (PDF, DOCX, XLSX, PNG/JPG up to 10 MB).
            </p>
          </div>
        </div>
      </div>

      <div
        v-if="docSuccess"
        role="status"
        aria-live="polite"
        class="rounded-xl border border-emerald-200 bg-emerald-50 p-3.5 text-sm font-medium text-emerald-900"
      >
        {{ docSuccess }}
      </div>
      <div
        v-if="docError"
        role="alert"
        class="rounded-xl border border-red-200 bg-red-50 p-3.5 text-sm font-medium text-red-800"
      >
        {{ docError }}
      </div>

      <!-- UPLOAD CONTROLS -->
      <div
        v-if="canManageDocuments"
        class="grid gap-3 rounded-xl border border-slate-200/80 bg-slate-50/70 p-4 sm:grid-cols-2 lg:grid-cols-4"
      >
        <label class="text-xs font-semibold text-slate-700">
          Document Type
          <select v-model="selectedDocType" class="drmc-input mt-1.5 text-xs">
            <option v-for="docType in DOCUMENT_TYPES" :key="docType" :value="docType">
              {{ docType }}
            </option>
          </select>
        </label>

        <label class="text-xs font-semibold text-slate-700">
          Related PPMP Item (Optional)
          <select v-model="selectedItemId" class="drmc-input mt-1.5 text-xs">
            <option :value="null">Whole PPMP</option>
            <option
              v-for="item in ppmp.items"
              :key="item.ppmpItemId"
              :value="item.ppmpItemId"
            >
              {{ item.generalDescriptionAndObjective || item.itemDescription }}
            </option>
          </select>
        </label>

        <label class="text-xs font-semibold text-slate-700">
          Remarks (Optional)
          <input
            v-model="docRemarks"
            type="text"
            placeholder="e.g., 3 supplier quotations"
            class="drmc-input mt-1.5 text-xs"
          />
        </label>

        <div class="flex flex-col justify-end gap-2">
          <input
            ref="fileInputRef"
            type="file"
            accept=".pdf,.doc,.docx,.xls,.xlsx,.png,.jpg,.jpeg"
            class="block w-full text-xs text-slate-600 file:mr-2 file:rounded-lg file:border file:border-slate-300 file:bg-white file:px-2.5 file:py-1.5 file:text-xs file:font-semibold file:text-slate-700 hover:file:bg-slate-50"
            @change="handleFileChange"
          />
          <button
            type="button"
            :disabled="!selectedFile || isUploading"
            class="drmc-btn-primary w-full justify-center py-2 text-xs"
            @click="uploadSelectedDocument"
          >
            <Upload :size="14" aria-hidden="true" />
            {{ isUploading ? 'Uploading...' : 'Upload Document' }}
          </button>
        </div>
      </div>

      <!-- ATTACHED FILES TABLE -->
      <div v-if="(ppmp.documents?.length ?? 0) === 0" class="rounded-xl border border-dashed border-slate-200 p-6 text-center text-xs text-slate-500">
        No supporting document files attached yet.
      </div>

      <div v-else class="overflow-x-auto rounded-xl border border-slate-200/80">
        <table class="w-full text-left text-xs">
          <thead class="border-b border-slate-200 bg-slate-50 text-[11px] font-semibold uppercase tracking-wider text-slate-600">
            <tr>
              <th class="px-4 py-3">Document Type</th>
              <th class="px-4 py-3">File Name</th>
              <th class="px-4 py-3">Linked Item</th>
              <th class="px-4 py-3">Uploaded By</th>
              <th class="px-4 py-3 text-right">Actions</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100">
            <tr v-for="doc in ppmp.documents" :key="doc.ppmpDocumentId">
              <td class="px-4 py-3 font-semibold text-slate-900">
                {{ doc.documentType }}
                <p v-if="doc.remarks" class="mt-0.5 font-normal text-slate-500">{{ doc.remarks }}</p>
              </td>
              <td class="px-4 py-3 text-slate-700">
                <span class="font-medium">{{ doc.fileName }}</span>
                <span class="ml-1.5 text-slate-400">({{ formatFileSize(doc.fileSizeBytes) }})</span>
              </td>
              <td class="px-4 py-3 text-slate-600">
                {{ getItemLabel(doc.ppmpItemId) || 'Whole PPMP' }}
              </td>
              <td class="px-4 py-3 text-slate-600">
                {{ doc.uploadedByName }} · {{ formatDatePH(doc.uploadedAt) }}
              </td>
              <td class="px-4 py-3 text-right">
                <div class="inline-flex items-center gap-2">
                  <button
                    type="button"
                    class="drmc-btn-secondary px-2.5 py-1.5 text-xs"
                    @click="downloadDoc(doc)"
                  >
                    <Download :size="13" aria-hidden="true" />
                    Download
                  </button>
                  <button
                    v-if="canManageDocuments"
                    type="button"
                    :disabled="deletingDocId === doc.ppmpDocumentId"
                    class="inline-flex items-center gap-1 rounded-lg border border-rose-200 bg-white px-2.5 py-1.5 text-xs font-semibold text-rose-700 hover:bg-rose-50 disabled:opacity-50"
                    @click="deleteDoc(doc)"
                  >
                    <Trash2 :size="13" aria-hidden="true" />
                    Remove
                  </button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>
  </div>
</template>
