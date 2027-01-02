using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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
        GetAsync<List<ExerciseDto>>("exercises");

    public Task<List<MuscleGroupDto>?> GetMuscleGroupsAsync() =>
        GetAsync<List<MuscleGroupDto>>("muscle-groups");

    public async Task<ExerciseDto?> CreateExerciseAsync(CreateExerciseRequest request)
    {
        var response = await PostAsync("exercises", request);
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<ExerciseDto>();
    }

    public async Task<ExerciseDto?> UpdateExerciseAsync(Guid id, UpdateExerciseRequest request)
    {
        var response = await PutAsync($"exercises/{id}", request);
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<ExerciseDto>();
    }

    public async Task<ExerciseDto?> ReplaceExerciseMusclesAsync(Guid id, ReplaceExerciseMusclesRequest request)
    {
        var response = await PutAsync($"exercises/{id}/muscles", request);
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<ExerciseDto>();
    }

    public async Task DeleteExerciseAsync(Guid id)
    {
        var response = await DeleteAsync($"exercises/{id}");
        await EnsureOkAsync(response);
    }

    public Task<List<RegimenSummaryDto>?> GetRegimensAsync() =>
        GetAsync<List<RegimenSummaryDto>>("regimens");

    public Task<RegimenDetailDto?> GetRegimenAsync(Guid id) =>
        GetAsync<RegimenDetailDto>($"regimens/{id}");

    public async Task<RegimenDetailDto?> CreateRegimenAsync(CreateRegimenRequest request)
    {
        var response = await PostAsync("regimens", request);
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task<RegimenDetailDto?> UpdateRegimenAsync(Guid id, UpdateRegimenRequest request)
    {
        var response = await PutAsync($"regimens/{id}", request);
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task DeleteRegimenAsync(Guid id)
    {
        var response = await DeleteAsync($"regimens/{id}");
        await EnsureOkAsync(response);
    }

    public async Task<RegimenDetailDto?> AddDayAsync(Guid regimenId, CreateRegimenDayRequest request)
    {
        var response = await PostAsync($"regimens/{regimenId}/days", request);
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task<RegimenDetailDto?> UpdateDayAsync(Guid regimenId, Guid dayId, UpdateRegimenDayRequest request)
    {
        var response = await PutAsync($"regimens/{regimenId}/days/{dayId}", request);
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task<RegimenDetailDto?> DuplicateDayAsync(Guid regimenId, Guid dayId)
    {
        var response = await PostAsync($"regimens/{regimenId}/days/{dayId}/duplicate", new { });
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task<RegimenDetailDto?> DeleteDayAsync(Guid regimenId, Guid dayId)
    {
        var response = await DeleteAsync($"regimens/{regimenId}/days/{dayId}");
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task<RegimenDetailDto?> ReorderDaysAsync(Guid regimenId, IReadOnlyList<Guid> dayIds)
    {
        var response = await PutAsync($"regimens/{regimenId}/days/reorder", new ReorderDaysRequest(dayIds));
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task<RegimenDetailDto?> AddExerciseAsync(Guid regimenId, Guid dayId, CreateRegimenExerciseRequest request)
    {
        var response = await PostAsync($"regimens/{regimenId}/days/{dayId}/exercises", request);
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task<RegimenDetailDto?> UpdateExerciseAsync(Guid regimenId, Guid dayId, Guid prescriptionId, UpdateRegimenExerciseRequest request)
    {
        var response = await PutAsync($"regimens/{regimenId}/days/{dayId}/exercises/{prescriptionId}", request);
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task<RegimenDetailDto?> DeleteExerciseAsync(Guid regimenId, Guid dayId, Guid prescriptionId)
    {
        var response = await DeleteAsync($"regimens/{regimenId}/days/{dayId}/exercises/{prescriptionId}");
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public async Task<RegimenDetailDto?> ReorderExercisesAsync(Guid regimenId, Guid dayId, IReadOnlyList<Guid> exerciseIds)
    {
        var response = await PutAsync(
            $"regimens/{regimenId}/days/{dayId}/exercises/reorder",
            new ReorderExercisesRequest(exerciseIds));
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<RegimenDetailDto>();
    }

    public Task<List<SessionSummaryDto>?> GetSessionsAsync(int limit = 20, DateTimeOffset? before = null) =>
        GetAsync<List<SessionSummaryDto>>(before is DateTimeOffset cursor
            ? $"sessions?limit={limit}&before={Uri.EscapeDataString(cursor.ToString("o"))}"
            : $"sessions?limit={limit}");

    public async Task<SessionDetailDto?> GetInProgressSessionAsync()
    {
        var response = await SendAsync(() => _http.GetAsync("sessions/in-progress"));
        if (response.StatusCode == HttpStatusCode.NoContent)
        {
            return null;
        }

        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<SessionDetailDto>();
    }

    public Task<SessionDetailDto?> GetSessionAsync(Guid id) =>
        GetAsync<SessionDetailDto>($"sessions/{id}");

    public async Task<SessionDetailDto?> StartSessionAsync(StartSessionRequest request)
    {
        var response = await PostAsync("sessions", request);
        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            throw new ApiException(
                "Another workout is already in progress. Resume or discard it first.",
                HttpStatusCode.Conflict);
        }

        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<SessionDetailDto>();
    }

    public async Task<SessionDetailDto?> UpdateSessionSetAsync(Guid sessionId, Guid setId, UpdateSessionSetRequest request)
    {
        var response = await PutAsync($"sessions/{sessionId}/sets/{setId}", request);
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<SessionDetailDto>();
    }

    public async Task<SessionDetailDto?> SkipWarmupAsync(Guid id)
    {
        var response = await PostAsync($"sessions/{id}/skip-warmup", new { });
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<SessionDetailDto>();
    }

    public async Task<SessionDetailDto?> CompleteSessionAsync(Guid id, CompleteSessionRequest? request = null)
    {
        var response = await PostAsync($"sessions/{id}/complete", request ?? new CompleteSessionRequest(null));
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<SessionDetailDto>();
    }

    public async Task<SessionDetailDto?> AbandonSessionAsync(Guid id)
    {
        var response = await PostAsync($"sessions/{id}/abandon", new { });
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<SessionDetailDto>();
    }

    public Task<ExerciseLastPerformanceDto?> GetLastPerformanceAsync(Guid exerciseId, Guid? excludeSessionId = null) =>
        GetAsync<ExerciseLastPerformanceDto>(excludeSessionId is Guid session
            ? $"exercises/{exerciseId}/last-performance?excludeSessionId={session}"
            : $"exercises/{exerciseId}/last-performance");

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
        return GetAsync<ProgressDto>(path);
    }

    public Task<MuscleHeatDto?> GetMuscleHeatAsync(DateTimeOffset? asOf = null)
    {
        if (asOf is DateTimeOffset value)
        {
            return GetAsync<MuscleHeatDto>(
                $"progress/muscle-heat?asOf={Uri.EscapeDataString(value.ToString("o"))}");
        }

        return GetAsync<MuscleHeatDto>("progress/muscle-heat");
    }

    public Task<AppSettingsDto?> GetSettingsAsync() =>
        GetAsync<AppSettingsDto>("settings");

    public async Task<AppSettingsDto?> UpdateSettingsAsync(UpdateAppSettingsRequest request)
    {
        var response = await PutAsync("settings", request);
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<AppSettingsDto>();
    }

    public Task<MeDto?> GetMeAsync() =>
        GetAsync<MeDto>("me");

    public Task<List<UserDto>?> GetUsersAsync() =>
        GetAsync<List<UserDto>>("users");

    public Task<List<InviteDto>?> GetInvitesAsync() =>
        GetAsync<List<InviteDto>>("invites");

    public async Task<InviteDto?> CreateInviteAsync(CreateInviteRequest request)
    {
        var response = await PostAsync("invites", request);
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<InviteDto>();
    }

    public async Task<RedeemInviteResponse?> RedeemInviteAsync(RedeemInviteRequest request)
    {
        // Redeem is public — use a throwaway client without the API key handler.
        using var client = new HttpClient { BaseAddress = _http.BaseAddress };
        var response = await SendAsync(() => client.PostAsJsonAsync("invites/redeem", request));
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<RedeemInviteResponse>();
    }

    private async Task<T?> GetAsync<T>(string path)
    {
        var response = await SendAsync(() => _http.GetAsync(path));
        await EnsureOkAsync(response);
        return await response.Content.ReadFromJsonAsync<T>();
    }

    private Task<HttpResponseMessage> PostAsync<T>(string path, T body) => SendAsync(() => _http.PostAsJsonAsync(path, body));

    private Task<HttpResponseMessage> PutAsync<T>(string path, T body) => SendAsync(() => _http.PutAsJsonAsync(path, body));

    private Task<HttpResponseMessage> DeleteAsync(string path) => SendAsync(() => _http.DeleteAsync(path));

    private async Task<HttpResponseMessage> SendAsync(Func<Task<HttpResponseMessage>> send)
    {
        try
        {
            return await send();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ApiException(
                $"Can't reach the MinMax server at {_http.BaseAddress?.Authority}. Check that the home PC is on and this device is on the same network.",
                inner: ex);
        }
    }

    private static async Task EnsureOkAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var message = response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "This device isn't signed in. Join again with an invite, or switch back to the household account in Settings.",
            HttpStatusCode.NotFound => "That item no longer exists. It may have been deleted on another device.",
            _ => $"The server couldn't do that (error {(int)response.StatusCode})."
        };

        try
        {
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            if (body.ValueKind == JsonValueKind.Object
                && body.TryGetProperty("error", out var error)
                && error.GetString() is { Length: > 0 } text)
            {
                message = text;
            }
        }
        catch (JsonException)
        {
            // No JSON body: keep the message for the status code.
        }

        throw new ApiException(message, response.StatusCode);
    }
}
