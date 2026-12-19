import { Component, OnInit, inject, signal } from '@angular/core';
import { toErrorMessage } from '../../core/api-error';
import { Room } from '../../core/models';
import { RoomService } from '../../core/room.service';

@Component({
  selector: 'app-rooms-page',
  templateUrl: './rooms-page.html',
  styleUrl: './rooms-page.css',
})
export class RoomsPage implements OnInit {
  private readonly roomService = inject(RoomService);

  protected readonly rooms = signal<Room[]>([]);
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.loadRooms();
  }

  protected loadRooms(): void {
    this.loading.set(true);
    this.error.set(null);

    this.roomService.getRooms().subscribe({
      next: (rooms) => {
        this.rooms.set(rooms);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.error.set(toErrorMessage(error));
        this.loading.set(false);
      },
    });
  }
}
