import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl, FormGroup } from '@angular/forms';
import { Router, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { ProjectService } from '../../../core/services/project.service';
import { ProjectForm, dueAfterStart } from './project-form';

describe('ProjectForm', () => {
  let fixture: ComponentFixture<ProjectForm>;
  let el: HTMLElement;
  const projectService = { create: vi.fn(), update: vi.fn(), getById: vi.fn() };

  beforeEach(async () => {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [ProjectForm],
      providers: [provideRouter([]), { provide: ProjectService, useValue: projectService }],
    }).compileComponents();

    fixture = TestBed.createComponent(ProjectForm);
    el = fixture.nativeElement;
    await fixture.whenStable();
  });

  const input = (id: string) => el.querySelector<HTMLInputElement>(`#${id}`)!;
  const submit = async () => {
    el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();
  };

  it('labels every input', () => {
    for (const field of el.querySelectorAll('input, textarea, select')) {
      expect(el.querySelector(`label[for="${field.id}"]`), field.id).not.toBeNull();
    }
  });

  it('shows an error summary and accessible inline errors when submitted empty', async () => {
    await submit();

    const summary = el.querySelector('.error-summary')!;
    expect(summary.textContent).toContain('There is a problem');
    expect(summary.querySelector('a')!.getAttribute('href')).toBe('#project-name');

    const name = input('project-name');
    expect(name.getAttribute('aria-invalid')).toBe('true');
    expect(name.getAttribute('aria-describedby')).toBe('project-name-error');
    expect(el.querySelector('#project-name-error')!.textContent).toContain('Name is required.');
    expect(projectService.create).not.toHaveBeenCalled();
  });

  it('creates the project with trimmed values and navigates to it', async () => {
    projectService.create.mockReturnValue(of({ id: 42, name: 'Website' }));
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    input('project-name').value = '  Website  ';
    input('project-name').dispatchEvent(new Event('input'));
    await submit();

    expect(projectService.create).toHaveBeenCalledWith(expect.objectContaining({ name: 'Website', description: null }));
    expect(navigate).toHaveBeenCalledWith(['/projects', 42]);
  });

  describe('dueAfterStart validator', () => {
    const form = (start: string, due: string) => {
      const g = new FormGroup({ startDate: new FormControl(start), dueDate: new FormControl(due) });
      return dueAfterStart(g.controls.dueDate);
    };

    it('rejects a due date before the start date', () => {
      expect(form('2026-05-01', '2026-04-30')).toEqual({ dateOrder: 'Due date must be on or after the start date.' });
    });

    it('accepts the same day or an empty due date', () => {
      expect(form('2026-05-01', '2026-05-01')).toBeNull();
      expect(form('2026-05-01', '')).toBeNull();
    });
  });
});
