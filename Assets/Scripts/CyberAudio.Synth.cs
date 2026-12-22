using UnityEngine;

namespace CyberKnight
{
    public partial class CyberAudio
    {
        private AudioClip CreateRailChargeLoopClip()
        {
            float duration = 1.0f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                // 深沉次低频电磁嗡鸣 + 五度/八度金属谐波 + 轻微高频电流嘶声（无缝循环）
                float f1 = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.45f;
                float f2 = Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.25f;
                float f3 = Mathf.Sin(2f * Mathf.PI * 330f * t + Mathf.Sin(2f * Mathf.PI * 12f * t) * 1.4f) * 0.22f;
                float f4 = Mathf.Sin(2f * Mathf.PI * 660f * t) * 0.10f;
                float n = Random.value * 2f - 1f;
                lp = Mathf.Lerp(lp, n, 0.18f);
                float buzz = lp * 0.14f;
                data[i] = Mathf.Clamp((f1 + f2 + f3 + f4 + buzz) * 0.85f, -1f, 1f);
            }
            var clip = AudioClip.Create("RailChargeLoop", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateRailLockClip(string name, float duration, float fLow, float fHigh, float volume)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                // 机械电磁继电器“咔嚓”咬合冲击 + 短促金属共鸣泛音
                float clickEnv = Mathf.Exp(-t * 42f);
                float n = Random.value * 2f - 1f;
                lp = Mathf.Lerp(lp, n, 0.45f);
                float mechClick = (lp * 0.85f + Mathf.Sin(2f * Mathf.PI * 1850f * i / SampleRate) * 0.45f) * clickEnv;
                float ringEnv = Mathf.Pow(1f - t, 2.2f);
                float ring = (Mathf.Sin(2f * Mathf.PI * fLow * i / SampleRate) * 0.50f
                            + Mathf.Sin(2f * Mathf.PI * fHigh * i / SampleRate) * 0.38f) * ringEnv;
                data[i] = Mathf.Clamp((mechClick * 0.65f + ring * 0.65f) * volume, -1f, 1f);
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void SynthesizeAllClips()
        {
            _laserShot = CreateSweepClip("LaserShot", 0.10f, 980f, 210f, 0.50f, addNoise: true);
            _rifleShot = CreateSweepClip("RifleShot", 0.08f, 680f, 150f, 0.56f, addNoise: true);
            _shotgunBlast = CreateShotgunClip("ShotgunBlast", 0.34f, 0.96f);
            _railgunFire = CreateRailgunClip("RailgunFire", 0.42f, 0.96f);
            _railChargeStart = CreateRailLockClip("RailChargeStart", 0.14f, 210f, 420f, 0.55f);
            _railChargeStage1 = CreateRailLockClip("RailChargeStage1", 0.22f, 440f, 880f, 0.86f);
            _railChargeMax = CreateRailLockClip("RailChargeMax", 0.30f, 587.33f, 1174.66f, 0.96f);
            _railChargeCancel = CreateSweepClip("RailChargeCancel", 0.18f, 480f, 110f, 0.52f, addNoise: true);
            _weaponSwitch = CreateChordClip("WeaponSwitch", 0.14f, new[] { 440f, 880f }, 0.65f);
            _gateLock = CreateSweepClip("GateLock", 0.42f, 160f, 38f, 0.92f, addNoise: true);
            _bossShieldBreak = CreateShieldBreakClip("BossShieldBreak", 0.58f, 0.98f);
            _bossOverdrive = CreateSweepClip("BossOverdrive", 0.72f, 120f, 760f, 0.88f, addNoise: true);
            _droneSummon = CreateChordClip("DroneSummon", 0.34f, new[] { 392f, 587.33f, 880f }, 0.75f);
            _stepWalk = CreateFootstepClip("StepWalk", 0.065f, 165f, 68f, 0.48f, metallic: 0.25f);
            _stepRun = CreateFootstepClip("StepRun", 0.09f, 210f, 52f, 0.78f, metallic: 0.45f);
            _jumpClip = CreateSweepClip("JumpBoost", 0.14f, 185f, 540f, 0.56f, addNoise: true);
            _landNormal = CreateFootstepClip("LandNormal", 0.12f, 145f, 44f, 0.72f, metallic: 0.30f);
            _landHeavy = CreateHeavyLandClip("LandHeavy", 0.32f, 0.96f);
            _enemyHit = CreateHitMarkerClip("EnemyHit", 0.11f, 0.90f);
            _critHit = CreateCritHitClip("CritHit", 0.22f, 1.0f);
            _enemyExplode = CreateKillExplosionClip("EnemyExplode", 0.58f, 0.96f);
            _bladeSlash = CreateBladeSlashClip("BladeSlash", 0.26f, 0.90f);
            _slideWhoosh = CreateWhooshClip("SlideWhoosh", 0.36f, 0.65f);
            _dodgeChime = CreateChordClip("DodgeChime", 0.22f, new[] { 784f, 1174.66f, 1567.98f }, 0.72f);
            _playerHit = CreatePlayerHitClip("PlayerHit", 0.28f, 0.96f);
            _shieldBreak = CreateShieldBreakClip("ShieldBreak", 0.48f, 0.98f);
            _shieldRegen = CreateSweepClip("ShieldRegen", 0.16f, 520f, 960f, 0.48f, addNoise: false);
            _waveStart = CreateChordClip("WaveStart", 0.42f, new[] { 330f, 440f, 659.25f }, 0.65f);
            _victory = CreateChordClip("Victory", 0.75f, new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.78f);
            _chestOpen = CreateChordClip("ChestOpen", 0.58f, new[] { 587.33f, 880f, 1174.66f, 1760f }, 0.78f);
            _reloadStart = CreateSweepClip("ReloadStart", 0.16f, 680f, 220f, 0.58f, addNoise: true);
            _reloadFinish = CreateChordClip("ReloadFinish", 0.20f, new[] { 560f, 1120f }, 0.72f);
            _emptyClick = CreateSweepClip("EmptyClick", 0.05f, 1450f, 850f, 0.55f, addNoise: true);
        }

        private AudioClip CreateShotgunClip(string name, float duration, float volume)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                // 重炮低频轰鸣 + 宽频散射爆裂 + 后段清脆泵动上膛“咔哒”
                float freq = Mathf.Lerp(185f, 36f, Mathf.Pow(t, 0.5f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float boom = Mathf.Sin(phase) * Mathf.Pow(1f - t, 1.7f) * 0.80f;
                float n = Random.value * 2f - 1f;
                lp = Mathf.Lerp(lp, n, Mathf.Lerp(0.55f, 0.14f, t));
                float blast = lp * Mathf.Pow(1f - t, 2.0f) * 0.88f;
                float rack = (t > 0.62f && t < 0.78f)
                    ? Mathf.Sin(2f * Mathf.PI * 1450f * i / SampleRate) * Mathf.Sin((t - 0.62f) / 0.16f * Mathf.PI) * 0.25f
                    : 0f;
                data[i] = Mathf.Clamp((boom + blast + rack) * volume, -1f, 1f);
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateRailgunClip(string name, float duration, float volume)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                // 电磁轨道高能爆裂劈啪 + 超高频电子啸叫衰减
                float freq = Mathf.Lerp(2600f, 110f, Mathf.Pow(t, 0.35f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float crack = (Mathf.Sin(phase) * 0.65f + Mathf.Sign(Mathf.Sin(phase)) * 0.30f) * Mathf.Pow(1f - t, 1.4f);
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(140f, 45f, t) * i / SampleRate) * Mathf.Pow(1f - t, 1.8f) * 0.60f;
                float zap = (Random.value * 2f - 1f) * Mathf.Pow(1f - t, 3.2f) * 0.65f;
                float hum = Mathf.Sin(2f * Mathf.PI * 880f * i / SampleRate) * Mathf.Pow(1f - t, 2.0f) * 0.24f;
                data[i] = Mathf.Clamp((crack + sub + zap + hum) * volume, -1f, 1f);
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateFootstepClip(string name, float duration, float startFreq, float endFreq, float volume, float metallic)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Pow(1f - t, 2.2f);
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / SampleRate;

                float thud = Mathf.Sin(phase) * 0.75f;
                float noise = Random.value * 2f - 1f;
                lp = Mathf.Lerp(lp, noise, 0.25f);
                float clack = t < 0.18f ? Mathf.Sin(2f * Mathf.PI * 1150f * i / SampleRate) * (1f - t / 0.18f) * metallic : 0f;
                data[i] = Mathf.Clamp((thud * env + lp * env * 0.45f + clack) * volume, -1f, 1f);
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateHeavyLandClip(string name, float duration, float volume)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                // 重重落地深沉撞击 + 战靴液压缓冲放气声
                float freq = Mathf.Lerp(155f, 28f, Mathf.Pow(t, 0.55f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float boom = Mathf.Sin(phase) * Mathf.Pow(1f - t, 1.5f) * 0.85f;
                float noise = Random.value * 2f - 1f;
                lp = Mathf.Lerp(lp, noise, Mathf.Lerp(0.38f, 0.10f, t));
                float hydraulicHiss = t > 0.12f ? lp * Mathf.Pow(1f - t, 1.4f) * 0.55f : lp * 0.65f;
                float clank = t < 0.08f ? Mathf.Sin(2f * Mathf.PI * 820f * i / SampleRate) * (1f - t / 0.08f) * 0.45f : 0f;
                data[i] = Mathf.Clamp((boom + hydraulicHiss + clank) * volume, -1f, 1f);
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // === Synthwave 战斗 BGM（150 BPM，4 小节无缝循环，Dm - Bb - C - A 进行）===
        private AudioClip CreateSynthwaveCombatLoop()
        {
            const float beatDur = 0.40f; // 150 BPM
            const int totalBeats = 16;   // 4 bars = 6.4s
            float totalDur = beatDur * totalBeats;
            int count = Mathf.RoundToInt(SampleRate * totalDur);
            float[] data = new float[count];

            float[] barBass = { 73.42f, 58.27f, 65.41f, 55.00f }; // D2, Bb1, C2, A1
            float[][] barArps =
            {
                new[] { 293.66f, 349.23f, 440.00f, 523.25f }, // Dm7
                new[] { 233.08f, 293.66f, 349.23f, 440.00f }, // BbMaj7
                new[] { 261.63f, 329.63f, 392.00f, 523.25f }, // C
                new[] { 220.00f, 277.18f, 329.63f, 440.00f }  // A
            };

            float bassLp = 0f;
            float snareLp = 0f;

            for (int i = 0; i < count; i++)
            {
                float time = (float)i / SampleRate;
                float beatPos = time / beatDur;
                int beatIdx = Mathf.FloorToInt(beatPos) % totalBeats;
                int barIdx = beatIdx / 4;
                float beatFrac = beatPos - Mathf.Floor(beatPos);

                // 1. 四拍电子底鼓（Kick）
                float kick = 0f;
                if (beatFrac < 0.28f)
                {
                    float kt = beatFrac / 0.28f;
                    float kFreq = Mathf.Lerp(125f, 42f, Mathf.Pow(kt, 0.45f));
                    kick = Mathf.Sin(2f * Mathf.PI * kFreq * beatFrac * beatDur) * Mathf.Pow(1f - kt, 2.2f) * 0.62f;
                }

                // 2. 反拍电子军鼓（Snare on beats 1, 3 of each bar）
                float snare = 0f;
                if ((beatIdx % 2 == 1) && beatFrac < 0.30f)
                {
                    float st = beatFrac / 0.30f;
                    float n = Random.value * 2f - 1f;
                    snareLp = Mathf.Lerp(snareLp, n, 0.32f);
                    float body = Mathf.Sin(2f * Mathf.PI * 185f * beatFrac * beatDur) * Mathf.Pow(1f - st, 3.0f);
                    snare = (snareLp * 0.48f + body * 0.30f) * Mathf.Pow(1f - st, 1.8f);
                }

                // 3. 16 分音符 Synthwave 驱动贝斯脉冲
                float stepPos = beatPos * 4f;
                float stepFrac = stepPos - Mathf.Floor(stepPos);
                float bFreq = barBass[barIdx];
                float rawSaw = 2f * ((time * bFreq) - Mathf.Floor(time * bFreq + 0.5f));
                float subSin = Mathf.Sin(2f * Mathf.PI * bFreq * time);
                bassLp = Mathf.Lerp(bassLp, rawSaw * 0.65f + subSin * 0.55f, 0.14f);
                float bassEnv = Mathf.Pow(1f - stepFrac, 1.35f);
                float bass = bassLp * bassEnv * 0.42f;

                // 4. 8 分音符赛博合成器琶音
                int eighthIdx = Mathf.FloorToInt(beatPos * 2f);
                float eighthFrac = (beatPos * 2f) - eighthIdx;
                float arpFreq = barArps[barIdx][eighthIdx % 4];
                float arpWave = Mathf.Sin(2f * Mathf.PI * arpFreq * time) * 0.6f
                              + Mathf.Sin(2f * Mathf.PI * arpFreq * 2f * time) * 0.2f;
                float arp = arpWave * Mathf.Pow(1f - eighthFrac, 1.8f) * 0.20f;

                // 5. 轻脆 Hi-hat 反拍切分
                float hat = 0f;
                if (eighthIdx % 2 == 1 && eighthFrac < 0.14f)
                {
                    hat = (Random.value * 2f - 1f) * Mathf.Pow(1f - eighthFrac / 0.14f, 2.5f) * 0.14f;
                }

                data[i] = Mathf.Clamp((kick + snare + bass + arp + hat) * 0.82f, -1f, 1f);
            }

            var clip = AudioClip.Create("BgmSynthwaveCombat", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // === Boss 战高压急速 Synthwave BGM（168 BPM，暗黑驱动贝斯 + 高压双倍速鼓点）===
        private AudioClip CreateBossSynthwaveLoop()
        {
            const float beatDur = 0.35714f; // ~168 BPM
            const int totalBeats = 16;      // 4 bars
            float totalDur = beatDur * totalBeats;
            int count = Mathf.RoundToInt(SampleRate * totalDur);
            float[] data = new float[count];

            float[] barBass = { 65.41f, 61.74f, 77.78f, 58.27f }; // C2 - B1 - Eb2 - Bb1 (高压紧张感)
            float[][] barLeads =
            {
                new[] { 261.63f, 311.13f, 392.00f, 523.25f },
                new[] { 246.94f, 311.13f, 369.99f, 493.88f },
                new[] { 311.13f, 392.00f, 466.16f, 622.25f },
                new[] { 233.08f, 293.66f, 349.23f, 466.16f }
            };

            float bassLp = 0f;
            float snareLp = 0f;

            for (int i = 0; i < count; i++)
            {
                float time = (float)i / SampleRate;
                float beatPos = time / beatDur;
                int beatIdx = Mathf.FloorToInt(beatPos) % totalBeats;
                int barIdx = beatIdx / 4;
                float beatFrac = beatPos - Mathf.Floor(beatPos);

                float kick = 0f;
                if (beatFrac < 0.26f)
                {
                    float kt = beatFrac / 0.26f;
                    float kFreq = Mathf.Lerp(140f, 40f, Mathf.Pow(kt, 0.42f));
                    kick = Mathf.Sin(2f * Mathf.PI * kFreq * beatFrac * beatDur) * Mathf.Pow(1f - kt, 2.0f) * 0.68f;
                }

                float snare = 0f;
                if ((beatIdx % 2 == 1) && beatFrac < 0.28f)
                {
                    float st = beatFrac / 0.28f;
                    snareLp = Mathf.Lerp(snareLp, Random.value * 2f - 1f, 0.36f);
                    float body = Mathf.Sin(2f * Mathf.PI * 195f * beatFrac * beatDur) * Mathf.Pow(1f - st, 3.0f);
                    snare = (snareLp * 0.52f + body * 0.32f) * Mathf.Pow(1f - st, 1.7f);
                }

                float stepPos = beatPos * 4f;
                float stepFrac = stepPos - Mathf.Floor(stepPos);
                float bFreq = barBass[barIdx];
                float rawSaw = 2f * ((time * bFreq) - Mathf.Floor(time * bFreq + 0.5f));
                float subSin = Mathf.Sin(2f * Mathf.PI * bFreq * time);
                bassLp = Mathf.Lerp(bassLp, rawSaw * 0.72f + subSin * 0.52f, 0.18f);
                float bass = bassLp * Mathf.Pow(1f - stepFrac, 1.2f) * 0.46f;

                int sixteenthIdx = Mathf.FloorToInt(stepPos);
                float leadFreq = barLeads[barIdx][sixteenthIdx % 4];
                float lead = (Mathf.Sin(2f * Mathf.PI * leadFreq * time) * 0.5f + Mathf.Sign(Mathf.Sin(2f * Mathf.PI * leadFreq * time)) * 0.14f)
                             * Mathf.Pow(1f - stepFrac, 1.6f) * 0.22f;

                data[i] = Mathf.Clamp((kick + snare + bass + lead) * 0.85f, -1f, 1f);
            }

            var clip = AudioClip.Create("BgmCyberBoss", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // === 清房后舒缓赛博氛围音乐（6.4s 无缝循环）===
        private AudioClip CreateAmbientCalmLoop()
        {
            const float totalDur = 6.4f;
            int count = Mathf.RoundToInt(SampleRate * totalDur);
            float[] data = new float[count];
            float[] freqs = { 146.83f, 220.00f, 329.63f, 349.23f }; // Dm9

            for (int i = 0; i < count; i++)
            {
                float time = (float)i / SampleRate;
                float swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * time / totalDur);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * time) * 0.25f;
                    sum += Mathf.Sin(2f * Mathf.PI * (freqs[f] * 1.003f) * time) * 0.12f;
                }
                data[i] = Mathf.Clamp(sum * swell * 0.55f, -1f, 1f);
            }

            var clip = AudioClip.Create("BgmCyberCalm", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateCritHitClip(string name, float duration, float volume)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Pow(1f - t, 1.85f);
                // 瓦洛兰特 / Apex 同款清脆爆头金属“叮——！”（初始破甲脆响 + 2793Hz/4186Hz/5587Hz 晶体金属泛音）
                float crack = t < 0.045f ? ((Random.value * 2f - 1f) * 0.55f + Mathf.Sin(2f * Mathf.PI * 1650f * i / SampleRate) * 0.65f) * (1f - t / 0.045f) : 0f;
                lp = Mathf.Lerp(lp, crack, 0.65f);
                float bell = Mathf.Sin(2f * Mathf.PI * 2793.8f * i / SampleRate) * 0.48f
                           + Mathf.Sin(2f * Mathf.PI * 4186.0f * i / SampleRate) * 0.34f
                           + Mathf.Sin(2f * Mathf.PI * 5587.6f * i / SampleRate) * 0.20f;
                data[i] = Mathf.Clamp((bell * env + lp * 0.72f) * volume, -1f, 1f);
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateBladeSlashClip(string name, float duration, float volume)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Sin(Mathf.Pow(t, 0.7f) * Mathf.PI);
                float freq = Mathf.Lerp(1750f, 260f, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float plasma = (Mathf.Sin(phase) * 0.55f + Mathf.Sign(Mathf.Sin(phase * 1.5f)) * 0.25f) * env;
                float noise = Random.value * 2f - 1f;
                lp = Mathf.Lerp(lp, noise, 0.35f);
                data[i] = Mathf.Clamp((plasma + lp * env * 0.55f) * volume, -1f, 1f);
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateHitMarkerClip(string name, float duration, float volume)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Pow(1f - t, 2.2f);
                float tone = Mathf.Sin(2f * Mathf.PI * 2300f * i / SampleRate) * 0.55f
                           + Mathf.Sin(2f * Mathf.PI * 3450f * i / SampleRate) * 0.35f;
                float click = t < 0.12f ? (Random.value * 2f - 1f) * (1f - t / 0.12f) * 0.65f : 0f;
                data[i] = Mathf.Clamp((tone * env + click) * volume, -1f, 1f);
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateKillExplosionClip(string name, float duration, float volume)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float subPhase = 0f;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float subFreq = Mathf.Lerp(170f, 30f, Mathf.Pow(t, 0.7f));
                subPhase += 2f * Mathf.PI * subFreq / SampleRate;
                float subEnv = Mathf.Pow(1f - t, 1.5f);
                float sub = Mathf.Sin(subPhase) * subEnv * 0.72f;

                float noise = Random.value * 2f - 1f;
                lp = Mathf.Lerp(lp, noise, Mathf.Lerp(0.45f, 0.08f, t));
                float crackle = lp * Mathf.Pow(1f - t, 1.9f) * 0.85f;

                float chime = 0f;
                if (t < 0.38f)
                {
                    float ct = t / 0.38f;
                    float f = ct < 0.35f ? 880f : 1318.5f;
                    chime = Mathf.Sin(2f * Mathf.PI * f * i / SampleRate) * Mathf.Pow(1f - ct, 1.4f) * 0.38f;
                }

                data[i] = Mathf.Clamp((sub + crackle + chime) * volume, -1f, 1f);
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreatePlayerHitClip(string name, float duration, float volume)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Pow(1f - t, 1.6f);
                float freq = Mathf.Lerp(190f, 52f, t);
                phase += 2f * Mathf.PI * freq / SampleRate;

                float thud = Mathf.Sin(phase) * 0.75f + Mathf.Sign(Mathf.Sin(phase * 1.5f)) * 0.25f;
                float zap = (Random.value * 2f - 1f) * Mathf.Pow(1f - t, 3.0f) * 0.65f;
                data[i] = Mathf.Clamp((thud * env + zap) * volume, -1f, 1f);
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateShieldBreakClip(string name, float duration, float volume)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Pow(1f - t, 1.3f);
                float freq = Mathf.Lerp(1100f, 95f, Mathf.Pow(t, 0.85f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float powerDown = (Mathf.Sin(phase) * 0.55f + Mathf.Sign(Mathf.Sin(phase)) * 0.25f) * env;
                float shatter = (Random.value * 2f - 1f) * Mathf.Sin(t * 95f) * Mathf.Pow(1f - t, 2.0f) * 0.75f;
                data[i] = Mathf.Clamp((powerDown + shatter) * volume, -1f, 1f);
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateSweepClip(string name, float duration, float startFreq, float endFreq, float volume, bool addNoise)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(startFreq, endFreq, t * t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = (1f - t) * (1f - t);
                float wave = Mathf.Sin(phase) * 0.75f + Mathf.Sign(Mathf.Sin(phase)) * 0.15f;
                if (addNoise)
                {
                    wave += (Random.value * 2f - 1f) * 0.25f * (1f - t);
                }
                data[i] = Mathf.Clamp(wave * env * volume, -1f, 1f);
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateWhooshClip(string name, float duration, float volume)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Sin(t * Mathf.PI);
                float noise = Random.value * 2f - 1f;
                float cutoff = Mathf.Lerp(0.32f, 0.06f, t);
                lp = Mathf.Lerp(lp, noise, cutoff);
                data[i] = Mathf.Clamp(lp * env * volume * 1.8f, -1f, 1f);
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateChordClip(string name, float duration, float[] freqs, float volume)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Min(1f, t * 25f) * Mathf.Pow(1f - t, 1.25f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    float noteStart = f * 0.07f;
                    if (t >= noteStart)
                    {
                        float nt = (t - noteStart) / (1f - noteStart);
                        sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * i / SampleRate) * Mathf.Pow(1f - nt, 1.1f);
                    }
                }
                data[i] = Mathf.Clamp((sum / freqs.Length) * env * volume * 1.6f, -1f, 1f);
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
