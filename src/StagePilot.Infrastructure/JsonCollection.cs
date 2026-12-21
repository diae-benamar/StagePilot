using System.Text.Json;
using System.Text.Json.Serialization;

namespace StagePilot.Infrastructure;

/// <summary>
/// Collection enregistrée dans un fichier JSON. Un verrou protège les accès concurrents et
/// l'écriture passe par un fichier temporaire : une coupure ne laisse jamais un fichier à moitié écrit.
/// </summary>
internal sealed class JsonCollection<T>(string path)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly SemaphoreSlim _lock = new(1, 1);

    public async Task<List<T>> ReadAsync(CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            return await LoadAsync(ct);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <param name="change">Modifie la liste et retourne vrai s'il faut l'enregistrer.</param>
    public async Task<bool> UpdateAsync(Func<List<T>, bool> change, CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            var items = await LoadAsync(ct);
            if (!change(items))
            {
                return false;
            }

            var temporaryPath = path + ".tmp";
            await using (var stream = File.Create(temporaryPath))
            {
                await JsonSerializer.SerializeAsync(stream, items, Options, ct);
            }

            File.Move(temporaryPath, path, overwrite: true);
            return true;
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<List<T>> LoadAsync(CancellationToken ct)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<List<T>>(stream, Options, ct) ?? [];
    }
}
