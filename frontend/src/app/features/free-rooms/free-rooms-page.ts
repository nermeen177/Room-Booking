import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { toErrorMessage } from '../../core/api-error';
import {
  CLOSING_TIME,
  OPENING_TIME,
  slotErrorMessage,
  slotValidator,
} from '../../core/booking-validators';
import { toLocalDateTime, today } from '../../core/date-time';
import { Room } from '../../core/models';
import { RoomService } from '../../core/room.service';

@Component({
  selector: 'app-free-rooms-page',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './free-rooms-page.html',
  styleUrl: './free-rooms-page.css',
})
export class FreeRoomsPage {
  private readonly roomService = inject(RoomService);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  protected readonly openingTime = OPENING_TIME;
  protected readonly closingTime = CLOSING_TIME;

  /** Null until the first search, so "no results" is only shown after one has run. */
  protected readonly rooms = signal<Room[] | null>(null);
  /** The day of the last successful search; result links open the schedule on that day. */
  protected readonly searchedDate = signal(today());
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = this.formBuilder.group(
    {
      date: [today(), Validators.required],
      startTime: ['', Validators.required],
      endTime: ['', Validators.required],
      minCapacity: [1, [Validators.required, Validators.min(1)]],
    },
    { validators: slotValidator() },
  );

  protected get slotError(): string | null {
    const { startTime, endTime } = this.form.controls;
    const timesEntered = (startTime.dirty || startTime.touched) && (endTime.dirty || endTime.touched);
    return timesEntered ? slotErrorMessage(this.form.errors) : null;
  }

  protected showError(controlName: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[controlName];
    return control.invalid && (control.dirty || control.touched);
  }

  protected search(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { date, startTime, endTime, minCapacity } = this.form.getRawValue();
    this.loading.set(true);
    this.error.set(null);

    this.roomService
      .getAvailableRooms(
        toLocalDateTime(date, startTime),
        toLocalDateTime(date, endTime),
        minCapacity,
      )
      .subscribe({
        next: (rooms) => {
          this.rooms.set(rooms);
          this.searchedDate.set(date);
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.rooms.set(null);
          this.error.set(toErrorMessage(error));
          this.loading.set(false);
        },
      });
  }
}
