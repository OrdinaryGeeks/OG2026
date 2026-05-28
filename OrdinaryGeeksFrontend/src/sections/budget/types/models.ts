// Domain types for the Budget section. Ported from the Angular monolith's
// app.ts so the JSON schema in localStorage is byte-for-byte compatible —
// existing exports / cloud backups continue to load unchanged.

export type Period = 'weekly' | 'biweekly' | 'monthly' | 'quarterly' | 'yearly';
export type ExpenseFrequency = 'one-time' | 'weekly' | 'biweekly' | 'monthly' | 'yearly';

export interface Income {
  id: string;
  name: string;
  amount: number;
  period: Period;
}

export interface Bill {
  id: string;
  name: string;
  amount: number;
  interestRate: number;
  balance: number;
  frequency: Period;
  dueDay?: number;     // day of month (1–31)
  startDate?: string;  // ISO date — anchors quarterly/yearly/biweekly schedules
}

export interface Expense {
  id: string;
  name: string;
  amount: number;
  type: 'planned' | 'unplanned';
  frequency: ExpenseFrequency;
  dueDate?: string;    // ISO date for one-time
}

export interface AccountabilityEntry {
  id: string;
  date: string;        // ISO YYYY-MM-DD
  amount: number;
  category: string;
  note: string;
}

export interface Allocation {
  id: string;
  debtId: string;
  date: string;        // ISO date YYYY-MM-DD — exact date of the extra payment
  amount: number;
  label: string;
}
