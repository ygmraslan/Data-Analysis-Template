export const ICON_COLORS = {
  emerald: { bg: 'bg-emerald-500/10 dark:bg-emerald-500/15', text: 'text-emerald-500' },
  blue:    { bg: 'bg-blue-500/10 dark:bg-blue-500/15',       text: 'text-blue-500'    },
  amber:   { bg: 'bg-amber-500/10 dark:bg-amber-500/15',     text: 'text-amber-500'   },
  red:     { bg: 'bg-red-500/10 dark:bg-red-500/15',         text: 'text-red-500'     },
  purple:  { bg: 'bg-purple-500/10 dark:bg-purple-500/15',   text: 'text-purple-500'  },
}

ICON_COLORS.green = ICON_COLORS.emerald

export const getIconColor = (name) => ICON_COLORS[name] || ICON_COLORS.emerald
