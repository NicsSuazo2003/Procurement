<script setup lang="ts">
withDefaults(
  defineProps<{
    open: boolean
    title: string
    description: string
    confirmLabel?: string
    cancelLabel?: string
    busy?: boolean
  }>(),
  {
    confirmLabel: 'Confirm',
    cancelLabel: 'Cancel',
    busy: false,
  },
)

const emit = defineEmits<{
  cancel: []
  confirm: []
}>()
</script>

<template>
  <div
    v-if="open"
    role="dialog"
    aria-modal="true"
    class="print:hidden fixed inset-0 z-[60] flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-xs"
    @click.self="!busy && emit('cancel')"
  >
    <div class="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
      <h2 class="text-lg font-bold text-slate-900">
        {{ title }}
      </h2>
      <p class="mt-2 text-sm text-slate-600">
        {{ description }}
      </p>

      <div v-if="$slots.details" class="mt-4 rounded-xl border border-slate-200 bg-slate-50/80 p-3.5 text-xs text-slate-700">
        <slot name="details" />
      </div>

      <div class="mt-6 flex justify-end gap-2.5">
        <button
          type="button"
          :disabled="busy"
          class="drmc-btn-secondary"
          @click="emit('cancel')"
        >
          {{ cancelLabel }}
        </button>
        <button
          type="button"
          :disabled="busy"
          class="drmc-btn-primary"
          @click="emit('confirm')"
        >
          {{ confirmLabel }}
        </button>
      </div>
    </div>
  </div>
</template>
