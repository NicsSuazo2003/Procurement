import type { PlanningYearCategoryDto } from './master-data.types'
import type { PPMPPlanningFields } from './ppmp.types'

export const PPMP_PROJECT_TYPES = ['Goods', 'Infrastructure', 'Consulting Services'] as const
export type PPMPProjectType = (typeof PPMP_PROJECT_TYPES)[number]

export const PPMP_PROCUREMENT_MODES = [
  'Public Bidding',
  'Competitive Bidding',
  'Limited Source Bidding',
  'Direct Contracting',
  'Direct Acquisition',
  'Repeat Order',
  'Shopping (Sec. 52.1.a)',
  'Shopping (Sec. 52.1.b)',
  'NP - Two Failed Biddings (Sec. 53.1)',
  'NP - Emergency Cases (Sec. 53.2)',
  'NP - Take-Over of Contracts (Sec. 53.3)',
  'NP - Adjacent or Contiguous (Sec. 53.4)',
  'NP - Agency-to-Agency (Sec. 53.5)',
  'NP - Scientific, Scholarly or Artistic Work (Sec. 53.6)',
  'NP - Highly Technical Consultants (Sec. 53.7)',
  'NP - Defense Cooperation Agreement (Sec. 53.8)',
  'NP - Small Value Procurement (Sec. 53.9)',
  'NP - Lease of Real Property and Venue (Sec. 53.10)',
  'NP - NGO Participation (Sec. 53.11)',
  'NP - Community Participation (Sec. 53.12)',
  "NP - UN Agencies, Int'l Organizations (Sec. 53.13)",
  'Direct Retail Purchase of POL and Airline Tickets (Sec. 53.14)',
  'Negotiated Procurement - Sagip Saka',
] as const

export const PPMP_FUND_SOURCES = [
  'GAA',
  'Hospital Income / Retained Earnings',
  'Trust Fund',
  'Special Purpose Fund',
  'SAA / Sub-Allotment',
  'Others',
] as const

const OCTOBER_JANUARY_JANUARY = {
  startOfProcurementActivity: '2026-10',
  endOfProcurementActivity: '2027-01',
  expectedDeliveryImplementationPeriod: 'January 2027',
}

const OCTOBER_JANUARY_FEBRUARY = {
  startOfProcurementActivity: '2026-10',
  endOfProcurementActivity: '2027-01',
  expectedDeliveryImplementationPeriod: 'February 2027',
}

const JANUARY_JANUARY_JANUARY = {
  startOfProcurementActivity: '2027-01',
  endOfProcurementActivity: '2027-01',
  expectedDeliveryImplementationPeriod: 'January 2027',
}

const JANUARY_MARCH_MARCH = {
  startOfProcurementActivity: '2027-01',
  endOfProcurementActivity: '2027-03',
  expectedDeliveryImplementationPeriod: 'March 2027',
}

const JANUARY_MARCH_APRIL = {
  startOfProcurementActivity: '2027-01',
  endOfProcurementActivity: '2027-03',
  expectedDeliveryImplementationPeriod: 'April 2027',
}

const CATEGORY_SCHEDULES: Record<
  string,
  Pick<
    PPMPPlanningFields,
    | 'startOfProcurementActivity'
    | 'endOfProcurementActivity'
    | 'expectedDeliveryImplementationPeriod'
  >
> = {
  'accountable forms': JANUARY_JANUARY_JANUARY,
  'accessories and consumables': OCTOBER_JANUARY_JANUARY,
  anesthetics: OCTOBER_JANUARY_JANUARY,
  books: JANUARY_MARCH_APRIL,
  courier: JANUARY_MARCH_APRIL,
  'consumables - pharmacy use only': OCTOBER_JANUARY_JANUARY,
  'drugs and medicines': OCTOBER_JANUARY_JANUARY,
  'drugs and medicines - ophtha use': OCTOBER_JANUARY_JANUARY,
  'dietary supplies and equipment': JANUARY_MARCH_APRIL,
  'electrical equipment': JANUARY_MARCH_APRIL,
  'electrical supplies': OCTOBER_JANUARY_JANUARY,
  'environmental services': JANUARY_MARCH_APRIL,
  'fire fighting': JANUARY_MARCH_APRIL,
  'food supplies (dietary only)': OCTOBER_JANUARY_JANUARY,
  fluids: OCTOBER_JANUARY_JANUARY,
  fuel: JANUARY_MARCH_APRIL,
  'furniture and fixtures': JANUARY_MARCH_APRIL,
  'laboratory equipment': JANUARY_MARCH_APRIL,
  'laboratory reagents and supplies': JANUARY_MARCH_MARCH,
  'housekeeping equipment': JANUARY_MARCH_APRIL,
  'housekeeping supplies': OCTOBER_JANUARY_JANUARY,
  informercial: JANUARY_MARCH_APRIL,
  'it equipment': JANUARY_MARCH_APRIL,
  'it supplies': JANUARY_MARCH_APRIL,
  lpg: OCTOBER_JANUARY_JANUARY,
  'maintenance equipment': JANUARY_MARCH_APRIL,
  'maintenance supplies': OCTOBER_JANUARY_FEBRUARY,
  'medical equipment': JANUARY_MARCH_APRIL,
  'medical supplies - ophtha use': OCTOBER_JANUARY_JANUARY,
  'medical supplies - pharmacy use': OCTOBER_JANUARY_JANUARY,
  'medical supplies - wards and ofcs': OCTOBER_JANUARY_JANUARY,
  nbss: JANUARY_MARCH_APRIL,
  'nbss (hearing screening services)': JANUARY_MARCH_APRIL,
  'office equipment': JANUARY_MARCH_APRIL,
  'office supplies': OCTOBER_JANUARY_JANUARY,
  'peritonial dialysis solutions': OCTOBER_JANUARY_JANUARY,
  'peritonial dialysis supplies': OCTOBER_JANUARY_JANUARY,
  'plumbing equipment': JANUARY_MARCH_APRIL,
  'plumbing supplies': OCTOBER_JANUARY_FEBRUARY,
  'printed forms': JANUARY_MARCH_APRIL,
  'repair and maintenance of he': JANUARY_MARCH_APRIL,
  'security services': JANUARY_MARCH_APRIL,
  'spare parts': OCTOBER_JANUARY_FEBRUARY,
  'sports supplies and materials': JANUARY_MARCH_APRIL,
  subscription: JANUARY_MARCH_APRIL,
  // The workbook's later Textiles rows contain an auto-fill year error.
  textiles: OCTOBER_JANUARY_FEBRUARY,
  'training suppl - iec materials': JANUARY_MARCH_APRIL,
  'training exp - others': JANUARY_MARCH_APRIL,
  'upgrading of physical plant': JANUARY_MARCH_APRIL,
}

