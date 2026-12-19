import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { toLocalDateTime, toMinutes } from './date-time';

/** Client-side copy of the API's booking rules, so most mistakes are caught before a request. */
export const OPENING_TIME = '08:00';
export const CLOSING_TIME = '20:00';
export const MAX_DURATION_MINUTES = 4 * 60;

/** One message per slot rule, worded the same as the API's errors. */
export const SLOT_ERROR_MESSAGES: Readonly<Record<string, string>> = {
  endNotAfterStart: 'The end time must be after the start time.',
  startsInPast: "A booking can't be made in the past.",
  outsideWorkingHours: `Bookings must fall within working hours, ${OPENING_TIME} to ${CLOSING_TIME}.`,
  tooLong: "A booking can't be longer than 4 hours.",
};

/** Rejects values that are empty once trimmed. */
export const notBlank: ValidatorFn = (control: AbstractControl<string>): ValidationErrors | null =>
  control.value.trim().length > 0 ? null : { required: true };

/**
 * Group validator for a form with `startTime` and `endTime` ("HH:mm") controls.
 * The day comes from a `date` control when the form has one, otherwise from `fallbackDate`.
 * Reports the first broken rule only, in the same order as the API.
 */
export function slotValidator(fallbackDate: () => string = () => ''): ValidatorFn {
  return (group: AbstractControl): ValidationErrors | null => {
    const date: string = group.get('date')?.value ?? fallbackDate();
    const start: string = group.get('startTime')?.value ?? '';
    const end: string = group.get('endTime')?.value ?? '';

    // Missing values are reported by each control's own `required` validator.
    if (!date || !start || !end) {
      return null;
    }

    const startMinutes = toMinutes(start);
    const endMinutes = toMinutes(end);

    if (endMinutes <= startMinutes) {
      return { endNotAfterStart: true };
    }

    if (new Date(toLocalDateTime(date, start)).getTime() < startOfCurrentMinute()) {
      return { startsInPast: true };
    }

    if (startMinutes < toMinutes(OPENING_TIME) || endMinutes > toMinutes(CLOSING_TIME)) {
      return { outsideWorkingHours: true };
    }

    if (endMinutes - startMinutes > MAX_DURATION_MINUTES) {
      return { tooLong: true };
    }

    return null;
  };
}

/** The first slot-rule message for a form group, or null when the slot is valid. */
export function slotErrorMessage(errors: ValidationErrors | null): string | null {
  const key = Object.keys(errors ?? {}).find((errorKey) => errorKey in SLOT_ERROR_MESSAGES);
  return key ? SLOT_ERROR_MESSAGES[key] : null;
}

function startOfCurrentMinute(): number {
  const now = new Date();
  now.setSeconds(0, 0);
  return now.getTime();
}
