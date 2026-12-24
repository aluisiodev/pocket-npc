using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Unity.Scripting.LifecycleManagement;

namespace PocketNpc.Editor
{
    public struct Phrase { public string intent, language, text; }

    /// <summary>Trains the word reader from scratch, on the processor. It can run on any thread.</summary>
    public static class Trainer
    {
        const int Buckets = 65536;
        const double Alpha = 1e-5;        // how hard the weights are pulled towards zero
        const double UnknownWeight = 2;   // "Unknown" covers far more ground than any other intent
        const double TooSmall = 1e-3;     // corrections smaller than this are skipped: ten times faster, same result

        [NoAutoStaticsCleanup]
        static readonly Dictionary<string, string[]> Before = new Dictionary<string, string[]>
        {
            ["pt"] = "mano |cara |então |ei |lume |ah |tipo |pô |mas |nossa |puts |eita |oxe |amiga |mulher |gata |mds |senhor |pqp |krl |porra |caralho ".Split('|'),
            ["en"] = "hey |so |lol |um |lume |well |like |but |okay |yo |bro |bruh |dude |girl |omg |damn |shit |fuck |holy shit |wtf ".Split('|'),
        };
        [NoAutoStaticsCleanup]
        static readonly Dictionary<string, string[]> After = new Dictionary<string, string[]>
        {
            ["pt"] = " lume| mano| hein| viu| né| cara| kkk| amiga| gata| mds| senhor| pprt| pqp| krl| porra| caralho| pra caralho".Split('|'),
            ["en"] = " lume| lol| man| tbh| ngl| haha| please| bro| dude| girl| omg| fr| af| damn| as hell".Split('|'),
        };

        /// <summary>The same phrase the way people type it: a filler word, a typo.</summary>
        static string Noisy(string text, string language, Random random)
        {
            double chance = random.NextDouble();
            if (chance < .35 && Before.TryGetValue(language, out var before)) text = before[random.Next(before.Length)] + text;
            else if (chance >= .35 && chance < .65 && After.TryGetValue(language, out var after)) text += after[random.Next(after.Length)];
            if (random.NextDouble() < .35 && text.Length >= 6)
            {
                int i = random.Next(1, text.Length - 1);
                switch (random.Next(3))
                {
                    case 0: return text.Remove(i, 1);
                    case 1: return text.Substring(0, i) + text[i + 1] + text[i] + text.Substring(i + 2);
                    default: return text.Insert(i, text[i].ToString());
                }
            }
            return text;
        }

