using Ardalis.Result;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Auth.Data;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Shared.Configuration;
using Microsoft.Extensions.Options;
namespace SaaS.Modules.Auth.Register;
public sealed class RegisterAccountHandler(
    UserManager<AuthUserEntity> userManager,
    IPasswordHasher<AuthUserEntity> passwordHasher,
    AuthDbContext dbContext,
    TimeProvider timeProvider,
    IOptions<AuthenticationOptions> authenticationOptions)
    : IRequestHandler<RegisterAccountCommand, Result<AuthUser>>
{
    private static readonly AuthUserEntity DummyUser = new() { Id = "registration-dummy-user" };
    private static readonly string DummyPasswordHash =
        new PasswordHasher<AuthUserEntity>().HashPassword(DummyUser, "Dummy-Registration-9!");
    private static readonly TimeSpan MinimumResponseDuration = TimeSpan.FromMilliseconds(250);
    public async Task<Result<AuthUser>> Handle(
        RegisterAccountCommand request,
        CancellationToken cancellationToken)
    {
        var startedAt = timeProvider.GetTimestamp();
        try
        {
            return await HandleCoreAsync(request, cancellationToken);
        }
        finally
        {
            var remaining = MinimumResponseDuration - timeProvider.GetElapsedTime(startedAt);
            if (remaining > TimeSpan.Zero)
            {
                await Task.Delay(remaining, timeProvider, cancellationToken);
            }
        }
    }
    private async Task<Result<AuthUser>> HandleCoreAsync(
        RegisterAccountCommand request,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var displayName = request.DisplayName.Trim();
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Any(char.IsControl))
        {
            return RegistrationFailed();
        }
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            passwordHasher.VerifyHashedPassword(DummyUser, DummyPasswordHash, request.Password);
            if (existing.Status is not AuthAccountStatus.Pending ||
                existing.EmailConfirmed)
            {
                return RegistrationFailed();
            }
            await QueueVerificationAsync(existing, tolerateConflict: true, cancellationToken);
            return Result<AuthUser>.Success(existing.ToModel());
        }
        var user = new AuthUserEntity
        {
            Id = Guid.NewGuid().ToString("N"),
            UserName = email,
            Email = email,
            DisplayName = displayName,
            EmailConfirmed = false,
            Status = AuthAccountStatus.Pending
        };
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        try
        {
            var created = await userManager.CreateAsync(user, request.Password);
            if (!created.Succeeded)
            {
                if (transaction is not null)
                    await transaction.RollbackAsync(cancellationToken);
                return RegistrationFailed();
            }
            await QueueVerificationAsync(user, tolerateConflict: false, cancellationToken);
            if (transaction is not null)
                await transaction.CommitAsync(cancellationToken);
            return Result<AuthUser>.Success(user.ToModel());
        }
        catch (DbUpdateException)
        {
            if (transaction is not null)
                await transaction.RollbackAsync(cancellationToken);
            return RegistrationFailed();
        }
    }
    private async Task QueueVerificationAsync(
        AuthUserEntity user,
        bool tolerateConflict,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        if (user.VerificationEmailNextRequestAtUtc > now)
        {
            return;
        }
        user.VerificationEmailNextRequestAtUtc = now.AddSeconds(
            authenticationOptions.Value.VerificationEmailResendCooldownSeconds);
        user.ConcurrencyStamp = Guid.NewGuid().ToString();
        dbContext.VerificationEmailDeliveries.Add(new VerificationEmailDeliveryEntity
        {
            UserId = user.Id,
            RequestedAtUtc = now,
            NextAttemptAtUtc = now
        });
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException) when (tolerateConflict)
        {
            dbContext.ChangeTracker.Clear();
        }
        catch (DbUpdateException) when (tolerateConflict)
        {
            dbContext.ChangeTracker.Clear();
        }
    }
    private static Result<AuthUser> RegistrationFailed() =>
        Result<AuthUser>.Invalid(new ValidationError
        {
            Identifier = "Registration",
            ErrorMessage = "Registration could not be completed with those details."
        });
}
