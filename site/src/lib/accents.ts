import type { Accent } from './site';

export const accentStyles: Record<
  Accent,
  { border: string; text: string; bg: string; ring: string; dot: string }
> = {
  slate: {
    border: 'border-slateblue/30',
    text: 'text-slateblue',
    bg: 'bg-slateblue/10',
    ring: 'hover:border-slateblue/60',
    dot: 'bg-slateblue',
  },
  gold: {
    border: 'border-gold/30',
    text: 'text-gold',
    bg: 'bg-gold/10',
    ring: 'hover:border-gold/60',
    dot: 'bg-gold',
  },
  sage: {
    border: 'border-sage/30',
    text: 'text-sage',
    bg: 'bg-sage/10',
    ring: 'hover:border-sage/60',
    dot: 'bg-sage',
  },
};