function normalizeCategoryName(categoryName: string): string {
  return categoryName
    .trim()
    .toLowerCase()
    .replace(/&/g, 'and')
    .replace(/\s+/g, ' ')
}

export function normalizePPMPProjectType(value: string | null | undefined): string {
  const projectType = value?.trim().toLowerCase()
  return PPMP_PROJECT_TYPES.find((type) => type.toLowerCase() === projectType) ?? 'Goods'
}

export function isPPMPProjectType(value: string): value is PPMPProjectType {
  return PPMP_PROJECT_TYPES.some((type) => type === value)
}

function shiftYearInSchedule(
  schedule: Pick<
    PPMPPlanningFields,
    | 'startOfProcurementActivity'
    | 'endOfProcurementActivity'
    | 'expectedDeliveryImplementationPeriod'
  >,
  targetYear: number,
): Pick<
  PPMPPlanningFields,
  | 'startOfProcurementActivity'
  | 'endOfProcurementActivity'
  | 'expectedDeliveryImplementationPeriod'
> {
  if (targetYear === 2027) return schedule

  const delta = targetYear - 2027
  const shiftMonth = (ym: string): string => {
    const match = /^(\d{4})-(0[1-9]|1[0-2])$/.exec(ym)
    if (!match) return ym
    return `${Number(match[1]) + delta}-${match[2]}`
  }

  return {
    startOfProcurementActivity: shiftMonth(schedule.startOfProcurementActivity),
    endOfProcurementActivity: shiftMonth(schedule.endOfProcurementActivity),
    expectedDeliveryImplementationPeriod: schedule.expectedDeliveryImplementationPeriod.replace(
      /\b2027\b/g,
      String(targetYear),
    ),
  }
}

export function getPPMPTemplateDefaults(
  categoryName: string,
  overrides?: Partial<PPMPPlanningFields>,
  planningYearCategory?: Partial<
    Pick<
      PlanningYearCategoryDto,
      | 'year'
      | 'defaultModeOfProcurement'
      | 'defaultStartOfProcurementActivity'
      | 'defaultEndOfProcurementActivity'
      | 'defaultExpectedDeliveryImplementationPeriod'
      | 'defaultSourceOfFunds'
    >
  > | null,
): PPMPPlanningFields {
  const baseSchedule =
    CATEGORY_SCHEDULES[normalizeCategoryName(categoryName)] ?? JANUARY_MARCH_APRIL
  const yearSchedule = planningYearCategory?.year
    ? shiftYearInSchedule(baseSchedule, planningYearCategory.year)
    : baseSchedule

  return {
    recommendedModeOfProcurement:
      planningYearCategory?.defaultModeOfProcurement?.trim() || 'Public Bidding',
    startOfProcurementActivity:
      planningYearCategory?.defaultStartOfProcurementActivity?.trim() ||
      yearSchedule.startOfProcurementActivity,
    endOfProcurementActivity:
      planningYearCategory?.defaultEndOfProcurementActivity?.trim() ||
      yearSchedule.endOfProcurementActivity,
    expectedDeliveryImplementationPeriod:
      planningYearCategory?.defaultExpectedDeliveryImplementationPeriod?.trim() ||
      yearSchedule.expectedDeliveryImplementationPeriod,
    sourceOfFunds: planningYearCategory?.defaultSourceOfFunds?.trim() || 'GAA',
    attachedSupportingDocuments: '',
    ...overrides,
  }
}