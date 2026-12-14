using System.Net.Http.Json;
using MinMax.Application.Contracts;

namespace MinMax.Web.Services;

public sealed class ApiClient
{
    private readonly HttpClient _http;

    public ApiClient(HttpClient http)
    {
        _http = http;
    }

    public Task<List<ExerciseDto>?> GetExercisesAsync() =>
        _http.GetFromJsonAsync<List<ExerciseDto>>("exercises");

    public Task<List<MuscleGroupDto>?> GetMuscleGroupsAsync() =>
        _http.GetFromJsonAsync<List<MuscleGroupDto>>("muscle-groups");

    public async Task<ExerciseDto?> CreateExerciseAsync(CreateExerciseRequest request)
    {
        var response = await _http.PostAsJsonAsync("exercises", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ExerciseDto>();
    }

    public async Task<ExerciseDto?> UpdateExerciseAsync(Guid id, UpdateExerciseRequest request)
    {
        var response = await _http.PutAsJsonAsync($"exercises/{id}", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ExerciseDto>();
    }

    public async Task<ExerciseDto?> ReplaceExerciseMusclesAsync(Guid id, ReplaceExerciseMusclesRequest request)
    {
        var response = await _http.PutAsJsonAsync($"exercises/{id}/muscles", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ExerciseDto>();
    }

    public async Task DeleteExerciseAsync(Guid id)
    {
        var response = await _http.DeleteAsync($"exercises/{id}");
        response.EnsureSuccessStatusCode();
    }

    public Task<List<RegimenSummaryDto>?> GetRegimensAsync() =>
        _http.GetFromJsonAsync<List<RegimenSummaryDto>>("regimens");

    public Task<RegimenDetailDto?> GetRegimenAsync(Guid id) =>
        _http.GetFromJsonAsync<RegimenDetailDto>($"regimens/{id}");

    public async Task<RegimenDetailDto?> CreateRegimenAsync(CreateRegimenRequest request)
    {
        var response = await _http.PostAsJsonAsync("regimens", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task<RegimenDetailDto?> UpdateRegimenAsync(Guid id, UpdateRegimenRequest request)
    {
        var response = await _http.PutAsJsonAsync($"regimens/{id}", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task DeleteRegimenAsync(Guid id)
    {
        var response = await _http.DeleteAsync($"regimens/{id}");
        response.EnsureSuccessStatusCode();
    }

    public async Task<RegimenDetailDto?> AddDayAsync(Guid regimenId, CreateRegimenDayRequest request)
    {
        var response = await _http.PostAsJsonAsync($"regimens/{regimenId}/days", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task<RegimenDetailDto?> UpdateDayAsync(Guid regimenId, Guid dayId, UpdateRegimenDayRequest request)
    {
        var response = await _http.PutAsJsonAsync($"regimens/{regimenId}/days/{dayId}", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task<RegimenDetailDto?> DeleteDayAsync(Guid regimenId, Guid dayId)
    {
        var response = await _http.DeleteAsync($"regimens/{regimenId}/days/{dayId}");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task<RegimenDetailDto?> ReorderDaysAsync(Guid regimenId, IReadOnlyList<Guid> dayIds)
    {
        var response = await _http.PutAsJsonAsync($"regimens/{regimenId}/days/reorder", new ReorderDaysRequest(dayIds));
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task<RegimenDetailDto?> AddExerciseAsync(Guid regimenId, Guid dayId, CreateRegimenExerciseRequest request)
    {
        var response = await _http.PostAsJsonAsync($"regimens/{regimenId}/days/{dayId}/exercises", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task<RegimenDetailDto?> UpdateExerciseAsync(Guid regimenId, Guid dayId, Guid prescriptionId, UpdateRegimenExerciseRequest request)
    {
        var response = await _http.PutAsJsonAsync($"regimens/{regimenId}/days/{dayId}/exercises/{prescriptionId}", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task<RegimenDetailDto?> DeleteExerciseAsync(Guid regimenId, Guid dayId, Guid prescriptionId)
    {
        var response = await _http.DeleteAsync($"regimens/{regimenId}/days/{dayId}/exercises/{prescriptionId}");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task<RegimenDetailDto?> ReorderExercisesAsync(Guid regimenId, Guid dayId, IReadOnlyList<Guid> exerciseIds)
    {
        var response = await _http.PutAsJsonAsync(
            $"regimens/{regimenId}/days/{dayId}/exercises/reorder",
            new ReorderExercisesRequest(exerciseIds));
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public Task<List<SessionSummaryDto>?> GetSessionsAsync(int limit = 20) =>
        _http.GetFromJsonAsync<List<SessionSummaryDto>>($"sessions?limit={limit}");

    public async Task<SessionDetailDto?> GetInProgressSessionAsync()
    {
        var response = await _http.GetAsync("sessions/in-progress");
        if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SessionDetailDto>();
    }

    public Task<SessionDetailDto?> GetSessionAsync(Guid id) =>
        _http.GetFromJsonAsync<SessionDetailDto>($"sessions/{id}");

    public async Task<SessionDetailDto?> StartSessionAsync(StartSessionRequest request)
    {
        var response = await _http.PostAsJsonAsync("sessions", request);
        if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            throw new InvalidOperationException(
                "Another workout is already in progress. Resume it from the Workout page, or abandon it first.");
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SessionDetailDto>();
    }

    public async Task<SessionDetailDto?> UpdateSessionSetAsync(Guid sessionId, Guid setId, UpdateSessionSetRequest request)
    {
        var response = await _http.PutAsJsonAsync($"sessions/{sessionId}/sets/{setId}", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SessionDetailDto>();
    }

    public async Task<SessionDetailDto?> CompleteSessionAsync(Guid id, CompleteSessionRequest? request = null)
    {
        var response = await _http.PostAsJsonAsync($"sessions/{id}/complete", request ?? new CompleteSessionRequest(null));
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SessionDetailDto>();
    }

    public async Task<SessionDetailDto?> AbandonSessionAsync(Guid id)
    {
        var response = await _http.PostAsJsonAsync($"sessions/{id}/abandon", new { });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SessionDetailDto>();
    }

    public Task<ExerciseLastPerformanceDto?> GetLastPerformanceAsync(Guid exerciseId) =>
        _http.GetFromJsonAsync<ExerciseLastPerformanceDto>($"exercises/{exerciseId}/last-performance");

    public Task<ProgressDto?> GetProgressAsync(Guid? exerciseId = null, DateTimeOffset? from = null, DateTimeOffset? to = null)
    {
        var query = new List<string>();
        if (exerciseId is Guid id)
        {
            query.Add($"exerciseId={id}");
        }

        if (from is DateTimeOffset fromValue)
        {
            query.Add($"from={Uri.EscapeDataString(fromValue.ToString("o"))}");
        }

        if (to is DateTimeOffset toValue)
        {
            query.Add($"to={Uri.EscapeDataString(toValue.ToString("o"))}");
        }

        var path = query.Count == 0 ? "progress" : $"progress?{string.Join("&", query)}";
        return _http.GetFromJsonAsync<ProgressDto>(path);
    }

    public Task<MuscleHeatDto?> GetMuscleHeatAsync(DateTimeOffset? asOf = null)
    {
        if (asOf is DateTimeOffset value)
        {
            return _http.GetFromJsonAsync<MuscleHeatDto>(
                $"progress/muscle-heat?asOf={Uri.EscapeDataString(value.ToString("o"))}");
        }

        return _http.GetFromJsonAsync<MuscleHeatDto>("progress/muscle-heat");
    }

    public Task<AppSettingsDto?> GetSettingsAsync() =>
        _http.GetFromJsonAsync<AppSettingsDto>("settings");

    public async Task<AppSettingsDto?> UpdateSettingsAsync(UpdateAppSettingsRequest request)
    {
        var response = await _http.PutAsJsonAsync("settings", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<AppSettingsDto>();
    }

    public Task<MeDto?> GetMeAsync() =>
        _http.GetFromJsonAsync<MeDto>("me");

    public Task<List<UserDto>?> GetUsersAsync() =>
        _http.GetFromJsonAsync<List<UserDto>>("users");

    public Task<List<InviteDto>?> GetInvitesAsync() =>
        _http.GetFromJsonAsync<List<InviteDto>>("invites");

    public async Task<InviteDto?> CreateInviteAsync(CreateInviteRequest request)
    {
        var response = await _http.PostAsJsonAsync("invites", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<InviteDto>();
    }

    public async Task<RedeemInviteResponse?> RedeemInviteAsync(RedeemInviteRequest request)
    {
        // Redeem is public — use a throwaway client without the API key handler.
        using var client = new HttpClient { BaseAddress = _http.BaseAddress };
        var response = await client.PostAsJsonAsync("invites/redeem", request);
        if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            throw new InvalidOperationException("Invite already redeemed.");
        }

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            throw new InvalidOperationException("Invite not found.");
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<RedeemInviteResponse>();
    }
}
