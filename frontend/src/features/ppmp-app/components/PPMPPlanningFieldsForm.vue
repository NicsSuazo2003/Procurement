<script setup lang="ts">
import { computed } from 'vue'
import { Lock } from '@lucide/vue'
import { usePlanningOptions } from '../composables/usePlanningOptions'
import type { PPMPPlanningFields } from '../models/ppmp.types'

const props = withDefaults(
  defineProps<{
    modelValue: PPMPPlanningFields
    disabled?: boolean
    /** Set to true for Admin / Procurement Staff configuration or review views */
    allowOverride?: boolean
    /** Hide supporting documents when rendered with a dedicated selector */
    hideSupportingDocuments?: boolean
  }>(),
  {
    disabled: false,
    allowOverride: false,
    hideSupportingDocuments: false,
  },
)

const emit = defineEmits<{
  'update:modelValue': [value: PPMPPlanningFields]
}>()

const { procurementModes, fundSources } = usePlanningOptions()

const isDateRangeInvalid = computed(() =>
  Boolean(
    props.modelValue.startOfProcurementActivity &&
      props.modelValue.endOfProcurementActivity &&
      props.modelValue.endOfProcurementActivity <
        props.modelValue.startOfProcurementActivity,
  ),
)

function updateField<K extends keyof PPMPPlanningFields>(
  field: K,
  value: PPMPPlanningFields[K],
): void {
  if (!props.allowOverride) return
  emit('update:modelValue', { ...props.modelValue, [field]: value })
}
</script>

<template>
  <div class="rounded-2xl border border-slate-200/90 bg-slate-50/70 p-5">
    <div class="mb-4 flex flex-wrap items-center justify-between gap-2">
      <div>
        <h5 class="text-base font-bold text-slate-900">Procurement Planning Details</h5>
        <p v-if="!allowOverride" class="mt-0.5 text-xs text-slate-500">
          Pre-configured schedule and funding details per category by the Procurement Office.
        </p>
      </div>

      <span
        v-if="!allowOverride"
        class="inline-flex items-center gap-1.5 rounded-full bg-slate-200/70 px-3 py-1 text-xs font-semibold text-slate-700"
      >
        <Lock :size="13" />
        Fixed by Procurement
      </span>
    </div>

    <div class="grid grid-cols-1 gap-5 md:grid-cols-2">
      <div>
        <label class="mb-2 block text-sm font-semibold text-slate-700">
          Recommended Mode of Procurement <span class="text-red-500">*</span>
        </label>
        <select
          v-if="allowOverride"
          :value="modelValue.recommendedModeOfProcurement"
          class="drmc-input bg-white"
          :disabled="disabled"
          required
          @change="
            updateField(
              'recommendedModeOfProcurement',
              ($event.target as HTMLSelectElement).value,
            )
          "
        >
          <option
            v-if="
              modelValue.recommendedModeOfProcurement &&
              !procurementModes.includes(modelValue.recommendedModeOfProcurement)
            "
            :value="modelValue.recommendedModeOfProcurement"
          >
            {{ modelValue.recommendedModeOfProcurement }}
          </option>
          <option v-for="mode in procurementModes" :key="mode" :value="mode">
            {{ mode }}
          </option>
        </select>
        <input
          v-else
          :value="modelValue.recommendedModeOfProcurement"
          type="text"
          maxlength="150"
          class="drmc-input"
          readonly
          disabled
          required
        />
      </div>

      <div>
        <label class="mb-2 block text-sm font-semibold text-slate-700">
          Source of Funds <span class="text-red-500">*</span>
        </label>
        <select
          v-if="allowOverride"
          :value="modelValue.sourceOfFunds"
          class="drmc-input bg-white"
          :disabled="disabled"
          required
          @change="
            updateField('sourceOfFunds', ($event.target as HTMLSelectElement).value)
          "
        >
          <option
            v-if="modelValue.sourceOfFunds && !fundSources.includes(modelValue.sourceOfFunds)"
            :value="modelValue.sourceOfFunds"
          >
            {{ modelValue.sourceOfFunds }}
          </option>
          <option v-for="fund in fundSources" :key="fund" :value="fund">
            {{ fund }}
          </option>
        </select>
        <input
          v-else
          :value="modelValue.sourceOfFunds"
          type="text"
          maxlength="100"
          class="drmc-input"
          readonly
          disabled
          required
        />
      </div>

      <div>
        <label class="mb-2 block text-sm font-semibold text-slate-700">
          Start of Procurement Activity <span class="text-red-500">*</span>
        </label>
        <input
          :value="modelValue.startOfProcurementActivity"
          type="month"
          class="drmc-input"
          :readonly="!allowOverride"
          :disabled="disabled || !allowOverride"
          required
          @input="
            updateField('startOfProcurementActivity', ($event.target as HTMLInputElement).value)
          "
        />
        <p v-if="allowOverride" class="mt-1 text-xs text-slate-500">
          Month when procurement / bidding starts.
        </p>
      </div>

      <div>
        <label class="mb-2 block text-sm font-semibold text-slate-700">
          End of Procurement Activity <span class="text-red-500">*</span>
        </label>
        <input
          :value="modelValue.endOfProcurementActivity"
          type="month"
          class="drmc-input"
          :readonly="!allowOverride"
          :disabled="disabled || !allowOverride"
          required
          @input="
            updateField('endOfProcurementActivity', ($event.target as HTMLInputElement).value)
          "
        />
        <p v-if="allowOverride && isDateRangeInvalid" class="mt-1 text-xs font-medium text-red-600">
          End month cannot be earlier than the Start month.
        </p>
        <p v-else-if="allowOverride" class="mt-1 text-xs text-slate-500">
          Month when award / contract is expected to finish.
        </p>
      </div>

      <div>
        <label class="mb-2 block text-sm font-semibold text-slate-700">
          Expected Delivery / Implementation Period <span class="text-red-500">*</span>
        </label>
        <input
          :value="modelValue.expectedDeliveryImplementationPeriod"
          type="text"
          maxlength="100"
          class="drmc-input"
          :readonly="!allowOverride"
          :disabled="disabled || !allowOverride"
          required
          @input="
            updateField(
              'expectedDeliveryImplementationPeriod',
              ($event.target as HTMLInputElement).value,
            )
          "
        />
        <p v-if="allowOverride" class="mt-1 text-xs text-slate-500">
          Example: January 2027 or Q1 2027.
        </p>
      </div>

      <div v-if="!hideSupportingDocuments">
        <label class="mb-2 block text-sm font-semibold text-slate-700">
          Attached Supporting Documents
        </label>
        <input
          :value="modelValue.attachedSupportingDocuments"
          type="text"
          maxlength="500"
          placeholder="None"
          class="drmc-input"
          :readonly="!allowOverride"
          :disabled="disabled || !allowOverride"
          @input="
            updateField(
              'attachedSupportingDocuments',
              ($event.target as HTMLInputElement).value,
            )
          "
        />
      </div>
    </div>
  </div>
</template>