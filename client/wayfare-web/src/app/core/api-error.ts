import { HttpErrorResponse } from '@angular/common/http';
import { ProblemDetails } from './models';

/** Turns any API failure into one friendly sentence. */
export function getErrorMessage(err: unknown, fallback = 'Something went wrong. Please try again.'): string {
  if (err instanceof HttpErrorResponse) {
    if (err.status === 0) return 'Cannot reach the server. Check your connection and try again.';

    const problem = err.error as ProblemDetails | null;
    const firstValidation = problem?.errors ? Object.values(problem.errors).flat()[0] : undefined;
    return firstValidation ?? problem?.detail ?? problem?.title ?? fallback;
  }
  return fallback;
}

/** Validation errors keyed by form-control name (camelCase), e.g. { purpose: ['...'] }. */
export function getFieldErrors(err: unknown): Record<string, string[]> {
  const result: Record<string, string[]> = {};
  if (err instanceof HttpErrorResponse) {
    const errors = (err.error as ProblemDetails | null)?.errors ?? {};
    for (const [key, messages] of Object.entries(errors)) {
      result[key.charAt(0).toLowerCase() + key.slice(1)] = messages;
    }
  }
  return result;
}