using System;
using System.IO;

/// <summary>
/// 게임에 쓰는 소리를 계산해서 folder에 wav로 저장한다.
/// 실행: unity command script run --project-path . --file Tools/SoundArt.cs --entry SoundArt.All --args "[\"Assets/Sounds\"]"
/// </summary>
public static class SoundArt
{
    const int Rate = 44100;
    static Random random;
    static string target;

    public static string All(string folder)
    {
        target = folder;
        Directory.CreateDirectory(folder);
        random = new Random(11);
        return Save("rain_loop", Rain(), 0.5) + Save("footstep", Footstep(), 0.9) + Save("lamp_out", LampOut(), 0.8)
            + Save("impact", Impact(), 0.97) + Save("scream", Scream(), 0.97)
            + Save("drop", Drop(), 0.9) + Save("merge", Merge(), 0.9) + Save("burn", Burn(), 0.9) + Save("gong", Gong(), 0.95)
            + Save("creak", Creak(), 0.9) + Save("breath", Breath(), 0.9) + Save("glass_knock", GlassKnock(), 0.9) + Save("scratch", Scratch(), 0.9)
            + Save("clear", Clear(), 0.9) + Save("game_over", GameOver(), 0.97);
    }

    static double Noise() => random.NextDouble() * 2 - 1;
    static double Sin(double cycles) => Math.Sin(cycles * 2 * Math.PI);
    static float[] Buffer(double seconds) => new float[(int)(seconds * Rate)];

    /// <summary>한 음역만 남기는 필터. q가 클수록 좁다.</summary>
    class Band
    {
        double low, band;
        public double Run(double input, double hz, double q)
        {
            double f = 2 * Math.Sin(Math.PI * Math.Min(hz, Rate / 6.5) / Rate);
            low += f * band;
            double high = input - low - band / q;
            band += f * high;
            return band / q;
        }
        public double Low => low;
    }

