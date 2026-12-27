using System.IO;
using YouTubeMusicNative.Api;

namespace YouTubeMusicNative.Services;

/// <summary>Creates disposable cookie files for yt-dlp, which can rewrite the file it reads.</summary>
internal sealed class PlaybackCookieFiles(string dataDirectory)
{
    private readonly string _directory = Path.Combine(dataDirectory, "playback-cookies");

    public string? Create(Auth? auth)
    {
        if (auth is null) return null;

        // Give canceled loads time to finish before removing their files.
        CleanBefore(DateTime.UtcNow.AddHours(-1));
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, $"load-{Guid.NewGuid():N}.txt");
        File.WriteAllText(path, auth.ToNetscape());
        return path;
    }

    public void Clear() => CleanBefore(DateTime.MaxValue);

    private void CleanBefore(DateTime cutoff)
    {
        try
        {
            if (!Directory.Exists(_directory)) return;
            foreach (var path in Directory.GetFiles(_directory, "load-*.txt"))
            {
                try
                {
                    if (File.GetLastWriteTimeUtc(path) < cutoff) File.Delete(path);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    AppLog.Write("Couldn't remove a playback cookie file: " + ex.Message);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AppLog.Write("Couldn't list playback cookie files: " + ex.Message);
        }
    }
}
