import { createTheme, type Theme } from '@mui/material/styles';

/**
 * Section MUI theme builder. Produces a dark glassmorphism theme that
 * matches the OrdinaryGeeks landing page (deep blue/purple gradient body,
 * translucent surfaces, soft glow). Each section passes its own accent so
 * the sections remain visually distinguishable inside a unified shell.
 *
 * Mounted inside each section shell via <ThemeProvider> + <CssBaseline> per
 * ARCHITECTURE.md §2.2 — never at the app root.
 */
export interface SectionThemeOptions {
  /** Section primary accent. Defaults to the OG blue. */
  primary?: string;
  /** Optional secondary accent (used for chips, secondary buttons). */
  secondary?: string;
}

export function createSectionTheme(opts: SectionThemeOptions = {}): Theme {
  const primary = opts.primary ?? '#3b82f6';
  const secondary = opts.secondary ?? '#a78bfa';

  return createTheme({
    palette: {
      mode: 'dark',
      primary:   { main: primary },
      secondary: { main: secondary },
      error:     { main: '#ef4444' },
      warning:   { main: '#f59e0b' },
      success:   { main: '#22c55e' },
      info:      { main: '#0ea5e9' },
      background: {
        // Transparent default lets the og-bg body gradient show through.
        default: 'transparent',
        paper:   'rgba(22, 26, 35, 0.72)',
      },
      text: {
        primary:   '#e8ecf3',
        secondary: '#a1a8b8',
        disabled:  '#6b7280',
      },
      divider: 'rgba(255, 255, 255, 0.08)',
    },
    shape: { borderRadius: 12 },
    typography: {
      fontFamily: [
        'Inter', 'system-ui', '-apple-system', 'Segoe UI', 'Roboto',
        '"Helvetica Neue"', 'Arial', 'sans-serif',
      ].join(','),
      h4: { fontWeight: 700, letterSpacing: '-0.02em' },
      h5: { fontWeight: 700, letterSpacing: '-0.02em' },
      h6: { fontWeight: 700, letterSpacing: '-0.01em' },
    },
    components: {
      MuiCssBaseline: {
        styleOverrides: {
          body: {
            backgroundColor: 'transparent',
          },
        },
      },
      MuiButton: {
        defaultProps: { disableElevation: true },
        styleOverrides: {
          root: { textTransform: 'none', fontWeight: 600 },
        },
      },
      MuiPaper: {
        defaultProps: { elevation: 0 },
        styleOverrides: {
          root: {
            backgroundImage: 'none',
            border: '1px solid rgba(255, 255, 255, 0.08)',
            backdropFilter: 'saturate(140%) blur(10px)',
            WebkitBackdropFilter: 'saturate(140%) blur(10px)',
          },
        },
      },
      MuiAppBar: {
        defaultProps: { elevation: 0, color: 'default', position: 'static' },
        styleOverrides: {
          root: {
            background: 'rgba(17, 20, 27, 0.72)',
            backdropFilter: 'saturate(160%) blur(14px)',
            WebkitBackdropFilter: 'saturate(160%) blur(14px)',
            borderBottom: '1px solid rgba(255, 255, 255, 0.08)',
            borderRadius: 14,
            color: '#e8ecf3',
          },
        },
      },
      MuiTab: {
        styleOverrides: {
          root: {
            textTransform: 'none',
            fontWeight: 600,
            color: '#a1a8b8',
            '&.Mui-selected': { color: '#fff' },
          },
        },
      },
      MuiTabs: {
        styleOverrides: {
          indicator: { background: primary, height: 3, borderRadius: 3 },
        },
      },
      MuiCard: {
        styleOverrides: {
          root: {
            backgroundImage: 'none',
            background: 'rgba(22, 26, 35, 0.72)',
            border: '1px solid rgba(255, 255, 255, 0.08)',
          },
        },
      },
      MuiOutlinedInput: {
        styleOverrides: {
          root: {
            background: 'rgba(11, 13, 18, 0.55)',
          },
        },
      },
    },
  });
}
