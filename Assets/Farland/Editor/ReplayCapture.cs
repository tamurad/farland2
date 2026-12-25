using System;
using System.IO;
using System.Text;
using Unity.Collections;
using UnityEngine;

// Optional output for reviewing the real render and audio mix at a fixed 30 fps.
internal sealed class ReplayCapture : IDisposable
{
    readonly string folder;
    const int Channels = 2;
    readonly BinaryWriter sound;
    int index;
    public bool Paused { get; set; }

    public ReplayCapture(string folder = "Logs/replay")
    {
        this.folder = folder;
        Directory.CreateDirectory(folder);
        if (AudioSettings.speakerMode != AudioSpeakerMode.Stereo || !AudioRenderer.Start())
            throw new InvalidOperationException("Cannot capture the stereo output");
        sound = new BinaryWriter(File.Create(folder + "/battle.wav"));
        sound.Write(new byte[44]); // Write the WAV header once the length is known.
    }

    public void Append(Texture2D frame)
    {
        File.WriteAllBytes($"{folder}/{index++:0000}.jpg", frame.EncodeToJPG(96));
        int count = AudioRenderer.GetSampleCountForCaptureFrame() * Channels;
        using var samples = new NativeArray<float>(count, Allocator.Temp);
        if (!AudioRenderer.Render(samples))
            throw new Exception("Audio frame not available");
        for (int i = 0; i < count; i++)
            sound.Write((short)(Mathf.Clamp(samples[i], -1, 1) * short.MaxValue));
    }

    public void Dispose()
    {
        AudioRenderer.Stop();
        int rate = AudioSettings.outputSampleRate;
        int bytes = checked((int)sound.BaseStream.Length - 44);
        sound.Seek(0, SeekOrigin.Begin);
        sound.Write(Encoding.ASCII.GetBytes("RIFF"));
        sound.Write(bytes + 36);
        sound.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        sound.Write(16);
        sound.Write((short)1);
        sound.Write((short)Channels);
        sound.Write(rate);
        sound.Write(rate * Channels * 2);
        sound.Write((short)(Channels * 2));
        sound.Write((short)16);
        sound.Write(Encoding.ASCII.GetBytes("data"));
        sound.Write(bytes);
        sound.Dispose();
        Debug.Log($"Recorded {index} frames and {bytes / 4} stereo samples at {rate} Hz");
    }
}
