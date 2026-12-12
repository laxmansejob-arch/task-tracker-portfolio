import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { TaskService } from './task.service';

describe('TaskService', () => {
  let service: TaskService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(TaskService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('sends only the filters that have a value', () => {
    service.search({ projectId: 2, status: 'Done', priority: null, search: '', page: 1, pageSize: 10 }).subscribe();

    const req = http.expectOne((r) => r.url === '/api/tasks');
    expect(req.request.params.keys().sort()).toEqual(['page', 'pageSize', 'projectId', 'status']);
    expect(req.request.params.get('status')).toBe('Done');
  });

  it('patches only the status', () => {
    service.updateStatus(5, 'InProgress').subscribe();

    const req = http.expectOne({ method: 'PATCH', url: '/api/tasks/5/status' });
    expect(req.request.body).toEqual({ status: 'InProgress' });
  });
});
