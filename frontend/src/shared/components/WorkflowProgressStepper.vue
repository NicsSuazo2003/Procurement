<script setup lang="ts">
import { AlertTriangle, Check, Clock3, XCircle } from '@lucide/vue'

export interface WorkflowTrackerStep {
  key: string
  label: string
  owner: string
  state: 'done' | 'current' | 'upcoming' | 'returned' | 'failed'
  timestamp?: string | null
}

defineProps<{
  steps: WorkflowTrackerStep[]
  currentHolderTitle: string
  currentHolderHint: string
  bannerTone?: 'amber' | 'emerald' | 'rose' | 'blue'
}>()
</script>

<template>
  <div class="print:hidden space-y-3 rounded-2xl border border-slate-200/90 bg-slate-50/70 p-4">
    <!-- Plain-English "Where is it right now?" header -->
    <div
      class="flex flex-wrap items-center justify-between gap-2 rounded-xl border px-3.5 py-2.5 text-xs"
      :class="
        bannerTone === 'emerald'
          ? 'border-emerald-200 bg-emerald-50 text-emerald-950'
          : bannerTone === 'rose'
            ? 'border-rose-200 bg-rose-50 text-rose-950'
            : bannerTone === 'amber'
              ? 'border-amber-200 bg-amber-50 text-amber-950'
              : 'border-brand-200 bg-brand-50/80 text-brand-950'
      "
    >
      <div class="flex items-center gap-2 font-bold">
        <Check v-if="bannerTone === 'emerald'" :size="15" class="shrink-0 text-emerald-700" />
        <AlertTriangle v-else-if="bannerTone === 'rose'" :size="15" class="shrink-0 text-rose-700" />
        <Clock3 v-else :size="15" class="shrink-0 text-brand-700" />
        <span>{{ currentHolderTitle }}</span>
      </div>
      <span class="text-[11px] font-medium opacity-90">{{ currentHolderHint }}</span>
    </div>

    <!-- Package-Tracker Horizontal Stepper -->
    <ol class="grid grid-cols-1 gap-2 sm:grid-cols-5">
      <li
        v-for="(step, idx) in steps"
        :key="step.key"
        class="relative flex items-start gap-2.5 rounded-xl border px-3 py-2.5 transition"
        :class="
          step.state === 'done'
            ? 'border-emerald-200 bg-emerald-50/80 text-emerald-950'
            : step.state === 'current'
              ? 'border-brand-600 bg-white text-brand-950 shadow-xs ring-2 ring-brand-600/15'
              : step.state === 'returned' || step.state === 'failed'
                ? 'border-rose-300 bg-rose-50 text-rose-950'
                : 'border-slate-200/80 bg-white/60 text-slate-400'
        "
      >
        <span
          class="mt-0.5 flex h-5 w-5 shrink-0 items-center justify-center rounded-full text-[11px] font-bold"
          :class="
            step.state === 'done'
              ? 'bg-emerald-600 text-white'
              : step.state === 'current'
                ? 'bg-brand-700 text-white'
                : step.state === 'returned' || step.state === 'failed'
                  ? 'bg-rose-600 text-white'
                  : 'bg-slate-200 text-slate-500'
          "
        >
          <Check v-if="step.state === 'done'" :size="12" />
          <XCircle v-else-if="step.state === 'failed'" :size="12" />
          <AlertTriangle v-else-if="step.state === 'returned'" :size="11" />
          <span v-else>{{ idx + 1 }}</span>
        </span>

        <div class="min-w-0 flex-1">
          <p class="truncate text-xs font-bold leading-tight">
            {{ step.label }}
          </p>
          <p
            class="mt-0.5 truncate text-[11px] leading-tight"
            :class="
              step.state === 'upcoming'
                ? 'text-slate-400'
                : step.state === 'done'
                  ? 'text-emerald-700'
                  : step.state === 'returned' || step.state === 'failed'
                    ? 'text-rose-700'
                    : 'font-semibold text-brand-700'
            "
          >
            {{ step.owner }}
          </p>
          <p v-if="step.timestamp" class="mt-0.5 truncate text-[10px] opacity-75">
            {{ step.timestamp }}
          </p>
        </div>
      </li>
    </ol>
  </div>
</template>
