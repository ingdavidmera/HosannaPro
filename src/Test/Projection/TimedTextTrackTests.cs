using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Presentador.Projection;

namespace Presentador.Test;

[TestClass]
public class TimedTextTrackTests
{
    [TestMethod]
    [DataRow("srt", "1\n00:00:01,000 --> 00:00:02,500\n<b>Primera línea</b>\nSegunda línea\n\n2\n00:00:03,000 --> 00:00:04,000\nFinal")]
    [DataRow("vtt", "WEBVTT\n\nuno\n00:01.000 --> 00:02.500 align:center\n<b>Primera línea</b>\nSegunda línea\n\n00:03.000 --> 00:04.000\nFinal")]
    public void ActivaSubtitulosPorTiempoYRespetaLosSilencios(string format, string content)
    {
        var track = Load(format, content);
        Assert.AreEqual(string.Empty, track.GetTextAt(TimeSpan.Zero));
        Assert.AreEqual("Primera línea" + Environment.NewLine + "Segunda línea", track.GetTextAt(TimeSpan.FromSeconds(1)));
        Assert.AreEqual(string.Empty, track.GetTextAt(TimeSpan.FromSeconds(2.5)));
        Assert.AreEqual("Final", track.GetTextAt(TimeSpan.FromSeconds(3.1)));
        Assert.AreEqual(string.Empty, track.GetTextAt(TimeSpan.FromSeconds(4)));
    }

    [TestMethod]
    public void LetraLrcPuedeRepetirElCoroYLimpiarElTextoConUnaLineaVacia()
    {
        var track = Load("lrc", "[ar:Grupo]\n[00:04.00][00:01.50]Coro\n[00:03.00]\n[00:05.000]Fin");
        Assert.AreEqual(3, track.Cues.Count);
        Assert.AreEqual("Coro", track.GetTextAt(TimeSpan.FromSeconds(1.5)));
        Assert.AreEqual(string.Empty, track.GetTextAt(TimeSpan.FromSeconds(3)));
        Assert.AreEqual("Coro", track.GetTextAt(TimeSpan.FromSeconds(4.5)));
        Assert.AreEqual("Fin", track.GetTextAt(TimeSpan.FromSeconds(6)));
    }

