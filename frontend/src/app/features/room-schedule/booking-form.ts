import { Component, effect, inject, input, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { isConflict, toErrorMessage } from '../../core/api-error';
import { BookingService } from '../../core/booking.service';
import {
  CLOSING_TIME,
  OPENING_TIME,
  notBlank,
  slotErrorMessage,
  slotValidator,
} from '../../core/booking-validators';
import { toLocalDateTime } from '../../core/date-time';

const MAX_TEXT_LENGTH = 100;

@Component({
  selector: 'app-booking-form',
  imports: [ReactiveFormsModule],
  templateUrl: './booking-form.html',
  styleUrl: './booking-form.css',
})
export class BookingForm {
  private readonly bookingService = inject(BookingService);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  readonly roomId = input.required<number>();
  /**
   * The day being booked, as yyyy-MM-dd. Not `required`: the form's validator reads it while the
   * form is built, which is before Angular has set any inputs.
   */
  readonly date = input('');

  /** Emitted when the room's bookings may have changed: after a booking, or after a conflict. */
  readonly scheduleChanged = output<void>();

  protected readonly maxTextLength = MAX_TEXT_LENGTH;
  protected readonly openingTime = OPENING_TIME;
  protected readonly closingTime = CLOSING_TIME;

  protected readonly saving = signal(false);
  protected readonly apiError = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);

  protected readonly form = this.formBuilder.group(
    {
      title: ['', [notBlank, Validators.maxLength(MAX_TEXT_LENGTH)]],
      bookedBy: ['', [notBlank, Validators.maxLength(MAX_TEXT_LENGTH)]],
      startTime: ['', Validators.required],
      endTime: ['', Validators.required],
    },
    { validators: slotValidator(() => this.date()) },
  );

  constructor() {
    // The slot rules depend on the selected day, so re-check them when it changes.
    effect(() => {
      this.date();
      this.form.updateValueAndValidity();
      this.clearMessages();
    });
  }

  /** The broken slot rule, shown once the user has filled in both times. */
  protected get slotError(): string | null {
    const { startTime, endTime } = this.form.controls;
    const timesEntered = (startTime.dirty || startTime.touched) && (endTime.dirty || endTime.touched);
    return timesEntered ? slotErrorMessage(this.form.errors) : null;
  }

  protected showError(controlName: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[controlName];
    return control.invalid && (control.dirty || control.touched);
  }

  protected submit(): void {
    this.clearMessages();

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { title, bookedBy, startTime, endTime } = this.form.getRawValue();
    this.saving.set(true);

    this.bookingService
      .create({
        roomId: this.roomId(),
        title: title.trim(),
        bookedBy: bookedBy.trim(),
        startTime: toLocalDateTime(this.date(), startTime),
        endTime: toLocalDateTime(this.date(), endTime),
      })
      .subscribe({
        next: (booking) => {
          this.saving.set(false);
          this.successMessage.set(`"${booking.title}" is booked.`);
          // Keep the name: the same person often books more than one slot.
          this.form.reset({ bookedBy });
          this.scheduleChanged.emit();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.apiError.set(toErrorMessage(error));
          if (isConflict(error)) {
            // Show the booking that took the slot.
            this.scheduleChanged.emit();
          }
        },
      });
  }

  private clearMessages(): void {
    this.apiError.set(null);
    this.successMessage.set(null);
  }
}
