import { createSectionTheme } from '@shared/theme/sectionTheme';

/**
 * Budget section MUI theme. Inherits the shared dark OG aesthetic and
 * keeps the green-savings primary accent. Mounted inside <BudgetShell>
 * via <ThemeProvider> + <CssBaseline> per architecture doc §2.2.
 */
export const budgetTheme = createSectionTheme({
  primary: '#22c55e',
  secondary: '#3b82f6',
});
