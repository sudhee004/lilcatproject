using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;

internal sealed class Sounds : IDisposable
{
    [DllImport("winmm.dll")]
    private static extern uint waveOutGetNumDevs();

    private readonly Dictionary<string, SoundPlayer> clips =
        new Dictionary<string, SoundPlayer>(StringComparer.Ordinal);
    private SoundPlayer active;
    private bool enabled = true;
    private bool disposed;

    internal Sounds()
    {
        foreach (string key in new[] { "meow", "mew", "purr", "bell" })
        {
            Stream stream = typeof(Sounds).Assembly.GetManifestResourceStream(key + ".wav");
            // An empty SoundPlayer can trigger the Windows default beep.
            if (stream == null) continue;
            SoundPlayer player = null;
            try
            {
                if (!stream.CanRead || stream.Length <= 44) continue;
                player = new SoundPlayer(stream);
                player.Load();
                clips.Add(key, player);
                stream = null; // Keep the loaded stream alive until disposal.
            }
            catch (Exception error)
            {
                Debug.WriteLine("Mochi could not load " + key + ": " + error.Message);
            }
            finally
            {
                if (stream != null)
                {
                    if (player != null) player.Dispose();
                    stream.Dispose();
                }
            }
        }
    }

    internal bool Enabled
    {
        get { return enabled && !disposed; }
        set
        {
            enabled = value;
            if (!value) Stop();
        }
    }

    internal void Play(string name)
    {
        SoundPlayer player;
        if (!Enabled || name == null || !clips.TryGetValue(name, out player)) return;
        try
        {
            // Check again on the next interaction if the user reconnects audio.
            if (waveOutGetNumDevs() == 0) return;
            player.Play();
            active = player;
        }
        catch (Exception error)
        {
            Debug.WriteLine("Mochi audio unavailable: " + error.Message);
        }
    }

    internal void Stop()
    {
        SoundPlayer player = active;
        active = null;
        if (player == null) return;
        try { player.Stop(); }
        catch (Exception error) { Debug.WriteLine("Mochi audio stopped: " + error.Message); }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        Stop();
        foreach (SoundPlayer player in clips.Values)
        {
            Stream stream = player.Stream;
            player.Dispose();
            if (stream != null) stream.Dispose();
        }
        clips.Clear();
    }
}
