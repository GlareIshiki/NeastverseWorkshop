using NAudio.Wave;
using NAudio.Vorbis;

namespace NeastCatalogEditor.Helpers;

/// <summary>
/// Audio playback helper using NAudio. Supports OGG, WAV, MP3.
/// </summary>
public class AudioPlaybackHelper : IDisposable
{
    private WaveOutEvent? _waveOut;
    private WaveStream? _reader;

    public bool IsPlaying => _waveOut?.PlaybackState == PlaybackState.Playing;

    public void Play(string absolutePath, float volume = 1.0f)
    {
        Stop();

        if (string.IsNullOrEmpty(absolutePath) || !File.Exists(absolutePath))
            throw new FileNotFoundException("Audio file not found", absolutePath);

        var ext = Path.GetExtension(absolutePath).ToLowerInvariant();
        _reader = ext switch
        {
            ".ogg" => new VorbisWaveReader(absolutePath),
            ".mp3" => new Mp3FileReader(absolutePath),
            ".wav" => new WaveFileReader(absolutePath),
            _ => throw new NotSupportedException($"Unsupported audio format: {ext}"),
        };

        _waveOut = new WaveOutEvent();
        _waveOut.Init(_reader);
        _waveOut.Volume = Math.Clamp(volume, 0f, 1f);
        _waveOut.Play();
    }

    /// <summary>
    /// Play a short sound effect (fire and forget).
    /// Does not stop the current playback — creates a temporary player.
    /// </summary>
    public static void PlayOneShot(string absolutePath, float volume = 1.0f)
    {
        if (string.IsNullOrEmpty(absolutePath) || !File.Exists(absolutePath)) return;

        try
        {
            var ext = Path.GetExtension(absolutePath).ToLowerInvariant();
            WaveStream reader = ext switch
            {
                ".ogg" => new VorbisWaveReader(absolutePath),
                ".mp3" => new Mp3FileReader(absolutePath),
                ".wav" => new WaveFileReader(absolutePath),
                _ => throw new NotSupportedException($"Unsupported: {ext}"),
            };

            var waveOut = new WaveOutEvent();
            waveOut.Init(reader);
            waveOut.Volume = Math.Clamp(volume, 0f, 1f);

            // Auto-dispose when playback finishes
            waveOut.PlaybackStopped += (_, _) =>
            {
                waveOut.Dispose();
                reader.Dispose();
            };

            waveOut.Play();
        }
        catch
        {
            // Silently ignore one-shot failures
        }
    }

    public void Stop()
    {
        if (_waveOut is not null)
        {
            if (_waveOut.PlaybackState == PlaybackState.Playing)
                _waveOut.Stop();
            _waveOut.Dispose();
            _waveOut = null;
        }

        if (_reader is not null)
        {
            _reader.Dispose();
            _reader = null;
        }
    }

    public void Dispose()
    {
        Stop();
        GC.SuppressFinalize(this);
    }
}
