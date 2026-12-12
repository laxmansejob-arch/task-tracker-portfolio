using FluentValidation;
using TaskTracker.Application.Abstractions;
using TaskTracker.Application.Common;
using TaskTracker.Application.Dtos;
using TaskTracker.Application.Mapping;
using TaskTracker.Domain.Entities;

namespace TaskTracker.Application.Services;

/// <summary>
/// Use cases for projects: validate input, apply rules, call the repository, commit, map to DTOs.
/// Controllers stay thin and only translate HTTP to these calls.
/// </summary>
public sealed class ProjectService(
    IProjectRepository projects,
    IUnitOfWork unitOfWork,
    IValidator<CreateProjectRequest> createValidator,
    IValidator<UpdateProjectRequest> updateValidator) : IProjectService
{
    public async Task<IReadOnlyList<ProjectDto>> GetAllAsync(CancellationToken ct = default)
    {
        var rows = await projects.GetAllWithCountsAsync(ct);
        return rows.Select(r => r.ToDto()).ToList();
    }

    public async Task<ProjectDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var row = await projects.GetWithCountsAsync(id, ct) ?? throw new NotFoundException("Project", id);
        return row.ToDto();
    }

    public async Task<ProjectDto> CreateAsync(CreateProjectRequest request, CancellationToken ct = default)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);
        await EnsureNameIsUniqueAsync(request.Name, excludeId: null, ct);

        var project = new Project
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            StartDate = request.StartDate,
            DueDate = request.DueDate
        };

        projects.Add(project);
        await unitOfWork.SaveChangesAsync(ct);

        return new ProjectWithCounts(project, 0, 0).ToDto();
    }

    public async Task<ProjectDto> UpdateAsync(int id, UpdateProjectRequest request, CancellationToken ct = default)
    {
        await updateValidator.ValidateAndThrowAsync(request, ct);

        var project = await projects.GetByIdAsync(id, ct) ?? throw new NotFoundException("Project", id);
        await EnsureNameIsUniqueAsync(request.Name, excludeId: id, ct);

        project.Name = request.Name.Trim();
        project.Description = request.Description?.Trim();
        project.StartDate = request.StartDate;
        project.DueDate = request.DueDate;

        await unitOfWork.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var project = await projects.GetByIdAsync(id, ct) ?? throw new NotFoundException("Project", id);
        projects.Remove(project); // tasks are removed by the cascade delete configured in EF
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task EnsureNameIsUniqueAsync(string name, int? excludeId, CancellationToken ct)
    {
        if (await projects.NameExistsAsync(name.Trim(), excludeId, ct))
            throw new ConflictException($"A project named '{name.Trim()}' already exists.");
    }
}
