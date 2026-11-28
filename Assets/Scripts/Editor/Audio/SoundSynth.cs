using System;
using System.IO;
using CannonDeepSea.Audio;
using UnityEditor;
using UnityEngine;

namespace CannonDeepSea.EditorTools
{
    /// <summary>
    /// Oyunun seslerini koddan üretir (WAV) ve ses kütüphanesine bağlar. Hepsi su altında duyulacak gibi tasarlandı:
    /// boğuk gümbürtüler, kabarcık pıtırtıları, yumuşak çanlar. Dış kaynak gerekmez; menüden yeniden üretilebilir.
    /// </summary>
    public static class SoundSynth
    {
        const string SfxFolder = "Assets/Audio/Sfx/";
        const string MusicFolder = "Assets/Audio/Muzik/";
        const string LibraryPath = "Assets/Data/Audio/SesKutuphanesi.asset";
        const int Rate = 44100;

        static System.Random s_rng = new System.Random(11);
        static float Rand() => (float)s_rng.NextDouble();
        static float Noise() => Rand() * 2f - 1f;

        [MenuItem("Cannon DeepSea/Ses/Tüm Sesleri Üret")]
        public static void GenerateAll()
        {
            Directory.CreateDirectory(SfxFolder);
            Directory.CreateDirectory(MusicFolder);
            Directory.CreateDirectory("Assets/Data/Audio");

            // Hepsi "Chill" zincirinden geçer: yumuşak alçak geçiren, hafif doygunluk ve su altı yankısı
            Write(SfxFolder + "Patlama_Kucuk.wav", Chill(Explosion(0.9f, 64f, 0.7f, 8), 0.35f, 0.55f, 0.8f), Rate);
            Write(SfxFolder + "Patlama_Buyuk.wav", Chill(Explosion(2.0f, 44f, 1f, 16), 0.25f, 0.6f, 0.85f), Rate);
            Write(SfxFolder + "Atis.wav", Chill(Shot(), 0.4f, 0.35f, 0.6f), Rate);
            Write(SfxFolder + "Insa.wav", Chill(Kalimba(new[] { 392f, 587.3f }, 0.08f, 0.6f, 0.5f), 0.5f, 0.45f, 0.55f), Rate);
            Write(SfxFolder + "Savusturma.wav", Chill(Parry(), 0.45f, 0.4f, 0.6f), Rate);
            Write(SfxFolder + "Sok.wav", Chill(Zap(), 0.3f, 0.35f, 0.5f), Rate);
            Write(SfxFolder + "Yapi_Yikildi.wav", Chill(Collapse(), 0.3f, 0.55f, 0.75f), Rate);
            Write(SfxFolder + "Yukseltme.wav", Chill(Kalimba(new[] { 523.3f, 659.3f, 784f, 987.8f }, 0.1f, 0.9f, 0.55f), 0.55f, 0.55f, 0.6f), Rate);
            Write(SfxFolder + "Satin_Alma.wav", Chill(Kalimba(new[] { 880f, 1174.7f }, 0.09f, 0.7f, 0.5f), 0.55f, 0.45f, 0.5f), Rate);
            Write(SfxFolder + "Inci.wav", Chill(Kalimba(new[] { 1174.7f, 1568f }, 0.06f, 0.5f, 0.35f), 0.6f, 0.4f, 0.45f), Rate);
            Write(SfxFolder + "Yetenek.wav", Chill(Shimmer(), 0.45f, 0.6f, 0.6f), Rate);
            Write(SfxFolder + "Tik.wav", Chill(Kalimba(new[] { 1318.5f }, 0.05f, 0.18f, 0.3f), 0.6f, 0.2f, 0.35f), Rate);
            Write(SfxFolder + "Zafer.wav", Chill(Kalimba(new[] { 392f, 493.9f, 587.3f, 740f, 784f, 987.8f }, 0.17f, 2.2f, 0.6f), 0.5f, 0.7f, 0.7f), Rate);
            Write(SfxFolder + "Yenilgi.wav", Chill(Kalimba(new[] { 440f, 392f, 329.6f, 261.6f }, 0.28f, 2.2f, 0.55f), 0.4f, 0.7f, 0.7f), Rate);
            // Lo-fi müzik: Rhodes benzeri caz akorları, yumuşak davul, plak cızırtısı ve kabarcıklar
            Write(MusicFolder + "Derin_Menu.wav", Lofi(new[]
            {
                new[] { 146.8f, 220f, 261.6f, 329.6f }, new[] { 196f, 246.9f, 293.7f, 370f },
                new[] { 164.8f, 246.9f, 293.7f, 392f }, new[] { 220f, 261.6f, 329.6f, 392f }
            }, 72f, 0.55f, 3), 22050);
            Write(MusicFolder + "Derin_Savas.wav", Lofi(new[]
            {
                new[] { 110f, 164.8f, 196f, 261.6f }, new[] { 146.8f, 174.6f, 220f, 261.6f },
                new[] { 130.8f, 164.8f, 196f, 246.9f }, new[] { 123.5f, 155.6f, 185f, 246.9f }
            }, 84f, 0.8f, 7), 22050);
            AssetDatabase.Refresh();

            var lib = AssetDatabase.LoadAssetAtPath<SfxLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<SfxLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }
            lib.explosionSmall = Clip(SfxFolder + "Patlama_Kucuk.wav");
            lib.explosionBig = Clip(SfxFolder + "Patlama_Buyuk.wav");
            lib.fire = Clip(SfxFolder + "Atis.wav");
            lib.build = Clip(SfxFolder + "Insa.wav");
            lib.parry = Clip(SfxFolder + "Savusturma.wav");
            lib.stun = Clip(SfxFolder + "Sok.wav");
            lib.buildingDestroyed = Clip(SfxFolder + "Yapi_Yikildi.wav");
            lib.upgrade = Clip(SfxFolder + "Yukseltme.wav");
            lib.purchase = Clip(SfxFolder + "Satin_Alma.wav");
            lib.pearl = Clip(SfxFolder + "Inci.wav");
            lib.ability = Clip(SfxFolder + "Yetenek.wav");
            lib.click = Clip(SfxFolder + "Tik.wav");
            lib.win = Clip(SfxFolder + "Zafer.wav");
            lib.lose = Clip(SfxFolder + "Yenilgi.wav");
            lib.menuMusic = Clip(MusicFolder + "Derin_Menu.wav");
            lib.battleMusic = Clip(MusicFolder + "Derin_Savas.wav");
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Debug.Log("Sesler üretildi: " + LibraryPath);
        }