    /// <summary>높은 소리를 깎아 멀고 부드럽게 만든다.</summary>
    static void Soften(double[] samples, double hz)
    {
        double k = 1 - Math.Exp(-2 * Math.PI * hz / Rate), a = 0, b = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            a += (samples[i] - a) * k;
            b += (a - b) * k;
            samples[i] = b;
        }
    }

    // 멀리 깔리는 빗소리와 낮은 바람, 가까이 떨어지는 물방울. 앞과 뒤를 겹쳐 끊김 없이 이어진다.
    static float[] Rain()
    {
        const double seconds = 10, overlap = 1;
        var raw = new double[(int)((seconds + overlap) * Rate)];
        Band wash = new Band(), hiss = new Band(), rumble = new Band(), wind = new Band();
        for (int i = 0; i < raw.Length; i++)
        {
            double t = (double)i / Rate, n = Noise(), gust = 0.85 + 0.15 * Sin(t * 0.2);
            raw[i] = (wash.Run(n, 900, 0.5) * 0.5 + hiss.Run(n, 3200, 0.8) * 0.35 + rumble.Run(n, 160, 0.7) * 0.9) * gust
                + wind.Run(Noise(), 240 + 70 * Sin(t * 0.1), 3.5) * (0.55 + 0.45 * Sin(t * 0.1 + 0.3)) * 1.1;
        }
        Soften(raw, 2400);
        for (int drop = 0; drop < 420; drop++)
        {
            int at = random.Next(raw.Length - 3000);
            double hz = 900 + random.NextDouble() * 2600, gain = 0.03 + Math.Pow(random.NextDouble(), 4) * 0.22;
            for (int i = 0; i < 2600; i++)
                raw[at + i] += Sin(hz * (1 + i * 0.00006) * i / Rate) * Math.Exp(-i / 260.0) * gain;
        }
        var output = Buffer(seconds);
        int fade = (int)(overlap * Rate);
        for (int i = 0; i < output.Length; i++)
        {
            double k = i < fade ? (double)i / fade : 1;
            output[i] = (float)(raw[i] * Math.Sqrt(k) + (i < fade ? raw[output.Length + i] * Math.Sqrt(1 - k) : 0));
        }
        return output;
    }

    // 젖은 아스팔트를 맨발로 무겁게 딛는 소리.
    static float[] Footstep()
    {
        var output = Buffer(0.55);
        Band slap = new Band(), drag = new Band();
        double phase = 0;
        for (int i = 0; i < output.Length; i++)
        {
            double t = (double)i / Rate, n = Noise();
            phase += (42 + 70 * Math.Exp(-t * 34)) / Rate;
            output[i] = (float)(Sin(phase) * Math.Exp(-t * 13) * Math.Min(1, t * 400)
                + slap.Run(n, 650, 0.9) * Math.Exp(-t * 48) * 0.9
                + drag.Run(n, 1900, 1.2) * Math.Exp(-Math.Pow((t - 0.19) / 0.07, 2)) * 0.16);
        }
        return output;
    }

    // 전기가 튀며 한꺼번에 나가는 소리.
    static float[] LampOut()
    {
        var output = Buffer(0.5);
        var crackle = new Band();
        for (int i = 0; i < output.Length; i++)
        {
            double t = (double)i / Rate, spark = random.NextDouble() < 0.02 ? Noise() * 6 : 0;
            double buzz = Math.Tanh(Sin(120 * t) * 4 + Sin(240 * t) * 2) * Math.Exp(-t * 26);
            double thunk = Sin(58 * t + 1.2 * (1 - Math.Exp(-t * 40))) * Math.Exp(-t * 15);
            output[i] = (float)Math.Tanh((buzz * 0.45 + thunk * 0.9 + crackle.Run(Noise() * Math.Exp(-t * 130) * 3 + spark * Math.Exp(-t * 18), 3300, 0.9) * 0.6) * 1.8);
        }
        return output;
    }

    // 가슴을 치는 낮은 소리와, 서로 어긋난 쇳소리가 동시에 터진다.
    static float[] Impact()
    {
        var output = Buffer(1.6);
        double[] metal = { 233, 247, 349, 370, 523, 554, 831, 880, 1245, 1319, 1976, 2093 };
        var burst = new Band();
        double phase = 0;
        for (int i = 0; i < output.Length; i++)
        {
            double t = (double)i / Rate, sum = 0;
            phase += (34 + 95 * Math.Exp(-t * 16)) / Rate;
            for (int k = 0; k < metal.Length; k++)
                sum += Sin(metal[k] * t * (1 - 0.02 * t) + 0.3 * Sin(5.5 * t + k)) * Math.Exp(-t * (2.6 + k * 0.28));
            double hit = burst.Run(Noise(), 1500, 0.5) * Math.Exp(-t * 22) * 2.2;
            output[i] = (float)Math.Tanh(Sin(phase) * Math.Exp(-t * 3.4) * 1.5 + sum * 0.24 + hit);
        }
        return output;
    }

    // 여러 목소리가 어긋나게 겹친, 갈라지는 비명. 시작하자마자 가장 크다.
    static float[] Scream()
    {
        var raw = new double[Rate];
        double[] tune = { 1, 1.013, 0.986, 1.06, 1.414, 0.5 }, gain = { 1, 0.8, 0.8, 0.6, 0.45, 0.55 };
        var phase = new double[tune.Length];
        Band[] mouth = { new Band(), new Band(), new Band(), new Band() };
        var breath = new Band();
        double rough = 0;
        for (int i = 0; i < raw.Length; i++)
        {
            double t = (double)i / Rate;
            rough += (Noise() - rough) * 0.004;
            double pitch = (620 + 330 * (1 - Math.Exp(-t * 16)) - 170 * t * t) * (1 + 0.025 * Sin(7.3 * t) + rough * 1.6);
            double voice = 0;
            for (int k = 0; k < tune.Length; k++)
            {
                phase[k] += pitch * tune[k] / Rate;
                double saw = 2 * (phase[k] - Math.Floor(phase[k])) - 1;
                voice += saw * gain[k];
            }
            // 목이 갈라지듯 빠르게 떨린다.
            voice *= 0.72 + 0.28 * Math.Sign(Sin(71 * t + rough * 8));
            double air = Noise();
            double source = voice * 0.42 + air * 0.5;
            double shaped = mouth[0].Run(source, 1050, 2.2) * 1.3 + mouth[1].Run(source, 1750, 3) * 1.1
                + mouth[2].Run(source, 2900, 3.5) * 1.2 + mouth[3].Run(source, 4100, 3) * 0.7 + breath.Run(air, 5600, 1) * 0.25;
            double envelope = Math.Min(1, t / 0.006) * (t < 0.6 ? 1 : Math.Exp(-(t - 0.6) * 9));
            raw[i] = Math.Tanh(shaped * 2.6) * envelope;
        }
        Soften(raw, 6500);
        return Array.ConvertAll(raw, v => (float)v);
    }

    /// <summary>두드린 물건이 울리는 소리 하나. 높이, 크기, 빨리 사그라드는 정도.</summary>
    static double Ring(double t, double hz, double gain, double decay) => Sin(hz * t) * gain * Math.Exp(-t * decay);

    // 무구가 무구 위에 떨어지는 짧고 낮은 소리.
    static float[] Drop()
    {
        var output = Buffer(0.22);
        var tap = new Band();
        double phase = 0;
        for (int i = 0; i < output.Length; i++)
        {
            double t = (double)i / Rate;
            phase += (78 + 70 * Math.Exp(-t * 60)) / Rate;
            output[i] = (float)(Sin(phase) * Math.Exp(-t * 26) * Math.Min(1, t * 900)
                + Ring(t, 310, 0.18, 60) + tap.Run(Noise(), 520, 0.8) * Math.Exp(-t * 90) * 0.8);
        }
        return output;
    }

    // 낡은 놋쇠 그릇을 치는 소리. 살짝 어긋난 두 음이 겹쳐 웅웅 떨린다.
    static float[] Merge()
    {
        const double hz = 330;
        var raw = new double[(int)(1.8 * Rate)];
        var strike = new Band();
        for (int i = 0; i < raw.Length; i++)
        {
            double t = (double)i / Rate;
            raw[i] = (Ring(t, hz, 1, 2.6) + Ring(t, hz * 1.012, 0.7, 2.9) + Ring(t, hz * 2.71, 0.5, 5) + Ring(t, hz * 2.76, 0.32, 5.5)
                + Ring(t, hz * 5.15, 0.22, 10) + Ring(t, hz * 8.3, 0.1, 18) + Ring(t, hz * 0.5, 0.25, 4)) * Math.Min(1, t * 1200)
                + strike.Run(Noise(), 1400, 0.8) * Math.Exp(-t * 110) * 0.7;
        }
        Soften(raw, 3600);
        return Array.ConvertAll(raw, v => (float)v);
    }

    // 종이에 불이 붙어 타들어 가는 소리.
    static float[] Burn()
    {
        var raw = new double[(int)(0.8 * Rate)];
        Band fire = new Band(), breath = new Band(), crackle = new Band();
        for (int i = 0; i < raw.Length; i++)
        {
            double t = (double)i / Rate, flutter = 0.75 + 0.25 * Sin(13 * t + 0.6 * Sin(4.7 * t));
            double spark = random.NextDouble() < 0.0016 ? Noise() * 9 : 0;
            double envelope = Math.Min(1, t / 0.04) * Math.Exp(-t * 3.6);
            raw[i] = Math.Tanh(((fire.Run(Noise(), 2300, 0.7) * 0.8 * flutter + breath.Run(Noise(), 380, 0.7) * 0.9) * envelope
                + crackle.Run(spark, 2600, 1.4) * Math.Exp(-t * 2.4)) * 2.5);
        }
        Soften(raw, 5200);
        return Array.ConvertAll(raw, v => (float)v);
    }

    // 굿판의 징. 치고 나서 높은 울림이 뒤늦게 부풀었다가 낮은 소리만 길게 남는다.
    static float[] Gong()
    {
        double[] mode = { 1, 1.008, 1.52, 2.02, 2.47, 2.98, 3.56, 4.21, 5.03, 6.1 };
        var raw = new double[(int)(3.2 * Rate)];
        var mallet = new Band();
        double phase = 0;
        for (int i = 0; i < raw.Length; i++)
        {
            double t = (double)i / Rate, sum = 0;
            phase += 104 * (1 + 0.035 * Math.Exp(-t * 5)) / Rate;
            for (int k = 0; k < mode.Length; k++)
            {
                double bloom = k < 2 ? Math.Min(1, t * 300) : 1 - Math.Exp(-t * (60.0 / k));
                sum += Sin(phase * mode[k] + 0.04 * k * Sin(3.1 * t + k)) * bloom * Math.Exp(-t * (0.9 + k * 0.42)) / (1 + k * 0.45);
            }
            raw[i] = Math.Tanh(sum * 0.75 + mallet.Run(Noise(), 260, 0.8) * Math.Exp(-t * 40) * 1.2);
        }
        Soften(raw, 2600);
        return Array.ConvertAll(raw, v => (float)v);
    }

    // 무게에 눌린 나무가 붙었다 미끄러지기를 되풀이하며 우는 소리.
    static float[] Creak()
    {
        var raw = new double[(int)(0.5 * Rate)];
        Band[] wood = { new Band(), new Band(), new Band() };
        double phase = 0;
        for (int i = 0; i < raw.Length; i++)
        {
            double t = (double)i / Rate, bend = t / 0.5;
            phase += (46 + 62 * Math.Sin(bend * Math.PI * 0.8) + Noise() * 14) / Rate;
            double slip = 0;
            if (phase >= 1)
            {
                phase -= 1;
                slip = 18 * (0.7 + 0.3 * random.NextDouble());
            }
            double source = slip + Noise() * 0.05;
            raw[i] = (wood[0].Run(source, 340 + 110 * bend, 9) + wood[1].Run(source, 760 + 190 * bend, 10) * 0.8
                + wood[2].Run(source, 1480, 7) * 0.35) * Math.Pow(Math.Sin(bend * Math.PI), 0.6);
        }
        Soften(raw, 2800);
        return Array.ConvertAll(raw, v => (float)v);
    }

    // 바로 뒤에서 들이쉬고 길게 내쉬는 숨. 내쉴 때 목이 가늘게 떨린다.
    static float[] Breath()
    {
        var raw = new double[(int)(2.6 * Rate)];
        Band throat = new Band(), mouth = new Band(), chest = new Band();
        double rattle = 0;
        for (int i = 0; i < raw.Length; i++)
        {
            double t = (double)i / Rate;
            double inhale = t < 0.9 ? Math.Pow(Math.Sin(t / 0.9 * Math.PI), 1.6) : 0;
            double exhale = t > 1.05 ? Math.Min(1, (t - 1.05) / 0.12) * Math.Exp(-(t - 1.05) * 2.1) : 0;
            rattle += (31 + 9 * Sin(1.7 * t)) / Rate;
            double tremble = 1 - 0.55 * exhale * (0.5 + 0.5 * Sin(rattle));
            double n = Noise();
            raw[i] = throat.Run(n, 620 + 420 * inhale, 1.6) * (inhale * 0.45 + exhale) * tremble
                + mouth.Run(n, 1500 + 500 * inhale, 2) * (inhale * 0.5 + exhale * 0.4) + chest.Run(n, 210, 1) * exhale * 0.6;
        }
        Soften(raw, 3000);
        return Array.ConvertAll(raw, v => (float)v);
    }

    // 손바닥으로 유리를 두 번, 고르지 않게 두드린다. 유리가 틀 안에서 덜컥거린다.
    static float[] GlassKnock()
    {
        var raw = new double[(int)(0.9 * Rate)];
        double[] at = { 0, 0.21 }, power = { 0.75, 1 };
        var palm = new Band();
        for (int i = 0; i < raw.Length; i++)
        {
            double t = (double)i / Rate, hit = 0, n = Noise();
            for (int k = 0; k < at.Length; k++)
            {
                double u = t - at[k];
                if (u < 0)
                    continue;
                double pane = Ring(u, 285, 0.4, 17) + Ring(u, 467, 0.28, 22) + Ring(u, 811, 0.16, 30) + Ring(u, 1370, 0.08, 40);
                double rattle = u > 0.03 ? Math.Sign(Sin(38 * u)) * 0.05 * Math.Exp(-u * 18) : 0;
                hit += power[k] * (Ring(u, 88 + 40 * Math.Exp(-u * 50), 1.1, 15) * Math.Min(1, u * 700) + pane + rattle
                    + n * Math.Exp(-u * 120) * 0.35);
            }
            raw[i] = hit + palm.Run(n, 900, 0.7) * Math.Abs(hit) * 0.1;
        }
        Soften(raw, 3200);
        return Array.ConvertAll(raw, v => (float)v);
    }

    // 손가락 넷이 차례로 나무에 걸리고, 손톱이 짧게 긁힌다.
    static float[] Scratch()
    {
        var raw = new double[(int)(0.75 * Rate)];
        double[] at = { 0, 0.045, 0.1, 0.16 };
        Band grain = new Band(), low = new Band();
        double phase = 0;
        for (int i = 0; i < raw.Length; i++)
        {
            double t = (double)i / Rate, tick = 0;
            for (int k = 0; k < at.Length; k++)
            {
                double u = t - at[k];
                if (u >= 0)
                    tick += Ring(u, 240 + 35 * k, 0.8, 48) + Ring(u, 980 + 170 * k, 0.35, 85);
            }
            double pull = t > 0.22 ? Math.Pow(Math.Sin(Math.Min(1, (t - 0.22) / 0.5) * Math.PI), 0.8) : 0;
            phase += (62 - 26 * Math.Max(0, t - 0.22)) / Rate;
            double grip = Math.Pow(0.5 + 0.5 * Sin(phase + 0.2 * Noise()), 3);
            double n = Noise();
            raw[i] = tick + (grain.Run(n, 1900, 2) * 1.2 + low.Run(n, 520, 2) * 0.9) * pull * (0.2 + grip);
        }
        Soften(raw, 3800);
        return Array.ConvertAll(raw, v => (float)v);
    }

    // 무당 방울이 한꺼번에 흔들리고, 맑은 울림이 길게 퍼진다.
    static float[] Clear()
    {
        var output = Buffer(2.4);
        double[] bell = { 1174.7, 1568, 1760, 2349.3, 2637 };
        for (int hit = 0; hit < 26; hit++)
        {
            double start = hit < 5 ? hit * 0.012 : 0.06 + Math.Pow(random.NextDouble(), 1.5) * 0.75;
            double hz = bell[random.Next(bell.Length)] * (1 + Noise() * 0.004), gain = (hit < 5 ? 0.5 : 0.28) * (1 - start * 0.8);
            for (int i = (int)(start * Rate); i < output.Length; i++)
            {
                double u = (double)i / Rate - start;
                output[i] += (float)((Ring(u, hz, 1, 3.4) + Ring(u, hz * 2.76, 0.3, 8) + Ring(u, hz * 5.4, 0.08, 16)) * gain * Math.Min(1, u * 1500));
            }
        }
        for (int i = 0; i < output.Length; i++)
        {
            double t = (double)i / Rate;
            output[i] += (float)((Ring(t, 293.7, 0.7, 1.3) + Ring(t, 295, 0.5, 1.4) + Ring(t, 587.3, 0.35, 1.8)) * Math.Min(1, t * 8));
            output[i] *= (float)Math.Min(1, (2.4 - t) / 0.7);
        }
        return output;
    }

    // 목이 짓눌린 낮은 비명. 점점 커지다가 장면이 끝나는 순간 뚝 끊긴다.
    static float[] GameOver()
    {
        const double seconds = 2.3;
        var raw = new double[(int)(seconds * Rate)];
        double[] tune = { 1, 0.987, 1.021, 0.5, 1.498 }, gain = { 1, 0.8, 0.7, 0.9, 0.35 };
        var phase = new double[tune.Length];
        Band[] mouth = { new Band(), new Band(), new Band() };
        var rumble = new Band();
        double rough = 0, fry = 0;
        for (int i = 0; i < raw.Length; i++)
        {
            double t = (double)i / Rate, part = t / seconds, voice = 0;
            rough += (Noise() - rough) * 0.004;
            double pitch = (150 + 130 * Math.Min(1, t * 5) - 95 * part) * (1 + 0.03 * Sin(5.1 * t) + rough * 2);
            for (int k = 0; k < tune.Length; k++)
            {
                phase[k] += pitch * tune[k] / Rate;
                voice += (2 * (phase[k] - Math.Floor(phase[k])) - 1) * gain[k];
            }
            fry += (33 + 12 * Sin(0.9 * t)) / Rate;
            voice *= 0.55 + 0.45 * Math.Sign(Sin(fry + rough * 6));
            double air = Noise(), source = voice * 0.5 + air * 0.35;
            double shaped = mouth[0].Run(source, 520 + 160 * part, 2.4) * 1.4 + mouth[1].Run(source, 1150, 3) + mouth[2].Run(source, 2300, 3.5) * 0.6;
            raw[i] = Math.Tanh((shaped * 3.6 + rumble.Run(air, 70, 1) * 1.6) * (0.55 + 0.6 * part)) * Math.Min(1, t / 0.03);
        }
        Soften(raw, 3400);
        return Array.ConvertAll(raw, v => (float)v);
    }

    // 가장 크게 들리는 0.1초의 평균 크기. 소리끼리 크기를 비교할 때 쓴다.
    static double Loudest(float[] samples)
    {
        double loudest = 0;
        for (int start = 0; start < samples.Length; start += Rate / 20)
        {
            double sum = 0;
            for (int i = start; i < Math.Min(start + Rate / 10, samples.Length); i++) sum += samples[i] * samples[i];
            loudest = Math.Max(loudest, sum);
        }
        return Math.Sqrt(loudest / (Rate / 10));
    }

    static string Save(string name, float[] samples, double peak)
    {
        double mean = 0, max = 0, power = 0;
        foreach (float s in samples) mean += s;
        mean /= samples.Length;
        for (int i = 0; i < samples.Length; i++) { samples[i] -= (float)mean; max = Math.Max(max, Math.Abs(samples[i])); }
        // 반복하지 않는 소리는 끝에서 '틱' 소리가 나지 않게 짧게 줄인다.
        bool loops = name.EndsWith("_loop");
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] *= (float)(peak / max);
            if (!loops) samples[i] *= Math.Min(1f, (samples.Length - 1 - i) / 900f);
            power += samples[i] * samples[i];
        }
        using (var writer = new BinaryWriter(File.Create($"{target}/{name}.wav")))
        {
            int bytes = samples.Length * 2;
            writer.Write("RIFF".ToCharArray()); writer.Write(36 + bytes); writer.Write("WAVEfmt ".ToCharArray());
            writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(Rate); writer.Write(Rate * 2);
            writer.Write((short)2); writer.Write((short)16); writer.Write("data".ToCharArray()); writer.Write(bytes);
            foreach (float s in samples) writer.Write((short)Math.Round(s * 32767));
        }
        double seam = Math.Abs(samples[0] - samples[samples.Length - 1]);
        return $"{name}: {(double)samples.Length / Rate:0.00}s loud {Loudest(samples):0.000} peak {peak:0.00} rms {Math.Sqrt(power / samples.Length):0.000} seam {seam:0.000}\n";
    }
}
