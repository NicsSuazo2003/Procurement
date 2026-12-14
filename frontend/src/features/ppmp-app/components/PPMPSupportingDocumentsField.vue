<script setup lang="ts">
import { computed, ref } from 'vue'
import { FileText, Paperclip, Trash2, Upload } from '@lucide/vue'
import PPMPConfirmModal from './PPMPConfirmModal.vue'
import type { PPMPDocumentApi } from '../models/ppmp-api.types'
import type { PendingSupportingAttachment } from '../models/ppmp.types'

const SUPPORTING_DOCUMENT_CHOICES = [
  'Purchase Request',
  'Market Scoping Form',
  'Technical Specifications',
  'Justification / Letter Request',
  'Certificate of Availability of Funds',
] as const

const CUSTOM_CHOICE = '__custom__'
const MAX_FILE_SIZE_BYTES = 10 * 1024 * 1024
const ALLOWED_EXTENSIONS = new Set([
  '.pdf',
  '.doc',
  '.docx',
  '.xls',
  '.xlsx',
  '.png',
  '.jpg',
  '.jpeg',
])

const props = withDefaults(
  defineProps<{
    modelValue: string
    pendingAttachments: PendingSupportingAttachment[]
    uploadedDocuments?: PPMPDocumentApi[]
    disabled?: boolean
    required?: boolean
    label?: string
  }>(),
  {
    uploadedDocuments: () => [],
    disabled: false,
    required: false,
    label: 'Attached Supporting Documents',
  },
)

const emit = defineEmits<{
  'update:modelValue': [value: string]
  'update:pendingAttachments': [value: PendingSupportingAttachment[]]
  'remove-uploaded': [documentId: number]
}>()

const selectedChoice = ref<string>(SUPPORTING_DOCUMENT_CHOICES[0])
const customTypeInput = ref('')
const activeUploadDocType = ref<string>(SUPPORTING_DOCUMENT_CHOICES[0])
const fileInputRef = ref<HTMLInputElement | null>(null)
const fileError = ref('')
const pendingRemoveTarget = ref<
  | { kind: 'pending'; localId: string; fileName: string; documentType: string }
  | { kind: 'uploaded'; documentId: number; fileName: string; documentType: string }
  | null
>(null)

const totalAttachmentCount = computed(
  () => props.uploadedDocuments.length + props.pendingAttachments.length,
)

const activeDocumentType = computed(() => {
  if (selectedChoice.value === CUSTOM_CHOICE) {
    return customTypeInput.value.replace(/,/g, ' ').replace(/\s+/g, ' ').trim()
  }
  return selectedChoice.value
})

function syncSummary(
  nextPending: PendingSupportingAttachment[],
  nextUploaded: PPMPDocumentApi[] = props.uploadedDocuments,
): void {
  const seen = new Set<string>()
  const types: string[] = []

  for (const doc of nextUploaded) {
    const cleaned = doc.documentType.trim()
    if (!cleaned) continue
    const key = cleaned.toLowerCase()
    if (!seen.has(key)) {
      seen.add(key)
      types.push(cleaned)
    }
  }

  for (const att of nextPending) {
    const cleaned = att.documentType.trim()
    if (!cleaned) continue
    const key = cleaned.toLowerCase()
    if (!seen.has(key)) {
      seen.add(key)
      types.push(cleaned)
    }
  }

  emit('update:modelValue', types.join(', ').slice(0, 500))
}

function triggerFilePicker(documentType: string): void {
  if (props.disabled) return
  const cleaned = documentType.trim()
  if (!cleaned) {
    fileError.value = 'Please enter a document type before attaching a file.'
    return
  }

  fileError.value = ''
  activeUploadDocType.value = cleaned
  if (fileInputRef.value) {
    fileInputRef.value.value = ''
    fileInputRef.value.click()
  }
}

