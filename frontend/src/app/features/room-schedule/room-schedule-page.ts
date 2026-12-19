import { DatePipe } from '@angular/common';
import { Component, OnDestroy, computed, effect, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { toErrorMessage } from '../../core/api-error';
import { BookingService } from '../../core/booking.service';
import { hasStarted, today } from '../../core/date-time';
import { Booking, Room } from '../../core/models';
import { RoomService } from '../../core/room.service';
import { BookingForm } from './booking-form';

@Component({
  selector: 'app-room-schedule-page',
  imports: [BookingForm, DatePipe, RouterLink],
  templateUrl: './room-schedule-page.html',
  styleUrl: './room-schedule-page.css',
})
export class RoomSchedulePage implements OnDestroy {
  private readonly roomService = inject(RoomService);
  private readonly bookingService = inject(BookingService);
  private readonly router = inject(Router);

  /** Route parameter `:id`. */
  readonly id = input.required<string>();
  /** Query parameter `?date=yyyy-MM-dd`; today when absent, so the URL can be shared. */
  readonly date = input<string>();

  protected readonly roomId = computed(() => Number(this.id()));
  protected readonly selectedDate = computed(() => this.date() || today());

  protected readonly room = signal<Room | null>(null);
  protected readonly bookings = signal<Booking[]>([]);
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly cancellingId = signal<number | null>(null);
  protected readonly cancelError = signal<string | null>(null);

  private bookingsRequest?: Subscription;

  constructor() {
    effect(() => this.loadRoom(this.roomId()));
    effect(() => this.loadBookings(this.roomId(), this.selectedDate()));
  }

  ngOnDestroy(): void {
    this.bookingsRequest?.unsubscribe();
  }

  protected changeDate(date: string): void {
    this.cancelError.set(null);
    this.router.navigate([], { queryParams: { date: date || null }, queryParamsHandling: 'merge' });
  }

  protected reload(): void {
    this.loadBookings(this.roomId(), this.selectedDate());
  }

  /** Mirrors the API rule: only bookings that have not started can be cancelled. */
  protected canCancel(booking: Booking): boolean {
    return !hasStarted(booking.startTime);
  }

  protected cancel(booking: Booking): void {
    if (!confirm(`Cancel "${booking.title}"? This can't be undone.`)) {
      return;
    }

    this.cancellingId.set(booking.id);
    this.cancelError.set(null);

    this.bookingService.cancel(booking.id).subscribe({
      next: () => {
        this.cancellingId.set(null);
        this.reload();
      },
      error: (error: unknown) => {
        this.cancellingId.set(null);
        this.cancelError.set(toErrorMessage(error));
        // The list may be stale (e.g. someone else already cancelled it).
        this.reload();
      },
    });
  }

  private loadRoom(roomId: number): void {
    this.roomService.getRooms().subscribe({
      next: (rooms) => this.room.set(rooms.find((room) => room.id === roomId) ?? null),
      // A failure here is not fatal: the bookings request reports the problem to the user.
      error: () => this.room.set(null),
    });
  }

  private loadBookings(roomId: number, date: string): void {
    // Drop a slower, older response so it can't overwrite the newest selection.
    this.bookingsRequest?.unsubscribe();
    this.loading.set(true);
    this.error.set(null);

    this.bookingsRequest = this.roomService.getBookings(roomId, date).subscribe({
      next: (bookings) => {
        this.bookings.set(bookings);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.bookings.set([]);
        this.error.set(toErrorMessage(error));
        this.loading.set(false);
      },
    });
  }
}
