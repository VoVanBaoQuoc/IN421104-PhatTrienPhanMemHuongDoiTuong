using EduHub.Domain.Entities;
using EduHub.Domain.Interfaces;

namespace EduHub.Application.Members;

public record CreateMemberCommand(string StudentId, string Name, string Email);

public class CreateMemberCommandHandler
{
    private readonly IMemberRepository _repository;

    public CreateMemberCommandHandler(IMemberRepository repository)
    {
        _repository = repository;
    }

    public async Task<Member> HandleAsync(CreateMemberCommand command, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(command.StudentId))
            throw new ArgumentException("Mã sinh viên không được để trống.");

        if (string.IsNullOrWhiteSpace(command.Name))
            throw new ArgumentException("Tên thành viên không được để trống.");

        if (string.IsNullOrWhiteSpace(command.Email) || !command.Email.Contains('@'))
            throw new ArgumentException("Email không hợp lệ.");

        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var existing = await _repository.GetByEmailAsync(normalizedEmail, ct);
        if (existing is not null)
            throw new InvalidOperationException($"Email '{normalizedEmail}' đã tồn tại.");

        var member = Member.Create(command.StudentId.Trim(), command.Name.Trim(), normalizedEmail);
        await _repository.AddAsync(member, ct);
        return member;
    }
}
