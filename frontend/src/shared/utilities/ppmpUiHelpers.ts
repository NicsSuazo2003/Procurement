export interface StatusBadgeStyle {
  pill: string
  dot: string
}

export function getPPMPStatusStyle(status: string): StatusBadgeStyle {
  switch (status.trim().toLowerCase()) {
    case 'draft':
      return {
        pill: 'bg-slate-100 text-slate-700 ring-slate-600/20',
        dot: 'bg-slate-400',
      }
    case 'for unit head approval':
      return {
        pill: 'bg-amber-50 text-amber-800 ring-amber-600/25',
        dot: 'bg-amber-500',
      }
    case 'returned by unit head':
      return {
        pill: 'bg-rose-50 text-rose-800 ring-rose-600/25',
        dot: 'bg-rose-500',
      }
    case 'approved by unit head':
      return {
        pill: 'bg-blue-50 text-blue-700 ring-blue-600/25',
        dot: 'bg-blue-500',
      }
    case 'under review':
      return {
        pill: 'bg-purple-50 text-purple-700 ring-purple-600/25',
        dot: 'bg-purple-500',
      }
    case 'updated':
      return {
        pill: 'bg-orange-50 text-orange-800 ring-orange-600/25',
        dot: 'bg-orange-500',
      }
    case 'reviewed':
      return {
        pill: 'bg-brand-50 text-brand-800 ring-brand-700/25',
        dot: 'bg-brand-700',
      }
    case 'approved by pbdc':
      return {
        pill: 'bg-emerald-50 text-emerald-800 ring-emerald-700/25',
        dot: 'bg-emerald-600',
      }
    case 'returned by pbdc':
      return {
        pill: 'bg-rose-50 text-rose-800 ring-rose-700/25',
        dot: 'bg-rose-600',
      }
    case 'included in app':
      return {
        pill: 'bg-teal-50 text-teal-800 ring-teal-700/25',
        dot: 'bg-teal-600',
      }
    case 'prepared':
      return {
        pill: 'bg-amber-50 text-amber-900 ring-amber-700/25',
        dot: 'bg-amber-600',
      }
    case 'cao recommended':
      return {
        pill: 'bg-indigo-50 text-indigo-800 ring-indigo-700/25',
        dot: 'bg-indigo-600',
      }
    case 'recommended':
      return {
        pill: 'bg-purple-50 text-purple-800 ring-purple-700/25',
        dot: 'bg-purple-600',
      }
    case 'approved':
      return {
        pill: 'bg-brand-50 text-brand-800 ring-brand-700/25',
        dot: 'bg-brand-700',
      }
    default:
      return {
        pill: 'bg-slate-100 text-slate-700 ring-slate-600/20',
        dot: 'bg-slate-400',
      }
  }
}

export function formatPHP(amount: number): string {
  return new Intl.NumberFormat('en-PH', {
    style: 'currency',
    currency: 'PHP',
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  }).format(amount)
}

export function formatDatePH(
  value: string | null | undefined,
  options: { includeTime?: boolean; fallback?: string } = {},
): string {
  const { includeTime = false, fallback = '—' } = options
  if (!value) return fallback

  const date = new Date(value)
  if (Number.isNaN(date.getTime())) return value

  return new Intl.DateTimeFormat('en-PH', {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
    ...(includeTime ? { hour: 'numeric', minute: '2-digit' } : {}),
  }).format(date)
}

export function countStatuses(
  byStatus: Record<string, number>,
  targetStatuses: readonly string[],
): number {
  const normalizedTargets = new Set(targetStatuses.map(status => status.trim().toLowerCase()))
  let total = 0
  for (const [status, count] of Object.entries(byStatus)) {
    if (normalizedTargets.has(status.trim().toLowerCase())) {
      total += count
    }
  }
  return total
}