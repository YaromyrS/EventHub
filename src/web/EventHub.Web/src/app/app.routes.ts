import { Routes } from '@angular/router';
import { Layout } from './components/layout/layout';

export const routes: Routes = [
  {
    path: '',
    component: Layout,
    children: [
      { path: '', redirectTo: 'events', pathMatch: 'full' },
      {
        path: 'events',
        loadComponent: () =>
          import('./components/event-list/event-list').then(m => m.EventList)
      },
      {
        path: 'create',
        loadComponent: () =>
          import('./components/event-form/event-form').then(m => m.EventForm)
      }
    ]
  }
];