        static AudioClip Clip(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer != null)
            {
                importer.forceToMono = true;
                AudioImporterSampleSettings s = importer.defaultSampleSettings;
                s.loadType = path.Contains("Muzik") ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
                importer.defaultSampleSettings = s;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        // ---------------- Parçalar ----------------

        static float[] Buffer(float seconds, int rate = Rate) => new float[Mathf.CeilToInt(seconds * rate)];

        // Kabarcık: kısa, yükselen sinüs "blup"
        static void Bubble(float[] b, float start, float size, float gain, int rate = Rate)
        {
            float f0 = Mathf.Lerp(900f, 280f, size);
            float dur = Mathf.Lerp(0.05f, 0.14f, size);
            int s0 = (int)(start * rate);
            int n = (int)(dur * rate);
            float phase = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)rate;
                float f = f0 * (1f + 1.6f * t / dur);
                phase += 2f * Mathf.PI * f / rate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / dur)) * Mathf.Exp(-t * 18f);
                b[s0 + i] += Mathf.Sin(phase) * env * gain;
            }
        }

        static float[] Explosion(float seconds, float baseFreq, float size, int bubbles)
        {
            float[] b = Buffer(seconds);
            float phase = 0f, lp = 0f, lp2 = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float f = baseFreq * Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(t / (0.5f * seconds)));
                phase += 2f * Mathf.PI * f / Rate;
                float thump = Mathf.Sin(phase) * Mathf.Exp(-t * (4.5f / size)) * Mathf.Clamp01(t * 200f);
                // Boğuk gürültü (iki kademeli alçak geçiren)
                float cutoff = Mathf.Lerp(0.09f, 0.015f, Mathf.Clamp01(t / seconds));
                lp += (Noise() - lp) * cutoff;
                lp2 += (lp - lp2) * cutoff;
                float rumble = lp2 * 6f * Mathf.Exp(-t * (3f / size)) * Mathf.Clamp01(t * 80f);
                b[i] = thump * 0.85f + rumble * 0.7f;
            }
            for (int k = 0; k < bubbles; k++) Bubble(b, 0.08f + Rand() * seconds * 0.7f, Rand(), 0.12f + Rand() * 0.1f);
            return Normalize(b, 0.92f);
        }

        static float[] Shot()
        {
            float[] b = Buffer(0.55f);
            float phase = 0f, lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(150f, 55f, Mathf.Clamp01(t / 0.18f));
                phase += 2f * Mathf.PI * f / Rate;
                lp += (Noise() - lp) * 0.06f;
                b[i] = Mathf.Sin(phase) * Mathf.Exp(-t * 14f) * Mathf.Clamp01(t * 400f) + lp * 2.2f * Mathf.Exp(-t * 20f);
            }
            for (int k = 0; k < 6; k++) Bubble(b, 0.05f + k * 0.05f + Rand() * 0.03f, 0.3f + Rand() * 0.5f, 0.15f);
            return Normalize(b, 0.85f);
        }

        static float[] Build()
        {
            float[] b = Buffer(0.7f);
            float[] partials = { 220f, 377f, 563f, 811f };
            foreach (float start in new[] { 0f, 0.13f })
            {
                int s0 = (int)(start * Rate);
                for (int i = 0; i + s0 < b.Length; i++)
                {
                    float t = i / (float)Rate;
                    float v = 0f;
                    for (int p = 0; p < partials.Length; p++) v += Mathf.Sin(2f * Mathf.PI * partials[p] * (start > 0f ? 0.85f : 1f) * t) * Mathf.Exp(-t * (10f + p * 6f)) / (p + 1);
                    b[s0 + i] += v * 0.7f;
                }
            }
            for (int k = 0; k < 5; k++) Bubble(b, 0.2f + Rand() * 0.4f, 0.4f + Rand() * 0.5f, 0.12f);
            return Normalize(b, 0.8f);
        }

        static float[] Parry()
        {
            float[] b = Buffer(0.7f);
            float[] partials = { 1200f, 1810f, 2690f, 3550f };
            float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float v = 0f;
                for (int p = 0; p < partials.Length; p++) v += Mathf.Sin(2f * Mathf.PI * partials[p] * t) * Mathf.Exp(-t * (5f + p * 3f)) / (p + 1.5f);
                lp += (Noise() - lp) * Mathf.Lerp(0.3f, 0.05f, Mathf.Clamp01(t / 0.15f));
                b[i] = v + lp * 0.5f * Mathf.Exp(-t * 25f);
            }
            return Normalize(b, 0.75f);
        }

        static float[] Zap()
        {
            float[] b = Buffer(0.5f);
            float phase = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                phase += 2f * Mathf.PI * (95f + Mathf.Sin(t * 60f) * 20f) / Rate;
                float buzz = Mathf.Sign(Mathf.Sin(phase)) * 0.35f + Mathf.Sin(phase * 3f) * 0.2f;
                float crackle = Rand() < 0.02f ? Noise() * 1.5f : 0f;
                float gate = 0.6f + 0.4f * Mathf.Sign(Mathf.Sin(t * 70f));
                b[i] = (buzz * gate + crackle) * Mathf.Exp(-t * 5f) * Mathf.Clamp01(t * 300f);
            }
            return LowPass(Normalize(b, 0.6f), 0.35f);
        }

        static float[] Collapse()
        {
            float[] b = Buffer(1.5f);
            float lp = 0f, phase = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise() - lp) * 0.05f;
                float crunch = 0f;
                for (int k = 0; k < 4; k++)
                {
                    float st = k * 0.17f;
                    if (t > st) crunch += lp * Mathf.Exp(-(t - st) * 12f);
                }
                phase += 2f * Mathf.PI * Mathf.Lerp(60f, 30f, t / 1.5f) / Rate;
                b[i] = crunch * 2.5f + Mathf.Sin(phase) * Mathf.Exp(-t * 2.5f) * 0.6f;
            }
            for (int k = 0; k < 10; k++) Bubble(b, 0.1f + Rand() * 1.1f, Rand(), 0.12f);
            return Normalize(b, 0.9f);
        }

        static float[] Arpeggio(float[] notes, float step, float tail, bool pad = false)
        {
            float total = step * notes.Length + tail;
            float[] b = Buffer(total);
            for (int n = 0; n < notes.Length; n++)
            {
                int s0 = (int)(n * step * Rate);
                for (int i = 0; s0 + i < b.Length; i++)
                {
                    float t = i / (float)Rate;
                    float env = Mathf.Clamp01(t * 120f) * Mathf.Exp(-t * (pad ? 2.2f : 5f));
                    float v = Mathf.Sin(2f * Mathf.PI * notes[n] * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * notes[n] * 2.01f * t) * Mathf.Exp(-t * 6f);
                    b[s0 + i] += v * env * 0.5f;
                }
            }
            if (pad)
            {
                for (int i = 0; i < b.Length; i++)
                {
                    float t = i / (float)Rate;
                    float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / total));
                    b[i] += Mathf.Sin(2f * Mathf.PI * notes[0] * 0.5f * t) * env * 0.25f;
                }
            }
            return Normalize(b, 0.7f);
        }

        static float[] Shimmer()
        {
            float[] b = Buffer(1f);
            float[] notes = { 784f, 987.8f, 1174.7f, 1568f };
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float v = 0f;
                for (int n = 0; n < notes.Length; n++) v += Mathf.Sin(2f * Mathf.PI * notes[n] * t + n) * Mathf.Clamp01((t - n * 0.05f) * 30f);
                b[i] = v * Mathf.Exp(-t * 3f) * (0.6f + 0.4f * Mathf.Sin(t * 40f)) * 0.3f;
            }
            for (int k = 0; k < 8; k++) Bubble(b, Rand() * 0.6f, Rand() * 0.4f, 0.1f);
            return Normalize(b, 0.7f);
        }

        static float[] Click()
        {
            float[] b = Buffer(0.09f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                b[i] = Mathf.Sin(2f * Mathf.PI * (700f - t * 2500f) * t) * Mathf.Exp(-t * 60f) * Mathf.Clamp01(t * 2000f);
            }
            return Normalize(b, 0.6f);
        }

        // Ortam müziği: yavaş değişen, hafif ayarsız sinüs akorları ve derin bir uğultu. Döngü dikişsizdir.
        static float[] Ambient(float[][] chords, float chordSeconds, float drift)
        {
            int rate = 22050;
            float total = chords.Length * chordSeconds;
            float[] b = Buffer(total, rate);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)rate;
                float pos = t / chordSeconds;
                float v = 0f;
                for (int c = 0; c < chords.Length; c++)
                {
                    // Döngüsel zaman çizgisinde akorun ağırlığı (yumuşak geçiş)
                    float d = Mathf.Repeat(pos - c + chords.Length * 0.5f, chords.Length) - chords.Length * 0.5f;
                    float w = Mathf.Clamp01(1f - Mathf.Abs(d - 0.5f) / 0.85f);
                    w = w * w * (3f - 2f * w);
                    if (w <= 0f) continue;
                    foreach (float f in chords[c])
                    {
                        v += w * (Mathf.Sin(2f * Mathf.PI * f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * f * 1.003f * t + 1f)) * 0.12f;
                        v += w * Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.025f;
                    }
                }
                float lfo = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * t / total * 4f);
                float drone = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.12f * drift + Mathf.Sin(2f * Mathf.PI * 82.4f * t) * 0.05f;
                b[i] = v * lfo + drone;
            }
            var rng = new System.Random(5);
            for (int k = 0; k < (int)(total * 0.8f); k++) Bubble(b, (float)rng.NextDouble() * (total - 0.3f), (float)rng.NextDouble(), 0.04f, rate);
            return LowPass(Normalize(b, 0.55f), 0.25f);
        }

        // ---------------- Yardımcılar ----------------

        /// <summary>
        /// "Chill" zinciri: alçak geçiren (k: 0 boğuk – 1 açık), yumuşak doygunluk ve kısa su altı yankısı
        /// (Schroeder: paralel tarak + ardışık tüm geçiren). wet: yankı oranı, peak: son seviye.
        /// </summary>
        static float[] Chill(float[] dry, float k, float wet, float peak)
        {
            float[] b = LowPass(dry, Mathf.Lerp(0.08f, 0.6f, k));
            for (int i = 0; i < b.Length; i++) b[i] = (float)Math.Tanh(b[i] * 1.4f) / 1.1f;
            int tail = (int)(0.9f * Rate);
            var output = new float[b.Length + tail];
            int[] combs = { 1557, 1617, 1491, 1422 };
            foreach (int d in combs)
            {
                var line = new float[d];
                int idx = 0;
                float lp = 0f;
                for (int i = 0; i < output.Length; i++)
                {
                    float x = i < b.Length ? b[i] : 0f;
                    float y = line[idx];
                    lp += (y - lp) * 0.35f;
                    line[idx] = x + lp * 0.78f;
                    idx = (idx + 1) % d;
                    output[i] += y * 0.25f;
                }
            }
            foreach (int d in new[] { 225, 556 })
            {
                var line = new float[d];
                int idx = 0;
                for (int i = 0; i < output.Length; i++)
                {
                    float x = output[i];
                    float y = line[idx];
                    line[idx] = x + y * 0.5f;
                    output[i] = y - x * 0.5f;
                    idx = (idx + 1) % d;
                }
            }
            for (int i = 0; i < output.Length; i++)
                output[i] = (i < b.Length ? b[i] * (1f - wet * 0.5f) : 0f) + output[i] * wet;
            // Sessiz kuyruğu kes
            int end = output.Length;
            while (end > b.Length && Mathf.Abs(output[end - 1]) < 0.0005f) end--;
            Array.Resize(ref output, end);
            for (int i = 0; i < 256 && i < output.Length; i++) output[output.Length - 1 - i] *= i / 256f;
            return Normalize(output, peak);
        }

        /// <summary>Kalimba / marimba benzeri yumuşak, tahta tınılı notalar.</summary>
        static float[] Kalimba(float[] notes, float step, float tail, float gain)
        {
            float[] b = Buffer(step * notes.Length + tail);
            for (int n = 0; n < notes.Length; n++)
            {
                int s0 = (int)(n * step * Rate);
                float f = notes[n];
                for (int i = 0; s0 + i < b.Length; i++)
                {
                    float t = i / (float)Rate;
                    float env = Mathf.Exp(-t * 5.5f) * Mathf.Clamp01(t * 600f);
                    float tone = Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 3.01f * t) * Mathf.Exp(-t * 18f)
                               + 0.12f * Mathf.Sin(2f * Mathf.PI * f * 5.4f * t) * Mathf.Exp(-t * 40f);
                    b[s0 + i] += tone * env * gain;
                }
            }
            return b;
        }

        /// <summary>
        /// Lo-fi döngü: her akor bir ölçü, Rhodes benzeri (tremololu, çan kısmili) akorlar, yumuşak kick ve
        /// fırça hi-hat (sallantılı), alçak geçiren, plak cızırtısı ve ara sıra kabarcık. 16 ölçü sürer.
        /// </summary>
        static float[] Lofi(float[][] chords, float bpm, float drums, int seed)
        {
            const int rate = 22050;
            s_rng = new System.Random(seed);
            float beat = 60f / bpm, bar = beat * 4f;
            int bars = 16;
            float[] b = new float[Mathf.CeilToInt(bar * bars * rate)];
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)rate;
                int barIndex = (int)(t / bar);
                float inBar = t - barIndex * bar;
                float[] chord = chords[barIndex % chords.Length];
                float trem = 1f + 0.18f * Mathf.Sin(2f * Mathf.PI * 4.2f * t);
                float env = Mathf.Exp(-inBar * 0.55f) * Mathf.Clamp01(inBar * 40f) * 0.8f + 0.2f;
                float keys = 0f;
                for (int k = 0; k < chord.Length; k++)
                {
                    float f = chord[k] * (1f + 0.0015f * Mathf.Sin(t * 0.7f + k));
                    keys += Mathf.Sin(2f * Mathf.PI * f * t) + 0.18f * Mathf.Sin(2f * Mathf.PI * f * 2f * t) * Mathf.Exp(-inBar * 3f);
                }
                b[i] = keys / chord.Length * env * trem * 0.5f;
                // Bas: akorun kökü bir oktav aşağıda, vuruşlarda nabız
                float inBeat = inBar % beat;
                b[i] += Mathf.Sin(2f * Mathf.PI * chord[0] * 0.5f * t) * Mathf.Exp(-inBeat * 2.5f) * 0.28f;
            }
            // Davul: 1 ve 3'te kick (2.5 vuruşta ek), 2 ve 4'te yumuşak snare, sallantılı sekizlik hi-hat
            float hatLp = 0f, snareLp = 0f;
            for (int barIndex = 0; barIndex < bars; barIndex++)
            {
                for (int e = 0; e < 8; e++)
                {
                    float swing = e % 2 == 1 ? beat * 0.16f : 0f;
                    float at = barIndex * bar + e * beat * 0.5f + swing;
                    int s0 = (int)(at * rate);
                    bool kick = e == 0 || e == 4 || (e == 5 && barIndex % 2 == 1);
                    bool snare = e == 2 || e == 6;
                    for (int i = 0; i < rate * 0.4f && s0 + i < b.Length; i++)
                    {
                        float t = i / (float)rate;
                        float v = 0f;
                        if (kick) v += Mathf.Sin(2f * Mathf.PI * (52f + 60f * Mathf.Exp(-t * 30f)) * t) * Mathf.Exp(-t * 9f) * 0.7f;
                        if (snare) { snareLp += (Noise() - snareLp) * 0.25f; v += snareLp * Mathf.Exp(-t * 16f) * 0.45f; }
                        if (t < 0.06f) { hatLp += (Noise() - hatLp) * 0.6f; v += (Noise() - hatLp) * Mathf.Exp(-t * 70f) * (e % 2 == 0 ? 0.12f : 0.08f); }
                        b[s0 + i] += v * drums;
                    }
                }
            }
            // Plak cızırtısı ve kabarcıklar
            for (int i = 0; i < b.Length; i++)
            {
                if (Rand() < 0.0006f) b[i] += Noise() * 0.25f;
                b[i] += Noise() * 0.006f;
            }
            for (int k = 0; k < bars * 3; k++) Bubble(b, Rand() * (b.Length / (float)rate - 0.3f), Rand(), 0.08f, rate);
            // Boğuk su altı rengi ve döngü uçlarında yumuşak geçiş
            b = LowPass(b, 0.22f);
            int fade = rate / 20;
            for (int i = 0; i < fade; i++) { b[i] *= i / (float)fade; b[b.Length - 1 - i] *= i / (float)fade; }
            return Normalize(b, 0.7f);
        }

        static float[] LowPass(float[] b, float k)
        {
            float y = 0f;
            for (int i = 0; i < b.Length; i++) { y += (b[i] - y) * k; b[i] = y; }
            return b;
        }

        static float[] Normalize(float[] b, float peak)
        {
            float max = 0.0001f;
            foreach (float v in b) max = Mathf.Max(max, Mathf.Abs(v));
            float g = peak / max;
            for (int i = 0; i < b.Length; i++) b[i] *= g;
            // Uçlarda tık sesi olmasın
            int fade = Mathf.Min(64, b.Length / 4);
            for (int i = 0; i < fade; i++) { b[i] *= i / (float)fade; b[b.Length - 1 - i] *= i / (float)fade; }
            return b;
        }

        static void Write(string path, float[] samples, int rate)
        {
            using (var stream = new FileStream(path, FileMode.Create))
            using (var w = new BinaryWriter(stream))
            {
                int bytes = samples.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' });
                w.Write(36 + bytes);
                w.Write(new[] { 'W', 'A', 'V', 'E' });
                w.Write(new[] { 'f', 'm', 't', ' ' });
                w.Write(16);
                w.Write((short)1);
                w.Write((short)1);
                w.Write(rate);
                w.Write(rate * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' });
                w.Write(bytes);
                foreach (float s in samples) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(s * 32767f), -32768, 32767));
            }
        }
    }
}
