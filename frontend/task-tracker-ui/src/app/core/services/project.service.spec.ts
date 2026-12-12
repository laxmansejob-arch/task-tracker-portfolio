import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ProjectService } from './project.service';

describe('ProjectService', () => {
  let service: ProjectService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(ProjectService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('gets all projects', () => {
    let count = -1;
    service.getAll().subscribe((p) => (count = p.length));
    http.expectOne({ method: 'GET', url: '/api/projects' }).flush([{ id: 1 }, { id: 2 }]);
    expect(count).toBe(2);
  });

  it('creates with POST and updates with PUT', () => {
    const body = { name: 'X', description: null, startDate: '2026-01-01', dueDate: null };
    service.create(body).subscribe();
    service.update(7, body).subscribe();

    expect(http.expectOne({ method: 'POST', url: '/api/projects' }).request.body).toEqual(body);
    http.expectOne({ method: 'PUT', url: '/api/projects/7' });
  });

  it('deletes by id', () => {
    service.delete(3).subscribe();
    http.expectOne({ method: 'DELETE', url: '/api/projects/3' }).flush(null);
  });
});
