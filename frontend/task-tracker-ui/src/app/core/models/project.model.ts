export interface Project {
  id: number;
  name: string;
  description: string | null;
  startDate: string; // ISO date, yyyy-MM-dd
  dueDate: string | null;
  totalTasks: number;
  completedTasks: number;
  percentComplete: number;
  createdAtUtc: string;
  updatedAtUtc: string;
}

/** Body for POST /api/projects and PUT /api/projects/{id}. */
export interface SaveProjectRequest {
  name: string;
  description: string | null;
  startDate: string;
  dueDate: string | null;
}
