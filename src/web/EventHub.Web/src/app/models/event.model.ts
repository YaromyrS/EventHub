export enum EventType {
  PageView = 'PageView',
  Click = 'Click',
  Purchase = 'Purchase'
}

export interface EventModel {
  id: string;
  userId: string;
  type: EventType;
  description: string;
  createdAt: string;
}

export interface CreateEventRequest {
  userId: string;
  type: EventType;
  description: string;
}

export interface CreateEventResponse {
  id: string;
  message: string;
}

export function isCreateEventResponse(value: unknown): value is CreateEventResponse {
  if (!value || typeof value !== 'object') {
    return false;
  }

  const candidate = value as Record<string, unknown>;
  return typeof candidate['id'] === 'string' && typeof candidate['message'] === 'string';
}

export interface EventFilterRequest {
  type?: EventType;
  userId?: string;
  fromDate?: string;
  toDate?: string;
  sortBy?: string;
  sortDescending?: boolean;
  page?: number;
  pageSize?: number;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}
