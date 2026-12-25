using EduHub.Application.Members;
using EduHub.Domain.Entities;
using EduHub.Domain.Interfaces;
using Moq;

namespace EduHub.Tests.Members;

public class MemberHandlerTests
{
    [Fact]
    public async Task CreateMember_WithValidData_ReturnsCreatedMember()
    {
        // Arrange
        var mockRepo = new Mock<IMemberRepository>();
        mockRepo.Setup(r => r.GetByEmailAsync("an@dthu.edu.vn", default))
                .ReturnsAsync((Member?)null);
        var handler = new CreateMemberCommandHandler(mockRepo.Object);
        var command = new CreateMemberCommand("0024419350", "Nguyễn Văn An", " AN@DTHU.EDU.VN ");

        // Act
        var result = await handler.HandleAsync(command);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("0024419350", result.StudentId);
        Assert.Equal("Nguyễn Văn An", result.Name);
        Assert.Equal("an@dthu.edu.vn", result.Email);
        mockRepo.Verify(r => r.AddAsync(It.IsAny<Member>(), default), Times.Once);
    }

    [Fact]
    public async Task CreateMember_WithInvalidEmail_ThrowsArgumentException()
    {
        // Arrange
        var mockRepo = new Mock<IMemberRepository>();
        var handler = new CreateMemberCommandHandler(mockRepo.Object);
        var command = new CreateMemberCommand("0024419350", "Nguyễn Văn An", "invalid-email");

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => handler.HandleAsync(command));
        mockRepo.Verify(r => r.AddAsync(It.IsAny<Member>(), default), Times.Never);
    }

    [Fact]
    public async Task CreateMember_WithDuplicateEmail_ThrowsInvalidOperationException()
    {
        // Arrange
        var existing = Member.Create("0024419350", "Nguyễn Văn An", "an@dthu.edu.vn");
        var mockRepo = new Mock<IMemberRepository>();
        mockRepo.Setup(r => r.GetByEmailAsync("an@dthu.edu.vn", default))
                .ReturnsAsync(existing);
        var handler = new CreateMemberCommandHandler(mockRepo.Object);
        var command = new CreateMemberCommand("0024419351", "Trần Thị Bình", "an@dthu.edu.vn");

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(command));
        mockRepo.Verify(r => r.AddAsync(It.IsAny<Member>(), default), Times.Never);
    }

    [Fact]
    public async Task GetMemberById_WhenIdExists_ReturnsMember()
    {
        // Arrange
        var member = Member.Create("0024419350", "Nguyễn Văn An", "an@dthu.edu.vn");
        var mockRepo = new Mock<IMemberRepository>();
        mockRepo.Setup(r => r.GetByIdAsync(member.Id, default))
                .ReturnsAsync(member);
        var handler = new GetMemberByIdQueryHandler(mockRepo.Object);

        // Act
        var result = await handler.HandleAsync(new GetMemberByIdQuery(member.Id));

        // Assert
        Assert.NotNull(result);
        Assert.Equal(member.Id, result!.Id);
        Assert.Equal("an@dthu.edu.vn", result.Email);
    }

    [Fact]
    public async Task GetMemberById_WhenIdDoesNotExist_ReturnsNull()
    {
        // Arrange
        var missingId = Guid.NewGuid();
        var mockRepo = new Mock<IMemberRepository>();
        mockRepo.Setup(r => r.GetByIdAsync(missingId, default))
                .ReturnsAsync((Member?)null);
        var handler = new GetMemberByIdQueryHandler(mockRepo.Object);

        // Act
        var result = await handler.HandleAsync(new GetMemberByIdQuery(missingId));

        // Assert
        Assert.Null(result);
    }
}