function handleFileSelected(event: Event): void {
  const input = event.target as HTMLInputElement
  const files = Array.from(input.files ?? [])
  if (files.length === 0) return

  fileError.value = ''
  const nextPending = [...props.pendingAttachments]

  for (const file of files) {
    const dotIndex = file.name.lastIndexOf('.')
    const ext = dotIndex >= 0 ? file.name.slice(dotIndex).toLowerCase() : ''
    if (!ALLOWED_EXTENSIONS.has(ext)) {
      fileError.value = `"${file.name}" is not supported. Please upload a PDF, Word, Excel, or Image file.`
      continue
    }

    if (file.size > MAX_FILE_SIZE_BYTES) {
      fileError.value = `"${file.name}" exceeds the 10 MB file size limit.`
      continue
    }

    nextPending.push({
      localId: `${Date.now()}-${Math.random().toString(36).slice(2, 8)}`,
      documentType: activeUploadDocType.value,
      file,
    })
  }

  emit('update:pendingAttachments', nextPending)
  syncSummary(nextPending)
  input.value = ''
}

function removePendingAttachment(localId: string): void {
  if (props.disabled) return
  const nextPending = props.pendingAttachments.filter((att) => att.localId !== localId)
  emit('update:pendingAttachments', nextPending)
  syncSummary(nextPending)
}

function removeUploadedDocument(documentId: number): void {
  if (props.disabled) return
  const remaining = props.uploadedDocuments.filter((doc) => doc.ppmpDocumentId !== documentId)
  emit('remove-uploaded', documentId)
  syncSummary(props.pendingAttachments, remaining)
}

function confirmRemoveAttachment(): void {
  if (!pendingRemoveTarget.value) return
  if (pendingRemoveTarget.value.kind === 'pending') {
    removePendingAttachment(pendingRemoveTarget.value.localId)
  } else {
    removeUploadedDocument(pendingRemoveTarget.value.documentId)
  }
  pendingRemoveTarget.value = null
}

function formatFileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}
</script>

