using Distribucion.Application.DTOs.Authentication;
using Distribucion.Application.Interfaces;
using Microsoft.AspNetCore.Identity;
using System.Net.Mail;

namespace Distribucion.Infrastructure.Identity;

public sealed class IdentityCredentialValidator : IIdentityCredentialValidator
{
    private readonly SignInManager<DistribucionUser> _signInManager;
    private readonly UserManager<DistribucionUser> _userManager;
    private readonly IdentityAccountEligibilityValidator _eligibilityValidator;
    private readonly DummyPasswordHash _dummyPasswordHash;

    public IdentityCredentialValidator(
        SignInManager<DistribucionUser> signInManager,
        UserManager<DistribucionUser> userManager,
        IdentityAccountEligibilityValidator eligibilityValidator,
        DummyPasswordHash dummyPasswordHash)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _eligibilityValidator = eligibilityValidator;
        _dummyPasswordHash = dummyPasswordHash;
    }

    public async Task<ValidatedIdentityAccount?> ValidateAsync(
        string username,
        string password,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(username);
        ArgumentNullException.ThrowIfNull(password);
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(username) || password.Length == 0)
        {
            VerificarHashFicticio(password);
            return null;
        }

        var loginIdentifier = username.Trim();
        var isEmail = MailAddress.TryCreate(loginIdentifier, out var emailAddress) &&
            string.Equals(emailAddress.Address, loginIdentifier, StringComparison.OrdinalIgnoreCase);
        var user = isEmail
            ? await _userManager.FindByEmailAsync(emailAddress!.Address)
            : await _userManager.FindByNameAsync(loginIdentifier);
        if (user is null)
        {
            VerificarHashFicticio(password);
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var signInResult = await _signInManager.CheckPasswordSignInAsync(
            user,
            password,
            lockoutOnFailure: true);
        if (!signInResult.Succeeded)
        {
            if (signInResult.IsLockedOut)
            {
                VerificarHashFicticio(password);
            }

            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();
        return await _eligibilityValidator.ValidateAsync(user, cancellationToken);
    }

    private void VerificarHashFicticio(string password)
    {
        _ = _userManager.PasswordHasher.VerifyHashedPassword(
            new DistribucionUser(),
            _dummyPasswordHash.Value,
            password);
    }
}