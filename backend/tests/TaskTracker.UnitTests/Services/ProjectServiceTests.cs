using FluentAssertions;
using FluentValidation;
using Moq;
using TaskTracker.Application.Abstractions;
using TaskTracker.Application.Common;
using TaskTracker.Application.Dtos;
using TaskTracker.Application.Services;
using TaskTracker.Application.Validation;
using TaskTracker.Domain.Entities;

namespace TaskTracker.UnitTests.Services;

public class ProjectServiceTests
{
    private readonly Mock<IProjectRepository> _repo = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly ProjectService _sut;

    public ProjectServiceTests()
    {
        _sut = new ProjectService(_repo.Object, _uow.Object,
            new CreateProjectRequestValidator(), new UpdateProjectRequestValidator());
    }

    [Fact]
    public async Task GetAll_maps_counts_to_percent_complete()
    {
        var project = new Project { Id = 1, Name = "Website" };
        _repo.Setup(r => r.GetAllWithCountsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ProjectWithCounts(project, TotalTasks: 3, CompletedTasks: 1)]);

        var result = await _sut.GetAllAsync();

        result.Should().ContainSingle().Which.PercentComplete.Should().Be(33);
    }

    [Fact]
    public async Task GetById_throws_not_found_for_unknown_id()
    {
        _repo.Setup(r => r.GetWithCountsAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProjectWithCounts?)null);

        var act = () => _sut.GetByIdAsync(99);

        await act.Should().ThrowAsync<NotFoundException>().WithMessage("*99*");
    }

    [Fact]
    public async Task Create_trims_input_adds_and_saves()
    {
        Project? added = null;
        _repo.Setup(r => r.Add(It.IsAny<Project>())).Callback<Project>(p => added = p);

        var dto = await _sut.CreateAsync(new CreateProjectRequest("  Website  ", " Redesign ", new(2026, 1, 1), null));

        added!.Name.Should().Be("Website");
        added.Description.Should().Be("Redesign");
        dto.TotalTasks.Should().Be(0);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_with_invalid_request_throws_and_does_not_save()
    {
        var act = () => _sut.CreateAsync(new CreateProjectRequest("", null, new(2026, 1, 1), null));

        await act.Should().ThrowAsync<ValidationException>();
        _repo.Verify(r => r.Add(It.IsAny<Project>()), Times.Never);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_with_duplicate_name_throws_conflict()
    {
        _repo.Setup(r => r.NameExistsAsync("Website", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var act = () => _sut.CreateAsync(new CreateProjectRequest("Website", null, new(2026, 1, 1), null));

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Update_unknown_project_throws_not_found()
    {
        _repo.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync((Project?)null);

        var act = () => _sut.UpdateAsync(5, new UpdateProjectRequest("X", null, new(2026, 1, 1), null));

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Delete_removes_and_saves()
    {
        var project = new Project { Id = 3, Name = "Old" };
        _repo.Setup(r => r.GetByIdAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        await _sut.DeleteAsync(3);

        _repo.Verify(r => r.Remove(project), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
