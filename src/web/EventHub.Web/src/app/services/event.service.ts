import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { map, Observable, Subject, tap } from 'rxjs';
import {
  CreateEventRequest,
  CreateEventResponse,
  EventFilterRequest,
  EventModel,
  PagedResult,
  isCreateEventResponse
} from '../models/event.model';
import { environment } from '../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class EventService {
  private readonly baseUrl = `${environment.apiUrl}/events`;
  private readonly eventCreatedSubject = new Subject<void>();
  readonly eventCreated$ = this.eventCreatedSubject.asObservable();

  constructor(private readonly http: HttpClient) {}

  createEvent(request: CreateEventRequest): Observable<CreateEventResponse> {
    return this.http.post<unknown>(this.baseUrl, request).pipe(
      map((response) => {
        if (!isCreateEventResponse(response)) {
          throw new Error('Unexpected response format from create event API.');
        }
        return response;
      }),
      tap(() => this.eventCreatedSubject.next())
    );
  }

  getEvents(filter: EventFilterRequest): Observable<PagedResult<EventModel>> {
    let params = new HttpParams();

    if (filter.type) {
      params = params.set('type', filter.type);
    }
    if (filter.userId) {
      params = params.set('userId', filter.userId);
    }
    if (filter.fromDate) {
      params = params.set('fromDate', filter.fromDate);
    }
    if (filter.toDate) {
      params = params.set('toDate', filter.toDate);
    }
    if (filter.sortBy) {
      params = params.set('sortBy', filter.sortBy);
    }
    if (filter.sortDescending !== undefined) {
      params = params.set('sortDescending', filter.sortDescending.toString());
    }
    if (filter.page) {
      params = params.set('page', filter.page.toString());
    }
    if (filter.pageSize) {
      params = params.set('pageSize', filter.pageSize.toString());
    }

    return this.http.get<PagedResult<EventModel>>(this.baseUrl, { params });
  }
}
