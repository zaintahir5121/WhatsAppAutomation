using AIBabaG.Web.ViewModels;

namespace AIBabaG.Web.Services;

public interface ICosmicProfileService
{
    Task<CosmicExperienceViewModel> BuildExperienceAsync(
        ClaimsPrincipal user,
        HttpContext httpContext,
        string? selectedMood,
        bool cameraEnabled,
        DateTime? dateOfBirthOverride,
        CancellationToken cancellationToken = default);
}

public interface ILocationService
{
    Task<LocationInsight> GetLocationAsync(HttpContext httpContext, CancellationToken cancellationToken = default);
}

public interface IFamousPersonalityService
{
    Task<(List<FamousPersonalityViewModel> living, List<FamousPersonalityViewModel> historical)> BuildPersonalitiesAsync(string zodiacSign, CancellationToken cancellationToken = default);
}

public interface IHuggingFaceService
{
    Task<string> GenerateCosmicLineAsync(string prompt, CancellationToken cancellationToken = default);
}
