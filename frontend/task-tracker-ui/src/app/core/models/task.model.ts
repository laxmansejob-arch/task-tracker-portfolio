export const TASK_STATUSES = ['ToDo', 'InProgress', 'Done'] as const;
export type TaskStatus = (typeof TASK_STATUSES)[number];

export const TASK_PRIORITIES = ['Low', 'Medium', 'High'] as const;
export type TaskPriority = (typeof TASK_PRIORITIES)[number];

/** Human-readable labels; the API sends the enum names. */
export const STATUS_LABELS: Record<TaskStatus, string> = {
  ToDo: 'To do',
  InProgress: 'In progress',
  Done: 'Done',
};

export interface Task {
  id: number;
  projectId: number;
  projectName: string;
  title: string;
  description: string | null;
  status: TaskStatus;
  priority: TaskPriority;
  dueDate: string | null;
  completedAtUtc: string | null;
  isOverdue: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
}

/** Body for POST /api/tasks and PUT /api/tasks/{id}. */
export interface SaveTaskRequest {
  projectId: number;
  title: string;
  description: string | null;
  status: TaskStatus;
  priority: TaskPriority;
  dueDate: string | null;
}

/** Query string for GET /api/tasks. Empty values are left out of the request. */
export interface TaskQuery {
  projectId?: number | null;
  status?: TaskStatus | null;
  priority?: TaskPriority | null;
  search?: string | null;
  page?: number;
  pageSize?: number;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}