        /// <summary>Returns the bytes of the model and its intents, in order.</summary>
        public static (byte[] model, string[] intents) Train(IReadOnlyList<Phrase> phrases, int epochs = 8, int seed = 0, Action<float> progress = null, CancellationToken cancel = default)
        {
            var random = new Random(seed);
            var intents = phrases.Select(p => p.intent).Distinct().OrderBy(i => i, StringComparer.Ordinal).ToArray();
            var number = intents.Select((intent, i) => (intent, i)).ToDictionary(x => x.intent, x => x.i);
            int n = intents.Length, m = phrases.Count * 2;
            var found = new int[m][];
            var answer = new int[m];
            for (int k = 0; k < m; k++)
            {
                var phrase = phrases[k % phrases.Count];
                found[k] = WordReader.Features(k < phrases.Count ? phrase.text : Noisy(phrase.text, phrase.language, random)).ToArray();
                answer[k] = number[phrase.intent];
            }

            // Rare buckets count more.
            var rarity = new float[Buckets];
            foreach (var f in found) foreach (int b in f) rarity[b]++;
            for (int b = 0; b < Buckets; b++) rarity[b] = (float)(Math.Log((1.0 + m) / (1 + rarity[b])) + 1);
            var values = new float[m][];
            for (int k = 0; k < m; k++)
            {
                double length = Math.Max(Math.Sqrt(found[k].Sum(b => (double)rarity[b] * rarity[b])), 1e-9);
                values[k] = found[k].Select(b => (float)(rarity[b] / length)).ToArray();
            }

            // Small intents weigh as much as big ones.
            var count = new double[n];
            foreach (int a in answer) count[a]++;
            var weight = new double[n];
            for (int c = 0; c < n; c++) weight[c] = m / (n * count[c]) * (intents[c] == "Unknown" ? UnknownWeight : 1);

            // One logistic regression per intent, all at once. shrink stands in for pulling every weight towards zero at each step.
            var w = new float[Buckets * n];
            var bias = new double[n];
            var score = new float[n];
            var push = new float[n];
            double typical = Math.Sqrt(1 / Math.Sqrt(Alpha)), start = 1 / (typical * Alpha), step = 0, shrink = 1;
            var order = Enumerable.Range(0, m).ToArray();
            for (int epoch = 0; epoch < epochs; epoch++)
            {
                cancel.ThrowIfCancellationRequested();
                for (int i = m - 1; i > 0; i--) { int j = random.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
                for (int s = 0; s < m; s++)
                {
                    int k = order[s];
                    var f = found[k];
                    var v = values[k];
                    double rate = 1 / (Alpha * (start + step++));
                    Array.Clear(score, 0, n);
                    for (int i = 0; i < f.Length; i++)
                    {
                        int at = f[i] * n;
                        float value = v[i];
                        for (int c = 0; c < n; c++) score[c] += value * w[at + c];
                    }
                    int active = 0;
                    shrink *= 1 - rate * Alpha;
                    for (int c = 0; c < n; c++)
                    {
                        bool right = c == answer[k];
                        double chance = 1 / (1 + Math.Exp(-(score[c] * ShrinkBefore(shrink, rate) + bias[c])));
                        double g = (chance - (right ? 1 : 0)) * (right ? weight[c] : 1);
                        if (Math.Abs(g) < TooSmall) { push[c] = 0; continue; }
                        push[c] = (float)(-rate * g / shrink);
                        bias[c] -= rate * g * .01; // the bias moves slowly, as in scikit-learn with sparse data
                        active++;
                    }
                    if (active > 0)
                        for (int i = 0; i < f.Length; i++)
                        {
                            int at = f[i] * n;
                            float value = v[i];
                            for (int c = 0; c < n; c++) w[at + c] += value * push[c];
                        }
                    if (s % 2000 == 0) { cancel.ThrowIfCancellationRequested(); progress?.Invoke((epoch + (float)s / m) / epochs); }
                    if (shrink < 1e-6) { for (int i = 0; i < w.Length; i++) w[i] *= (float)shrink; shrink = 1; }
                }
            }
            for (int i = 0; i < w.Length; i++) w[i] *= (float)shrink;
            return (WordReader.WithIntents(Pack(rarity, bias, w, n), intents), intents);
        }

        /// <summary>The phrases a model takes for another topic, with the topic it saw.</summary>
        public static List<string> Misread(WordReader reader, string[] intents, IEnumerable<Phrase> phrases)
        {
            var misread = new List<string>();
            foreach (var phrase in phrases)
            {
                var chances = reader.Chances(phrase.text);
                string seen = intents[Array.IndexOf(chances, chances.Max())];
                if (seen != phrase.intent) misread.Add($"\"{phrase.text}\" ({phrase.intent}) looks like {seen}");
            }
            return misread;
        }

        static double ShrinkBefore(double shrink, double rate) => shrink / (1 - rate * Alpha);

        /// <summary>Each weight becomes one byte.</summary>
        static byte[] Pack(float[] rarity, double[] bias, float[] w, int n)
        {
            var scale = new float[n];
            for (int c = 0; c < n; c++)
            {
                var sizes = new List<float>();
                for (int b = 0; b < Buckets; b++) if (w[b * n + c] != 0) sizes.Add(Math.Abs(w[b * n + c]));
                sizes.Sort();
                float limit = sizes.Count == 0 ? 1e-6f : Math.Max(sizes[(int)((sizes.Count - 1) * .9999)], 1e-6f);
                scale[c] = limit / 127;
            }
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                foreach (float r in rarity) writer.Write(r);
                foreach (double b in bias) writer.Write((float)b);
                foreach (float size in scale) writer.Write(size);
                for (int i = 0; i < w.Length; i++) writer.Write((sbyte)Math.Max(-127, Math.Min(127, Math.Round(w[i] / scale[i % n]))));
                return stream.ToArray();
            }
        }
    }
}
