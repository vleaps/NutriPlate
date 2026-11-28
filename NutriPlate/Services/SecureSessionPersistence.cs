using System.Text.Json;
using Supabase.Gotrue;
using Supabase.Gotrue.Interfaces;

namespace NutriPlate.Services;

public sealed class SecureSessionPersistence : IGotrueSessionPersistence<Session>
{
    private const string SessionKey = "supabase.session";
    private readonly SemaphoreSlim gate = new(1, 1);

    public void SaveSession(Session session) => Task.Run(() => SaveSessionAsync(session)).GetAwaiter().GetResult();
    public Session? LoadSession() => Task.Run(() => LoadSessionAsync()).GetAwaiter().GetResult();
    public void DestroySession() => Task.Run(() => DestroySessionAsync()).GetAwaiter().GetResult();

    public async Task SaveSessionAsync(Session session, CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await SecureStorage.Default.SetAsync(SessionKey, JsonSerializer.Serialize(session)).ConfigureAwait(false);
        }
        finally { gate.Release(); }
    }

    public async Task<Session?> LoadSessionAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var value = await SecureStorage.Default.GetAsync(SessionKey).ConfigureAwait(false);
            if (string.IsNullOrEmpty(value)) return null;
            try { return JsonSerializer.Deserialize<Session>(value); }
            catch (JsonException)
            {
                SecureStorage.Default.Remove(SessionKey);
                return null;
            }
        }
        finally { gate.Release(); }
    }

    public async Task DestroySessionAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { SecureStorage.Default.Remove(SessionKey); }
        finally { gate.Release(); }
    }
}