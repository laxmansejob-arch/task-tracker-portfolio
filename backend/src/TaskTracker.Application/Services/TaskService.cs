using FluentValidation;
using FluentValidation.Results;
using TaskTracker.Application.Abstractions;
using TaskTracker.Application.Common;
using TaskTracker.Application.Dtos;
using TaskTracker.Application.Mapping;
using TaskTracker.Domain.Entities;

namespace TaskTracker.Application.Services;

public sealed class TaskService(
    ITaskRepository tasks,
    IProjectRepository projects,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    IValidator<TaskQuery> queryValidator,
    IValidator<CreateTaskRequest> createValidator,
    IValidator<UpdateTaskRequest> updateValidator,
    IValidator<UpdateTaskStatusRequest> statusValidator) : ITaskService
{
    private DateTime UtcNow => clock.GetUtcNow().UtcDateTime;
    private DateOnly Today => DateOnly.FromDateTime(UtcNow);

    public async Task<PagedResult<TaskDto>> SearchAsync(TaskQuery query, CancellationToken ct = default)
    {
        await queryValidator.ValidateAndThrowAsync(query, ct);

        var (items, total) = await tasks.SearchAsync(query, ct);
        var today = Today;
        return new PagedResult<TaskDto>(items.Select(t => t.ToDto(today)).ToList(), query.Page, query.PageSize, total);
    }

    public async Task<TaskDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var task = await tasks.GetByIdAsync(id, ct) ?? throw new NotFoundException("Task", id);
        return task.ToDto(Today);
    }

    public async Task<TaskDto> CreateAsync(CreateTaskRequest request, CancellationToken ct = default)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);
        await EnsureProjectExistsAsync(request.ProjectId, ct);

        var task = new TaskItem
        {
            ProjectId = request.ProjectId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Priority = request.Priority,
            DueDate = request.DueDate
        };
        task.SetStatus(request.Status, UtcNow);

        tasks.Add(task);
        await unitOfWork.SaveChangesAsync(ct);

        return await GetByIdAsync(task.Id, ct); // reload so ProjectName is populated
    }

    public async Task<TaskDto> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken ct = default)
    {
        await updateValidator.ValidateAndThrowAsync(request, ct);

        var task = await tasks.GetByIdAsync(id, ct) ?? throw new NotFoundException("Task", id);
        if (task.ProjectId != request.ProjectId)
            await EnsureProjectExistsAsync(request.ProjectId, ct);

        task.ProjectId = request.ProjectId;
        task.Title = request.Title.Trim();
        task.Description = request.Description?.Trim();
        task.Priority = request.Priority;
        task.DueDate = request.DueDate;
        task.SetStatus(request.Status, UtcNow);

        await unitOfWork.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<TaskDto> UpdateStatusAsync(int id, UpdateTaskStatusRequest request, CancellationToken ct = default)
    {
        await statusValidator.ValidateAndThrowAsync(request, ct);

        var task = await tasks.GetByIdAsync(id, ct) ?? throw new NotFoundException("Task", id);
        task.SetStatus(request.Status, UtcNow);

        await unitOfWork.SaveChangesAsync(ct);
        return task.ToDto(Today);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var task = await tasks.GetByIdAsync(id, ct) ?? throw new NotFoundException("Task", id);
        tasks.Remove(task);
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>
    /// A missing project is reported as a validation error on ProjectId (400),
    /// because it's a problem with the request body, not a missing URL resource (404).
    /// </summary>
    private async Task EnsureProjectExistsAsync(int projectId, CancellationToken ct)
    {
        if (!await projects.ExistsAsync(projectId, ct))
            throw new ValidationException([new ValidationFailure("ProjectId", $"Project {projectId} does not exist.")]);
    }
}
