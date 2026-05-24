using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using Terraria;
using Terraria.Audio;
using Terraria.ModLoader;

namespace CosmicIndifference
{
    public class BeatData
    {
        public float tempo { get; set; }
        public List<float> beats { get; set; }
    }

    public class RhythmSystem : ModSystem
    {
        public static RhythmSystem Instance => ModContent.GetInstance<RhythmSystem>();

        public List<float> BeatTimes { get; private set; } = new();
        public bool IsActive { get; private set; }
        public float PlaybackTime => _pausedAt + (IsActive ? (float)_stopwatch.Elapsed.TotalSeconds : 0f);

        public const float HitWindow = 0.15f;

        private int _nextBeatIndex;
        private readonly Stopwatch _stopwatch = new();
        private ActiveSound _activeMusic;
        private float _pausedAt;

        public event Action OnBeatHit;
        public event Action OnBeatMiss;

        // perfect计数和伤害倍率
        public int PerfectCount { get; private set; }
        public float DamageMultiplier { get; private set; } = 0.9f;
        public int StarCount => PerfectCount / 5;

        public override void OnModLoad()
        {
            try
            {
                using var stream = Mod.GetFileStream("beats.json");
                using var reader = new StreamReader(stream);
                var json = reader.ReadToEnd();
                var data = JsonSerializer.Deserialize<BeatData>(json);
                BeatTimes = data.beats;
            }
            catch (Exception e)
            {
                Mod.Logger.Warn("beats.json 加载失败: " + e.Message);
                BeatTimes = new List<float>();
            }
        }

        public void StartRhythm(SoundStyle musicStyle, Player player)
        {
            IsActive = true;
            _nextBeatIndex = 0;
            _pausedAt = 0f;
            PerfectCount = 0;
            DamageMultiplier = 1f;
            _stopwatch.Restart();
            _activeMusic = new ActiveSound(musicStyle, player.Center);
        }

        public void PauseRhythm()
        {
            if (!IsActive) return;
            _pausedAt += (float)_stopwatch.Elapsed.TotalSeconds;
            _stopwatch.Stop();
            _stopwatch.Reset();
            IsActive = false;
            _activeMusic?.Stop();
            _activeMusic = null;
        }

        public void ResumeRhythm(SoundStyle musicStyle, Player player)
        {
            if (IsActive) return;
            IsActive = true;
            _stopwatch.Restart();
            // 重新播放音乐并跳过已播放部分（ActiveSound不支持seek，只能重新播放）
            _activeMusic = new ActiveSound(musicStyle, player.Center);
            // 跳过已过去的节拍
            while (_nextBeatIndex < BeatTimes.Count && BeatTimes[_nextBeatIndex] < _pausedAt - HitWindow)
                _nextBeatIndex++;
        }

        public void StopRhythm()
        {
            IsActive = false;
            _stopwatch.Stop();
            _stopwatch.Reset();
            _nextBeatIndex = 0;
            _pausedAt = 0f;
            _activeMusic?.Stop();
            _activeMusic = null;
        }

        public override void PostUpdateEverything()
        {
            if (!IsActive) return;

            float now = PlaybackTime;

            // 音乐自然结束后重置
            if (_activeMusic != null && !_activeMusic.IsPlaying)
            {
                StopRhythm();
                return;
            }

            // 检查是否有节拍超时未命中
            while (_nextBeatIndex < BeatTimes.Count &&
                   now > BeatTimes[_nextBeatIndex] + HitWindow)
            {
                PerfectCount = 0;
                DamageMultiplier = 1.0f;
                OnBeatMiss?.Invoke();
                _nextBeatIndex++;
            }
        }

        // 玩家点击时调用，返回是否命中节拍
        public bool TryHit()
        {
            if (!IsActive || _nextBeatIndex >= BeatTimes.Count)
                return false;

            float beatTime = BeatTimes[_nextBeatIndex];
            float diff = Math.Abs(PlaybackTime - beatTime);

            if (diff <= HitWindow)
            {
                PerfectCount++;
                DamageMultiplier = DamageMultiplier + 0.01f;
                OnBeatHit?.Invoke();
                _nextBeatIndex++;
                return true;
            }
            return false;
        }

        // 获取接下来N个节拍的时间（用于UI渲染）
        public List<float> GetUpcomingBeats(int count)
        {
            var result = new List<float>();
            for (int i = _nextBeatIndex; i < Math.Min(_nextBeatIndex + count, BeatTimes.Count); i++)
                result.Add(BeatTimes[i]);
            return result;
        }
    }
}
