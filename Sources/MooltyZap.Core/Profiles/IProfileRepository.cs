namespace MooltyZap.Core.Profiles;

public interface IProfileRepository
{
    Task<IReadOnlyList<Profile>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Profile> AddAsync(ProfileDraft draft, CancellationToken cancellationToken = default);

    Task UpdateAsync(string profileId, ProfileDraft draft, CancellationToken cancellationToken = default);

    Task RemoveAsync(string profileId, CancellationToken cancellationToken = default);
}
