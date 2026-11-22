using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using TaskMate.Api.Contracts;
using TaskMate.Api.Domain;
using TaskMate.Api.Repositories;

namespace TaskMate.Api.Services;

public sealed class AuthService(
    IUserRepository users,
    IPendingRegistrationRepository pendingRegistrations,
    IPasswordHasher passwordHasher,
    IEmailSender emailSender,
    ITokenService tokenService,
    TimeProvider timeProvider) : IAuthService
{
    private const string DummyHash = "v1.600000.AAAAAAAAAAAAAAAAAAAAAA==.AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";

    public async Task<RegistrationResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        if (await users.FindByNormalizedEmailAsync(normalizedEmail, cancellationToken) is not null)
        {
            return new RegistrationResult(RegistrationFailureReason.EmailTaken);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var code = CreateVerificationCode();
        var registration = await pendingRegistrations.FindByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        if (registration is null)
        {
            registration = new PendingRegistration { CreatedAtUtc = now };
            pendingRegistrations.Add(registration);
        }

        registration.Name = request.Name.Trim();
        registration.Email = request.Email.Trim();
        registration.NormalizedEmail = normalizedEmail;
        registration.PasswordHash = passwordHasher.Hash(request.Password);
        registration.VerificationTokenHash = HashCode(normalizedEmail, code);
        registration.ExpiresAtUtc = now.AddMinutes(30);
        await pendingRegistrations.SaveChangesAsync(cancellationToken);

        try
        {
            await emailSender.SendVerificationEmailAsync(registration.Email, registration.Name, code, cancellationToken);
        }
        catch (EmailDeliveryException)
        {
            return new RegistrationResult(RegistrationFailureReason.EmailDeliveryFailed);
        }

        return new RegistrationResult(null);
    }

    public async Task<AuthResponse?> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        var registration = await pendingRegistrations.FindByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (registration is null)
        {
            return null;
        }
        if (registration.ExpiresAtUtc < now)
        {
            pendingRegistrations.Remove(registration);
            await pendingRegistrations.SaveChangesAsync(cancellationToken);
            return null;
        }
        if (registration.VerificationTokenHash != HashCode(normalizedEmail, request.Code))
        {
            return null;
        }

        if (await users.FindByNormalizedEmailAsync(registration.NormalizedEmail, cancellationToken) is not null)
        {
            pendingRegistrations.Remove(registration);
            await pendingRegistrations.SaveChangesAsync(cancellationToken);
            return null;
        }

        var user = new User
        {
            Name = registration.Name,
            Email = registration.Email,
            NormalizedEmail = registration.NormalizedEmail,
            PasswordHash = registration.PasswordHash,
            CreatedAtUtc = now
        };
        try
        {
            await users.AddAsync(user, cancellationToken);
        }
        catch (DbUpdateException)
        {
            return null;
        }

        pendingRegistrations.Remove(registration);
        await pendingRegistrations.SaveChangesAsync(cancellationToken);
        return CreateResponse(user);
    }

    public async Task<bool> ResendVerificationCodeAsync(ResendVerificationRequest request, CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        var registration = await pendingRegistrations.FindByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (registration is null || registration.ExpiresAtUtc < now)
        {
            if (registration is not null)
            {
                pendingRegistrations.Remove(registration);
                await pendingRegistrations.SaveChangesAsync(cancellationToken);
            }
            return false;
        }

        var code = CreateVerificationCode();
        registration.VerificationTokenHash = HashCode(normalizedEmail, code);
        registration.ExpiresAtUtc = now.AddMinutes(30);
        await pendingRegistrations.SaveChangesAsync(cancellationToken);
        try
        {
            await emailSender.SendVerificationEmailAsync(registration.Email, registration.Name, code, cancellationToken);
            return true;
        }
        catch (EmailDeliveryException)
        {
            return false;
        }
    }

    public async Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await users.FindByNormalizedEmailAsync(NormalizeEmail(request.Email), cancellationToken);
        if (user is null)
        {
            // Keep password-hash work similar for unknown emails while returning
            // a clearer message to the user-facing application.
            _ = passwordHasher.Verify(request.Password, DummyHash);
            return new LoginResult(null, LoginFailureReason.AccountNotFound);
        }

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return new LoginResult(null, LoginFailureReason.IncorrectPassword);
        }

        return new LoginResult(CreateResponse(user), null);
    }

    public async Task<UserSummary?> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId, cancellationToken);
        return user is null ? null : new UserSummary(user.Id, user.Name, user.Email);
    }

    public async Task<UserSummary?> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId, cancellationToken);
        if (user is null) return null;
        var normalizedEmail = NormalizeEmail(request.Email);
        var existing = await users.FindByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        if (existing is not null && existing.Id != userId) return null;
        user.Name = request.Name.Trim();
        user.Email = request.Email.Trim();
        user.NormalizedEmail = normalizedEmail;
        await users.SaveChangesAsync(cancellationToken);
        return new UserSummary(user.Id, user.Name, user.Email);
    }

    public async Task<bool> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId, cancellationToken);
        if (user is null || !passwordHasher.Verify(request.CurrentPassword, user.PasswordHash)) return false;
        user.PasswordHash = passwordHasher.Hash(request.NewPassword);
        await users.SaveChangesAsync(cancellationToken);
        return true;
    }

    private AuthResponse CreateResponse(User user)
    {
        var (token, expiresAtUtc) = tokenService.CreateAccessToken(user);
        return new AuthResponse(token, "Bearer", expiresAtUtc, new UserSummary(user.Id, user.Name, user.Email));
    }

    private static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    private static string CreateVerificationCode() => RandomNumberGenerator.GetInt32(100000, 1_000_000).ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static string HashCode(string normalizedEmail, string code) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{normalizedEmail}:{code}")));
}
