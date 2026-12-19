import { HttpErrorResponse } from '@angular/common/http';

const NETWORK_ERROR = 'Could not reach the server. Check your connection and try again.';
const UNEXPECTED_ERROR = 'Something went wrong. Please try again.';

/** Shape of the ProblemDetails body the API returns for every error. */
interface ProblemDetails {
  detail?: string;
  title?: string;
  /** Present on model-validation failures: field name -> messages. */
  errors?: Record<string, string[]>;
}

/** Turns any failed HTTP call into one message that is safe to show to the user. */
export function toErrorMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return UNEXPECTED_ERROR;
  }

  // Status 0 means the request never got a response (API down, CORS, offline).
  if (error.status === 0) {
    return NETWORK_ERROR;
  }

  const problem = error.error as ProblemDetails | null;
  if (problem?.detail) {
    return problem.detail;
  }

  const fieldMessages = Object.values(problem?.errors ?? {}).flat();
  if (fieldMessages.length > 0) {
    return fieldMessages.join(' ');
  }

  return problem?.title ?? UNEXPECTED_ERROR;
}

export function isConflict(error: unknown): boolean {
  return error instanceof HttpErrorResponse && error.status === 409;
}
