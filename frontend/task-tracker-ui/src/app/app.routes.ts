import { Routes } from '@angular/router';

/** Every route has a title (WCAG 2.4.2) and lazy-loads its page component. */
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'projects' },
  {
    path: 'projects',
    title: 'Projects',
    loadComponent: () => import('./features/projects/project-list/project-list').then((m) => m.ProjectList),
  },
  {
    path: 'projects/new',
    title: 'New project',
    loadComponent: () => import('./features/projects/project-form/project-form').then((m) => m.ProjectForm),
  },
  {
    path: 'projects/:id',
    title: 'Project details',
    loadComponent: () => import('./features/projects/project-detail/project-detail').then((m) => m.ProjectDetail),
  },
  {
    path: 'projects/:id/edit',
    title: 'Edit project',
    loadComponent: () => import('./features/projects/project-form/project-form').then((m) => m.ProjectForm),
  },
  {
    path: 'tasks',
    title: 'Tasks',
    loadComponent: () => import('./features/tasks/task-list/task-list').then((m) => m.TaskList),
  },
  {
    path: 'tasks/new',
    title: 'New task',
    loadComponent: () => import('./features/tasks/task-form/task-form').then((m) => m.TaskForm),
  },
  {
    path: 'tasks/:id/edit',
    title: 'Edit task',
    loadComponent: () => import('./features/tasks/task-form/task-form').then((m) => m.TaskForm),
  },
  {
    path: '**',
    title: 'Page not found',
    loadComponent: () => import('./features/not-found/not-found').then((m) => m.NotFound),
  },
];
