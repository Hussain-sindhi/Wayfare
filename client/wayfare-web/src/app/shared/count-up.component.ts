import { ChangeDetectionStrategy, Component, effect, input, signal } from '@angular/core';

@Component({
  selector: 'wf-count-up',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '{{ display() }}',
  styles: ':host { font-variant-numeric: tabular-nums; }',
})
export class CountUpComponent {
  readonly value = input.required<number>();
  protected readonly display = signal(0);

  constructor() {
    effect((onCleanup) => {
      const target = this.value();
      const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

      if (reduceMotion || target === 0) {
        this.display.set(target);
        return;
      }

      const start = performance.now();
      const duration = 700;
      let frame = 0;

      const tick = (now: number) => {
        const t = Math.min(1, (now - start) / duration);
        this.display.set(Math.round(target * (1 - Math.pow(1 - t, 3))));   // ease-out
        if (t < 1) frame = requestAnimationFrame(tick);
      };

      frame = requestAnimationFrame(tick);
      onCleanup(() => cancelAnimationFrame(frame));
    });
  }
}