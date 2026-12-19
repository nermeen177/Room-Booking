export interface Room {
  id: number;
  name: string;
  capacity: number;
  floor: number;
}

/** Times are office-local wall-clock strings without an offset, e.g. "2030-01-07T09:00:00". */
export interface Booking {
  id: number;
  roomId: number;
  title: string;
  bookedBy: string;
  startTime: string;
  endTime: string;
  createdAt: string;
}

export interface CreateBookingRequest {
  roomId: number;
  title: string;
  bookedBy: string;
  startTime: string;
  endTime: string;
}
