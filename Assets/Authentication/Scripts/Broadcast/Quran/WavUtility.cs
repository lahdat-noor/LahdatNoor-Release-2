using System;
using System.IO;
using UnityEngine;

public static class WavUtility
{
    // --- إضافة جديدة: تحويل AudioClip إلى ملف WAV داخل الذاكرة ---
    public static byte[] FromAudioClip(AudioClip clip)
    {
        if (clip == null)
        {
            Debug.LogError("Cannot convert WAV: AudioClip is null.");
            return null;
        }

        float[] samples = new float[clip.samples * clip.channels];

        if (!clip.GetData(samples, 0))
        {
            Debug.LogError("Cannot read samples from AudioClip.");
            return null;
        }

        byte[] pcmData = ConvertSamplesToPCM16(samples);

        using (MemoryStream memoryStream = new MemoryStream())
        using (BinaryWriter writer = new BinaryWriter(memoryStream))
        {
            int sampleRate = clip.frequency;
            short channels = (short)clip.channels;
            short bitsPerSample = 16;

            int byteRate = sampleRate * channels * bitsPerSample / 8;
            short blockAlign = (short)(channels * bitsPerSample / 8);

            // RIFF Header
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + pcmData.Length);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));

            // Format Chunk
            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write(channels);
            writer.Write(sampleRate);
            writer.Write(byteRate);
            writer.Write(blockAlign);
            writer.Write(bitsPerSample);

            // Data Chunk
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(pcmData.Length);
            writer.Write(pcmData);

            writer.Flush();

            return memoryStream.ToArray();
        }
    }

    // --- تحويل عينات الصوت من Float إلى PCM 16-bit ---
    private static byte[] ConvertSamplesToPCM16(float[] samples)
    {
        byte[] bytes = new byte[samples.Length * 2];

        int byteIndex = 0;

        foreach (float sample in samples)
        {
            float clampedSample = Mathf.Clamp(sample, -1f, 1f);
            short pcmSample = (short)(clampedSample * short.MaxValue);

            bytes[byteIndex++] = (byte)(pcmSample & 0xFF);
            bytes[byteIndex++] = (byte)((pcmSample >> 8) & 0xFF);
        }

        return bytes;
    }
}