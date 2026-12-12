import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { Task } from '../../../core/models/task.model';
import { ProjectService } from '../../../core/services/project.service';
import { TaskService } from '../../../core/services/task.service';
import { TaskList } from './task-list';

const task = (id: number, overrides: Partial<Task> = {}): Task => ({
  id, projectId: 1, projectName: 'Website', title: `Task ${id}`, description: null,
  status: 'ToDo', priority: 'Medium', dueDate: null, completedAtUtc: null, isOverdue: false,
  createdAtUtc: '', updatedAtUtc: '', ...overrides,
});

describe('TaskList', () => {
  let fixture: ComponentFixture<TaskList>;
  let el: HTMLElement;
  const taskService = { search: vi.fn(), updateStatus: vi.fn(), delete: vi.fn() };

  beforeEach(async () => {
    vi.clearAllMocks();
    taskService.search.mockReturnValue(of({
      items: [task(1, { isOverdue: true, dueDate: '2026-01-01' }), task(2, { status: 'Done' })],
      page: 1, pageSize: 10, totalCount: 12, totalPages: 2,
    }));

    await TestBed.configureTestingModule({
      imports: [TaskList],
      providers: [
        provideRouter([]),
        { provide: TaskService, useValue: taskService },
        { provide: ProjectService, useValue: { getAll: () => of([{ id: 1, name: 'Website' }]) } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TaskList);
    el = fixture.nativeElement;
    await fixture.whenStable();
  });

  it('renders a row per task with row headers and announces the result range', () => {
    expect(el.querySelectorAll('tbody tr').length).toBe(2);
    expect(el.querySelector('tbody th[scope=row]')!.textContent).toContain('Task 1');
    expect(el.querySelector('[role=status]')!.textContent).toContain('Showing 1–10 of 12 tasks');
  });

  it('marks overdue tasks with text, not only color', () => {
    expect(el.querySelector('tbody tr .tag--overdue')!.textContent).toContain('Overdue');
  });

  it('gives each inline status select a unique accessible label', () => {
    const label = el.querySelector('label[for="status-1"]')!;
    expect(label.textContent).toContain('Status of Task 1');
  });

  it('requests the next page from the pagination control', async () => {
    const next = [...el.querySelectorAll<HTMLButtonElement>('.pagination button')].find((b) => b.textContent!.includes('Next'))!;
    next.click();
    await fixture.whenStable();

    expect(taskService.search).toHaveBeenLastCalledWith(expect.objectContaining({ page: 2 }));
  });

  it('updates the status through the API when the select changes', async () => {
    taskService.updateStatus.mockReturnValue(of(task(1, { status: 'Done' })));
    const select = el.querySelector<HTMLSelectElement>('#status-1')!;
    select.value = 'Done';
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();

    expect(taskService.updateStatus).toHaveBeenCalledWith(1, 'Done');
  });
});
