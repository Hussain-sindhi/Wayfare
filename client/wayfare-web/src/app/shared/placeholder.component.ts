import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { ActivatedRoute } from '@angular/router';

@Component({
  selector: 'wf-placeholder',
  imports: [MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page">
      <div class="empty">
        <div class="empty__icon"><mat-icon>construction</mat-icon></div>
        <h1>{{ data['title'] }}</h1>
        <p class="muted">{{ data['blurb'] }}</p>
        <span class="pill">Coming in the next part</span>
      </div>
    </div>
  `,
  styles: `
    .empty {
      display: grid;
      justify-items: center;
      gap: 10px;
      text-align: center;
      padding: 72px 24px;
      border: 1px dashed var(--wf-outline-strong);
      border-radius: var(--wf-radius-lg);
      background: var(--wf-surface);
    }
    .empty__icon {
      width: 56px;
      height: 56px;
      display: grid;
      place-items: center;
      border-radius: 14px;
      background: var(--wf-primary-container);
      color: var(--wf-on-primary-container);
    }
    h1 { margin: 8px 0 0; font-size: 22px; font-weight: 600; letter-spacing: -0.02em; }
    p { margin: 0 0 8px; max-width: 420px; }
  `,
})
export class PlaceholderComponent {
  protected readonly data = inject(ActivatedRoute).snapshot.data;
}
