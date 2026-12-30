---
name: ui-design-system
description: ScreenEdge's light investment dashboard theme: green brand accents, persistent navigation, soft surfaces, and compact financial tables.
---

# ScreenEdge UI Design System

ScreenEdge uses the calm, light green dashboard language established by the Sector Flow screen. The app shell, login, screener, portfolio, history, jobs, and research pages share these tokens.

## Visual direction

- Light grey-green page background with white surfaces.
- Green for active navigation, links, positive values, and primary actions.
- Red for negative values and errors.
- A persistent left navigation rail and restrained top bar.
- Rounded summary panels for key metrics; dense, hairline-separated tables for detailed data.
- Use Inter and tabular numerals. Avoid decorative motion.

## Design tokens

| Token | Value | Use |
|---|---|---|
| `--bg` | `#F5F8F6` | Page background |
| `--surface` | `#FFFFFF` | Panels and tables |
| `--border` | `#E4EBE6` | Dividers and outlines |
| `--text-primary` | `#17241E` | Headings and key data |
| `--text-secondary` | `#718078` | Labels and helper text |
| `--accent` | `#00A86B` | Active controls and links |
| `--accent-dark` | `#007E50` | Brand emphasis |
| `--accent-soft` | `#EAF8F1` | Selected navigation and hover |
| `--gain` | `#078052` | Positive flow / returns |
| `--loss` | `#C25756` | Negative flow / returns |

## Typography and spacing

Use Inter or the system sans-serif fallback for all text. Apply tabular numerals to prices, amounts, percentages, and dates. Keep labels around 11–12px, standard data around 12–13px, and page titles around 26–30px.

Use 4, 8, 12, 16, and 24px spacing steps. Inputs and compact controls use an 8px radius; summary panels use a 10–12px radius. Borders stay thin and low contrast. A small soft shadow is acceptable on summary panels; avoid shadows on table rows.

## App shell

- Keep the desktop left rail around 238px wide with brand, workspace links, account details, and logout.
- Keep the top bar short and quiet.
- On narrow windows, collapse the rail to icon navigation.
- Use the same active-state green for links and navigation.

## Components

- Use compact metric panels for totals and ranked highlights.
- Use tables for sector, portfolio, screener, and historical detail.
- Color positive and negative values directly. Heatmap cells may use pale green and pale red backgrounds.
- Use compact labels only when they add meaning, such as a persistent inflow/outflow state.
- Search fields and controls use white surfaces, subtle borders, green focus states, and 8px corners.
- Keep content aligned to the shared page padding and avoid marketing-style decoration.

## Implementation rules

- Angular standalone components and feature-based folders.
- Vanilla CSS with the shared custom properties in `src/styles.css`.
- Keep existing API behavior and screen logic when changing presentation.
- No Tailwind, Bootstrap, PrimeNG, or time-based animation.