    [TestMethod]
    public async Task ReutilizaLaTranscripcionDelAudioYOmiteEtiquetasDeRuido()
    {
        var directory = Directory.CreateTempSubdirectory("Presentador-transcripcion-");
        try
        {
            var audio = new byte[] { 4, 8, 15, 16, 23, 42 };
            var path = Path.Combine(directory.FullName, "Audio.m4a");
            File.WriteAllBytes(path, audio);
            var cache = directory.CreateSubdirectory("Cache").FullName;
            var fingerprint = Convert.ToHexString(SHA256.HashData(audio));
            File.WriteAllText(Path.Combine(cache, fingerprint + ".srt"),
                "1\n00:00:00,000 --> 00:00:01,000\n[Música]\n\n2\n00:00:01,000 --> 00:00:02,000\nLa voz empieza aquí");

            var subtitles = directory.CreateSubdirectory("Subtítulos").FullName;
            var transcriber = new AudioTranscriber(Path.Combine(directory.FullName, "Motor"), cache)
            {
                SubtitleDirectory = () => subtitles
            };
            var result = await transcriber.TranscribeAsync(path, new Progress<AudioAnalysisProgress>(), CancellationToken.None);
            Assert.AreEqual(AudioSubtitleSource.Saved, result.Source);
            var track = result.Track;

            Assert.AreEqual(1, track.Cues.Count);
            Assert.AreEqual(string.Empty, track.GetTextAt(TimeSpan.FromSeconds(0.5)));
            Assert.AreEqual("La voz empieza aquí", track.GetTextAt(TimeSpan.FromSeconds(1.5)));
            var saved = Directory.GetFiles(subtitles, "*.srt").Single();
            StringAssert.StartsWith(Path.GetFileName(saved), "Audio ");
            Assert.AreEqual(1, TimedTextTrack.Load(saved).Cues.Count);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    public async Task AnalisisPorCarpetaContinuaTrasUnErrorYReutilizaLosSubtitulosDisponibles()
    {
        var directory = Directory.CreateTempSubdirectory("Presentador-cola-");
        try
        {
            const string subtitle = "1\n00:00:01,000 --> 00:00:02,000\nTexto disponible";
            var audio = new byte[] { 1, 3, 5, 7 };
            File.WriteAllText(Path.Combine(directory.FullName, "1-error.m4a"), "contenido inválido");
            File.WriteAllText(Path.Combine(directory.FullName, "2-letra.mp4"), "contenido con letra independiente");
            File.WriteAllText(Path.Combine(directory.FullName, "2-letra.srt"), subtitle);
            File.WriteAllBytes(Path.Combine(directory.FullName, "3-guardado.MP3"), audio);
            File.WriteAllText(Path.Combine(directory.FullName, "4-ignorado.wav"), "");
            var cache = directory.CreateSubdirectory("Cache");
            File.WriteAllText(Path.Combine(cache.FullName, Convert.ToHexString(SHA256.HashData(audio)) + ".srt"), subtitle);
            var queue = new AudioFolderAnalysis(new AudioTranscriber(Path.Combine(directory.FullName, "SinMotor"), cache.FullName));

            await queue.StartAsync(directory.FullName);

            CollectionAssert.AreEqual(new[] { AudioFolderItemState.Failed, AudioFolderItemState.Ready, AudioFolderItemState.Ready },
                queue.Items.Select(item => item.State).ToArray());
            Assert.AreEqual("Subtítulos del archivo", queue.Items[1].Detail);
            Assert.AreEqual("Análisis guardado", queue.Items[2].Detail);
            StringAssert.Contains(queue.Status, "2 reutilizados");
            Assert.AreEqual(100, queue.Percent);
            Assert.IsFalse(queue.IsRunning);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    public async Task CancelarLaColaConservaLosEstadosYPermiteReintentar()
    {
        var directory = Directory.CreateTempSubdirectory("Presentador-cola-");
        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, "1-audio.mp3"), "audio");
            File.WriteAllText(Path.Combine(directory.FullName, "2-audio.m4a"), "audio");
            var queue = new AudioFolderAnalysis(new AudioTranscriber(directory.FullName, directory.FullName));
            EventHandler cancelOnStart = (_, _) =>
            {
                if (queue.Items.Count > 0 && queue.Items[0].State == AudioFolderItemState.Analyzing)
                    queue.Cancel();
            };
            queue.Changed += cancelOnStart;
            await queue.StartAsync(directory.FullName);
            queue.Changed -= cancelOnStart;
            Assert.IsTrue(queue.Items.All(item => item.State == AudioFolderItemState.Canceled));
            Assert.IsFalse(queue.IsRunning);

            await queue.StartAsync(directory.FullName);
            Assert.IsTrue(queue.Items.All(item => item.State == AudioFolderItemState.Failed));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    public void PermiteGuardarYVolverACargarUnaTranscripcionSrt()
    {
        var track = Load("vtt", "WEBVTT\n\n00:01.250 --> 00:03.500\nPrimera línea\nSegunda línea");
        var directory = Directory.CreateTempSubdirectory("Presentador-exportacion-");
        try
        {
            var path = Path.Combine(directory.FullName, "Audio.srt");
            track.SaveAsSrt(path);
            var restored = TimedTextTrack.Load(path);
            Assert.AreEqual(track.Cues[0], restored.Cues[0]);
            Assert.AreEqual(string.Empty, restored.GetTextAt(TimeSpan.FromSeconds(3.5)));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    public void ReconoceElAvanceRealQueEmiteElMotor()
    {
        Assert.IsTrue(AudioTranscriber.TryReadPercent("whisper_print_progress_callback: progress =  60%", out var percent));
        Assert.AreEqual(60, percent);
        Assert.IsFalse(AudioTranscriber.TryReadPercent("initializing model...", out _));
        Assert.IsFalse(AudioTranscriber.TryReadPercent("progress = 104%", out _));
    }

    [TestMethod]
    public async Task UnaTranscripcionGuardadaRespetaElModoYElIdiomaSeleccionados()
    {
        var directory = Directory.CreateTempSubdirectory("Presentador-modo-audio-");
        try
        {
            var audio = new byte[] { 1, 2, 3 };
            var path = Path.Combine(directory.FullName, "Audio.m4a");
            File.WriteAllBytes(path, audio);
            var hash = Convert.ToHexString(SHA256.HashData(audio));
            File.WriteAllText(Path.Combine(directory.FullName, hash + ".srt"), "1\n00:00:00,000 --> 00:00:01,000\nAnterior");
            File.WriteAllText(Path.Combine(directory.FullName, hash + ".ggml-base-q5_1.preciso.es.v2.srt"),
                "1\n00:00:00,000 --> 00:00:01,000\nEn español");
            var transcriber = new AudioTranscriber(directory.FullName, directory.FullName, () => new AudioRecognitionOptions(true, "es"));
            var result = await transcriber.TranscribeAsync(path, new Progress<AudioAnalysisProgress>(), CancellationToken.None);
            Assert.AreEqual(AudioSubtitleSource.Saved, result.Source);
            Assert.AreEqual("En español", result.Track.Cues.Single().Text);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    public async Task ReutilizaSubtitulosGuardadosAunqueCambieElNombreOElPerfil()
    {
        var directory = Directory.CreateTempSubdirectory("Presentador-subtitulos-guardados-");
        try
        {
            var audio = new byte[] { 16, 32, 64 };
            var path = Path.Combine(directory.FullName, "Renombrado.mp3");
            File.WriteAllBytes(path, audio);
            var subtitles = directory.CreateSubdirectory("Subtitles").FullName;
            var hash = Convert.ToHexString(SHA256.HashData(audio));
            var previous = Path.Combine(subtitles, $"Original [{hash[..12]}-auto-rapido-ggml-base-q5_1].srt");
            File.WriteAllText(previous, "1\n00:00:00,000 --> 00:00:01,000\nTexto guardado");
            File.WriteAllText(Path.Combine(subtitles, $"Renombrado [{hash[..12]}-es-preciso-ggml-base-q5_1].srt"), "SRT inválido");
            var transcriber = new AudioTranscriber(Path.Combine(directory.FullName, "SinMotor"),
                Path.Combine(directory.FullName, "Cache"), () => new AudioRecognitionOptions(true, "es"))
            {
                SubtitleDirectory = () => subtitles
            };

            var result = await transcriber.TranscribeAsync(path, new Progress<AudioAnalysisProgress>(), CancellationToken.None);
            Assert.AreEqual(AudioSubtitleSource.Saved, result.Source);
            Assert.AreEqual("Texto guardado", result.Track.Cues.Single().Text);

            var queue = new AudioFolderAnalysis(transcriber);
            await queue.StartAsync(directory.FullName);
            Assert.AreEqual("Análisis guardado", queue.Items.Single().Detail);

            File.WriteAllText(path, "Audio reemplazado en la misma ruta");
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
                transcriber.TranscribeAsync(path, new Progress<AudioAnalysisProgress>(), CancellationToken.None));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    public void CorregirUnaLineaConservaSusTiemposYElRestoDeLaLetra()
    {
        var track = Load("srt", "1\n00:00:01,000 --> 00:00:02,000\nAntes\n\n2\n00:00:03,000 --> 00:00:04,000\nFinal");
        var corrected = track.WithCorrection(track.Cues[0], "Línea corregida");
        Assert.AreEqual("Antes", track.Cues[0].Text);
        Assert.AreEqual(track.Cues[0] with { Text = "Línea corregida" }, corrected.Cues[0]);
        Assert.AreSame(track.Cues[1], corrected.Cues[1]);
        Assert.AreEqual("Línea corregida", corrected.GetTextAt(TimeSpan.FromSeconds(1.5)));
    }

    [TestMethod]
    public void InsertaEntreDosLineasSinMoverSusLimitesYGuardaElSrtCompleto()
    {
        var track = Load("srt", "1\n00:00:01,000 --> 00:00:02,125\nAntes\n\n2\n00:00:03,375 --> 00:00:04,000\nDespués");
        var start = TimeSpan.FromMilliseconds(2125);
        var end = TimeSpan.FromMilliseconds(3375);

        Assert.IsTrue(track.TryInsert(start, end, "Frase omitida\n\nSegunda línea", TimeSpan.FromSeconds(4),
            out var updated, out var error), error);
        Assert.HasCount(2, track.Cues);
        Assert.HasCount(3, updated.Cues);
        Assert.AreSame(track.Cues[0], updated.Cues[0]);
        Assert.AreSame(track.Cues[1], updated.Cues[2]);
        var addedText = "Frase omitida" + Environment.NewLine + "Segunda línea";
        Assert.AreEqual(addedText, updated.GetTextAt(start));
        Assert.AreEqual("Después", updated.GetTextAt(end));

        var directory = Directory.CreateTempSubdirectory("Presentador-subtitulo-insertado-");
        try
        {
            var path = Path.Combine(directory.FullName, "Corregido.srt");
            updated.SaveAsSrt(path);
            CollectionAssert.AreEqual(updated.Cues.ToArray(), TimedTextTrack.Load(path).Cues.ToArray());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    [DataRow(1500, 2300, "línea existente")]
    [DataRow(2500, 3500, "línea existente")]
    [DataRow(500, 4500, "línea existente")]
    [DataRow(2500, 2500, "posterior")]
    [DataRow(4200, 5200, "final del audio")]
    public void RechazaLaInsercionInvalidaSinCambiarLaPista(int start, int end, string expected)
    {
        var track = Load("srt", "1\n00:00:01,000 --> 00:00:02,000\nAntes\n\n2\n00:00:03,000 --> 00:00:04,000\nDespués");
        Assert.IsFalse(track.TryInsert(TimeSpan.FromMilliseconds(start), TimeSpan.FromMilliseconds(end), "Texto",
            TimeSpan.FromSeconds(5), out var unchanged, out var error));
        Assert.AreSame(track, unchanged);
        StringAssert.Contains(error, expected);
    }

    [TestMethod]
    public void BuscaUnIntervaloLibreInclusoConLineasSuperpuestasOPistaVacia()
    {
        var track = Load("srt", "1\n00:00:00,000 --> 00:00:04,000\nPrimera\n\n2\n00:00:03,000 --> 00:00:05,750\nSegunda\n\n3\n00:00:06,125 --> 00:00:08,000\nTercera");
        var expected = (TimeSpan.FromMilliseconds(5750), TimeSpan.FromMilliseconds(6125));
        Assert.AreEqual(expected, track.SuggestInsertion(TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(8)));
        Assert.AreEqual(expected, track.SuggestInsertion(TimeSpan.FromSeconds(7), TimeSpan.FromSeconds(8)));
        Assert.AreEqual((TimeSpan.Zero, TimeSpan.FromMilliseconds(750)),
            TimedTextTrack.Empty.SuggestInsertion(TimeSpan.Zero, TimeSpan.FromMilliseconds(750)));
    }

    [TestMethod]
    public void ConservaElUltimoSubtituloLrcHastaElFinalDelAudio()
    {
        var track = Load("lrc", "[00:00.00]Texto continuo");
        Assert.IsNull(track.SuggestInsertion(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10)));
        Assert.IsFalse(track.TryInsert(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4), "Otra línea",
            TimeSpan.FromSeconds(10), out var unchanged, out var error));
        Assert.AreSame(track, unchanged);
        StringAssert.Contains(error, "fin del audio");
    }

    private static TimedTextTrack Load(string format, string content)
    {
        var directory = Directory.CreateTempSubdirectory("Presentador-texto-");
        try
        {
            var path = Path.Combine(directory.FullName, "Letra." + format);
            File.WriteAllText(path, content);
            return TimedTextTrack.Load(path);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
