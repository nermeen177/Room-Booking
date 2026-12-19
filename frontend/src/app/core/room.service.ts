import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { Booking, Room } from './models';

@Injectable({ providedIn: 'root' })
export class RoomService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/rooms`;

  getRooms(): Observable<Room[]> {
    return this.http.get<Room[]>(this.baseUrl);
  }

  /** Bookings for one room on one day (`date` as yyyy-MM-dd), ordered by start time. */
  getBookings(roomId: number, date: string): Observable<Booking[]> {
    return this.http.get<Booking[]>(`${this.baseUrl}/${roomId}/bookings`, { params: { date } });
  }

  /** Rooms free for the whole slot with at least `minCapacity` seats. */
  getAvailableRooms(start: string, end: string, minCapacity: number): Observable<Room[]> {
    return this.http.get<Room[]>(`${this.baseUrl}/available`, {
      params: { start, end, minCapacity },
    });
  }
}
