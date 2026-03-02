import { Component, OnInit, signal, computed, DestroyRef, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EventService } from '../../services/event.service';
import {
  EventModel,
  EventType,
  EventFilterRequest,
  PagedResult
} from '../../models/event.model';

@Component({
  selector: 'app-event-list',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './event-list.html',
  styleUrls: ['./event-list.scss']
})
export class EventList implements OnInit {
  private readonly destroyRef = inject(DestroyRef);

  events = signal<EventModel[]>([]);
  totalCount = signal(0);
  loading = signal(false);
  error = signal<string | null>(null);

  // Filter state
  filterType = signal<EventType | ''>('');
  filterUserId = signal('');
  filterFromDate = signal('');
  filterToDate = signal('');

  // Sort state
  sortBy = signal('createdAt');
  sortDescending = signal(true);

  // Pagination state
  page = signal(1);
  pageSize = signal(20);

  totalPages = computed(() => Math.ceil(this.totalCount() / this.pageSize()) || 1);
  eventTypes = Object.values(EventType);
  pageSizeOptions = [10, 20, 50];

  private userIdDebounceTimer: ReturnType<typeof setTimeout> | null = null;

  constructor(private readonly eventService: EventService) {}

  ngOnInit(): void {
    this.loadEvents();

    this.eventService.eventCreated$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.loadEvents());
  }

  loadEvents(): void {
    this.loading.set(true);
    this.error.set(null);

    const filter: EventFilterRequest = {
      page: this.page(),
      pageSize: this.pageSize(),
      sortBy: this.sortBy(),
      sortDescending: this.sortDescending()
    };

    const type = this.filterType();
    if (type) {
      filter.type = type;
    }
    if (this.filterUserId()) {
      filter.userId = this.filterUserId();
    }
    if (this.filterFromDate()) {
      filter.fromDate = this.filterFromDate();
    }
    if (this.filterToDate()) {
      filter.toDate = this.filterToDate();
    }

    this.eventService.getEvents(filter).subscribe({
      next: (result: PagedResult<EventModel>) => {
        this.events.set(result.items);
        this.totalCount.set(result.totalCount);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set('Failed to load events. Please try again.');
        this.loading.set(false);
        console.error('Error loading events:', err);
      }
    });
  }

  applyFilters(): void {
    this.page.set(1);
    this.loadEvents();
  }

  onTypeChange(value: EventType | ''): void {
    this.filterType.set(value);
    this.page.set(1);
    this.loadEvents();
  }

  onUserIdChange(value: string): void {
    this.filterUserId.set(value);

    if (this.userIdDebounceTimer) {
      clearTimeout(this.userIdDebounceTimer);
    }

    this.userIdDebounceTimer = setTimeout(() => {
      this.page.set(1);
      this.loadEvents();
    }, 300);
  }

  onFromDateChange(value: string): void {
    this.filterFromDate.set(value);
    this.page.set(1);
    this.loadEvents();
  }

  onToDateChange(value: string): void {
    this.filterToDate.set(value);
    this.page.set(1);
    this.loadEvents();
  }

  clearFilters(): void {
    if (this.userIdDebounceTimer) {
      clearTimeout(this.userIdDebounceTimer);
      this.userIdDebounceTimer = null;
    }

    this.filterType.set('');
    this.filterUserId.set('');
    this.filterFromDate.set('');
    this.filterToDate.set('');
    this.page.set(1);
    this.loadEvents();
  }

  sort(column: string): void {
    if (this.sortBy() === column) {
      this.sortDescending.update(v => !v);
    } else {
      this.sortBy.set(column);
      this.sortDescending.set(true);
    }
    this.page.set(1);
    this.loadEvents();
  }

  getSortIcon(column: string): string {
    if (this.sortBy() !== column) return '↕';
    return this.sortDescending() ? '↓' : '↑';
  }

  goToPage(p: number): void {
    if (p < 1 || p > this.totalPages()) return;
    this.page.set(p);
    this.loadEvents();
  }

  onPageSizeChange(size: number): void {
    this.pageSize.set(size);
    this.page.set(1);
    this.loadEvents();
  }

  formatDate(dateString: string): string {
    return new Date(dateString).toLocaleString();
  }
}