<template>
  <div class="rounded-2xl border border-slate-200/90 bg-slate-50/70 p-4 sm:p-5">
    <input
      ref="fileInputRef"
      type="file"
      multiple
      accept=".pdf,.doc,.docx,.xls,.xlsx,.png,.jpg,.jpeg"
      class="hidden"
      @change="handleFileSelected"
    />

    <div class="flex flex-wrap items-start justify-between gap-2">
      <div>
        <label class="flex items-center gap-1.5 text-sm font-semibold text-slate-800">
          <Paperclip :size="15" class="text-brand-700" />
          <span>{{ label }}</span>
          <span v-if="required" class="text-red-500">*</span>
        </label>
        <p class="mt-0.5 text-xs text-slate-500">
          Attach the required supporting document files (PDF, Word, Excel, or Image, max 10 MB each).
        </p>
      </div>

      <span
        v-if="totalAttachmentCount > 0"
        class="inline-flex items-center rounded-full bg-brand-100 px-2.5 py-0.5 text-xs font-semibold text-brand-800 tabular-nums"
      >
        {{ totalAttachmentCount }} file{{ totalAttachmentCount === 1 ? '' : 's' }} attached
      </span>
    </div>

    
    <!-- STEP-BY-STEP DOCUMENT TYPE PICKER & UPLOAD -->
    <div class="mt-3.5 grid grid-cols-1 items-end gap-3 sm:grid-cols-[1fr_auto]">
      <div class="space-y-1.5">
        <span class="block text-xs font-semibold text-slate-700">
          Step 1: Select document type
        </span>
        <div class="flex flex-col gap-2 sm:flex-row">
          <select
            v-model="selectedChoice"
            class="drmc-input bg-white text-sm sm:w-64"
            :disabled="disabled"
          >
            <option
              v-for="choice in SUPPORTING_DOCUMENT_CHOICES"
              :key="choice"
              :value="choice"
            >
              {{ choice }}
            </option>
            <option :value="CUSTOM_CHOICE">Other (Type Custom Name)...</option>
          </select>

          <input
            v-if="selectedChoice === CUSTOM_CHOICE"
            v-model="customTypeInput"
            type="text"
            maxlength="100"
            placeholder="Enter document name (e.g. Board Resolution)"
            class="drmc-input flex-1 bg-white text-sm"
            :disabled="disabled"
          />
        </div>
      </div>

      <div class="space-y-1.5">
        <span class="block text-xs font-semibold text-slate-700">
          Step 2: Choose file
        </span>
        <button
          type="button"
          :disabled="disabled || !activeDocumentType"
          class="drmc-btn-primary w-full shrink-0 px-4 py-2.5 text-xs sm:w-auto sm:text-sm"
          @click="triggerFilePicker(activeDocumentType)"
        >
          <Upload :size="15" />
          Choose File from Computer
        </button>
      </div>
    </div>

    <p v-if="fileError" class="mt-2 text-xs font-medium text-red-600">
      {{ fileError }}
    </p>

    <!-- ATTACHED FILES LIST -->
    <div v-if="totalAttachmentCount > 0" class="mt-3 space-y-2">
      <div
        v-for="doc in uploadedDocuments"
        :key="`uploaded-${doc.ppmpDocumentId}`"
        class="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-emerald-200 bg-white px-3.5 py-2.5"
      >
        <div class="flex min-w-0 items-center gap-2.5">
          <FileText :size="16" class="shrink-0 text-emerald-700" />
          <div class="min-w-0">
            <div class="flex flex-wrap items-center gap-2">
              <span class="rounded-md bg-emerald-50 px-2 py-0.5 text-[11px] font-semibold text-emerald-800">
                {{ doc.documentType }}
              </span>
              <span class="truncate text-xs font-semibold text-slate-800 sm:text-sm">
                {{ doc.fileName }}
              </span>
            </div>
            <p class="text-[11px] text-slate-500 tabular-nums">
              {{ formatFileSize(doc.fileSizeBytes) }} · Uploaded
            </p>
          </div>
        </div>

        <button
          type="button"
          :disabled="disabled"
          class="inline-flex items-center gap-1 rounded-lg border border-red-200 px-2.5 py-1.5 text-xs font-semibold text-red-600 transition hover:bg-red-50"
          @click="
            pendingRemoveTarget = {
              kind: 'uploaded',
              documentId: doc.ppmpDocumentId,
              fileName: doc.fileName,
              documentType: doc.documentType,
            }
          "
        >
          <Trash2 :size="13" />
          Remove
        </button>
      </div>

      <div
        v-for="att in pendingAttachments"
        :key="att.localId"
        class="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-brand-200 bg-white px-3.5 py-2.5"
      >
        <div class="flex min-w-0 items-center gap-2.5">
          <FileText :size="16" class="shrink-0 text-brand-700" />
          <div class="min-w-0">
            <div class="flex flex-wrap items-center gap-2">
              <span class="rounded-md bg-brand-50 px-2 py-0.5 text-[11px] font-semibold text-brand-800">
                {{ att.documentType }}
              </span>
              <span class="truncate text-xs font-semibold text-slate-800 sm:text-sm">
                {{ att.file.name }}
              </span>
            </div>
            <p class="text-[11px] text-slate-500 tabular-nums">
              {{ formatFileSize(att.file.size) }} · Ready to upload on save
            </p>
          </div>
        </div>

        <button
          type="button"
          :disabled="disabled"
          class="inline-flex items-center gap-1 rounded-lg border border-red-200 px-2.5 py-1.5 text-xs font-semibold text-red-600 transition hover:bg-red-50"
          @click="
            pendingRemoveTarget = {
              kind: 'pending',
              localId: att.localId,
              fileName: att.file.name,
              documentType: att.documentType,
            }
          "
        >
          <Trash2 :size="13" />
          Remove
        </button>
      </div>
    </div>

    <p
      v-if="required && totalAttachmentCount === 0"
      class="mt-2.5 text-xs font-medium text-amber-700"
    >
      Required for Additional Sheet items: please attach at least one supporting document file (such as Purchase Request or Market Scoping Form).
    </p>

    <PPMPConfirmModal
      :open="pendingRemoveTarget !== null"
      title="Remove Attached File"
      :description="`Remove ${pendingRemoveTarget?.fileName} (${pendingRemoveTarget?.documentType}) from this item?`"
      confirm-label="Yes, Remove File"
      @cancel="pendingRemoveTarget = null"
      @confirm="confirmRemoveAttachment"
    />
  </div>
</template>
