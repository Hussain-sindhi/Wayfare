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
      border: 1px dashed var(--wf-outline);
      border-radius: var(--wf-radius);
      background: var(--wf-surface);
    }
    .empty__icon {
      width: 64px;
      height: 64px;
      display: grid;
      place-items: center;
      border-radius: 20px;
      background: var(--wf-primary-container);
      color: var(--wf-on-primary-container);
      animation: wf-fade-up 0.5s var(--wf-ease) both;
    }
    h1 { margin: 8px 0 0; font-size: 24px; font-weight: 600; }
    p { margin: 0 0 8px; max-width: 420px; }
  `,
})
export class PlaceholderComponent {
  protected readonly data = inject(ActivatedRoute).snapshot.data;
}