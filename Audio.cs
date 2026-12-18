using System;
using System.IO;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace QuickAudioFileTagger
{
    static class Dependencies
    {
        static Dependencies()
        {
            AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
            {
                var name = new System.Reflection.AssemblyName(e.Name).Name;
                if (name != "NAudio" && name != "NVorbis")
                    return null;
                using (var stream = typeof(Dependencies).Assembly.GetManifestResourceStream(name + ".dll"))
                using (var buffer = new MemoryStream())
                {
                    stream.CopyTo(buffer);
                    return System.Reflection.Assembly.Load(buffer.ToArray());
                }
            };
        }

        public static void Init()
        {
        }
    }

    sealed class VorbisSource : ISampleProvider, IDisposable
    {
        readonly NVorbis.VorbisReader reader;
        public WaveFormat WaveFormat { get; private set; }

        public VorbisSource(string path)
        {
            reader = new NVorbis.VorbisReader(path);
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(reader.SampleRate, reader.Channels);
        }

        public int Read(float[] b, int offset, int count)
        {
            return reader.ReadSamples(b, offset, count);
        }

        public void Dispose()
        {
            reader.Dispose();
        }
    }

    public partial class MainForm
    {
        readonly object decodeLock = new object ();
        byte[] ConvertAudio(string path, int generation)
        {
            lock (decodeLock)
            {
                if (generation != waveLoadGeneration)
                    return null;
                if (Path.GetExtension(path).Equals(".ogg", StringComparison.OrdinalIgnoreCase))
                {
                    using (var v = new VorbisSource(path))
                        return RenderPreview(v, generation);
                }

                using (var mf = new MediaFoundationReader(path))
                    return RenderPreview(mf.ToSampleProvider(), generation);
            }
        }

        byte[] RenderPreview(ISampleProvider source, int generation)
        {
            if (source.WaveFormat.Channels == 1)
                source = new MonoToStereoSampleProvider(source);
            if (source.WaveFormat.Channels != 2)
                throw new IOException("Only mono and stereo audio are supported.");
            if (source.WaveFormat.SampleRate != 48000)
                source = new WdlResamplingSampleProvider(source, 48000);
            var pcm = new SampleToWaveProvider16(source);
            using (var output = new MemoryStream())
            {
                using (var writer = new WaveFileWriter(output, pcm.WaveFormat))
                {
                    byte[] block = new byte[32768];
                    int n;
                    while ((n = pcm.Read(block, 0, block.Length)) > 0)
                    {
                        if (generation != waveLoadGeneration || IsDisposed)
                            return null;
                        if (output.Length + n > 268435456)
                            throw new IOException("Decoded preview exceeds 256 MiB.");
                        writer.Write(block, 0, n);
                    }
                }

                return output.ToArray();
            }
        }
    }
}
