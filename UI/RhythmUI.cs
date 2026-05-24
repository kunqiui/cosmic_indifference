using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;
using Terraria.UI;

namespace CosmicIndifference.UI
{
    public class RhythmUIState : UIState
    {
        private const int BarWidth = 600;
        private const int BarHeight = 50;
        private const float LookAheadSeconds = 2f;

        // 判定线在条上的X位置（左侧20%处）
        private const float JudgeLineX = BarWidth * 0.2f;

        private UIPanel _panel;

        public override void OnInitialize()
        {
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);

            var rhythm = RhythmSystem.Instance;
            if (rhythm == null || !rhythm.IsActive) return;

            Vector2 barOrigin = new Vector2(
                Main.screenWidth / 2f - BarWidth / 2f,
                Main.screenHeight - 110f
            );

            // 画轨道背景
            DrawRect(spriteBatch, barOrigin, new Vector2(BarWidth, BarHeight), new Color(30, 30, 60, 180));

            // 画 PERFECT 信息背景框（节奏条正上方）
            DrawRect(spriteBatch, barOrigin + new Vector2(0, -80), new Vector2(BarWidth, 75), new Color(20, 20, 40, 180));

            // 画判定线（白色竖线）
            DrawRect(spriteBatch, barOrigin + new Vector2(JudgeLineX - 2, 0), new Vector2(4, BarHeight), Color.White);

            // 画节拍块
            float now = rhythm.PlaybackTime;
            List<float> upcoming = rhythm.GetUpcomingBeats(20);

            foreach (float beatTime in upcoming)
            {
                float timeUntil = beatTime - now;
                if (timeUntil < -RhythmSystem.HitWindow || timeUntil > LookAheadSeconds)
                    continue;

                // 节拍块X位置：从右侧滚向判定线
                float x = JudgeLineX + (timeUntil / LookAheadSeconds) * (BarWidth - JudgeLineX);

                // 颜色：越近越亮
                float proximity = 1f - (timeUntil / LookAheadSeconds);
                Color beatColor = Color.Lerp(new Color(100, 100, 255), new Color(255, 220, 50), proximity);

                DrawRect(spriteBatch, barOrigin + new Vector2(x - 10, 5), new Vector2(20, BarHeight - 10), beatColor);
            }

            // 画判定反馈文字（节奏条正上方中央）
            if (_hitFeedbackTimer > 0)
            {
                float alpha = _hitFeedbackTimer / 30f;
                Utils.DrawBorderStringFourWay(spriteBatch, Terraria.GameContent.FontAssets.MouseText.Value,
                    _hitFeedbackText,
                    barOrigin.X + BarWidth / 2f,
                    barOrigin.Y - 25f,
                    _hitFeedbackColor * alpha,
                    Color.Black * alpha, Vector2.Zero, 1.2f);
                _hitFeedbackTimer--;
            }

            // 画星星（节奏条上方）
            int stars = rhythm.StarCount;
            string starText = stars > 0 ? new string('★', System.Math.Min(stars, 20)) : "☆";
            Utils.DrawBorderStringFourWay(spriteBatch, Terraria.GameContent.FontAssets.MouseText.Value,
                starText,
                barOrigin.X + BarWidth / 2f,
                barOrigin.Y - 50f,
                new Color(255, 220, 50), Color.Black, Vector2.Zero, 1f);

            // 画perfect计数和伤害倍率（星星上方）
            string statsText = $"PERFECT: {rhythm.PerfectCount}  伤害: x{rhythm.DamageMultiplier:F3}";
            Utils.DrawBorderStringFourWay(spriteBatch, Terraria.GameContent.FontAssets.MouseText.Value,
                statsText,
                barOrigin.X + BarWidth / 2f,
                barOrigin.Y - 72f,
                Color.White, Color.Black, Vector2.Zero, 0.9f);
        }

        private int _hitFeedbackTimer;
        private string _hitFeedbackText = "";
        private Color _hitFeedbackColor = Color.White;

        public void ShowHit()
        {
            _hitFeedbackText = "PERFECT!";
            _hitFeedbackColor = new Color(255, 220, 50);
            _hitFeedbackTimer = 30;
        }

        public void ShowMiss()
        {
            _hitFeedbackText = "MISS";
            _hitFeedbackColor = new Color(255, 80, 80);
            _hitFeedbackTimer = 30;
        }

        private void DrawRect(SpriteBatch sb, Vector2 pos, Vector2 size, Color color)
        {
            sb.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value,
                new Rectangle((int)pos.X, (int)pos.Y, (int)size.X, (int)size.Y),
                color);
        }
    }

    public class RhythmUISystem : ModSystem
    {
        private UserInterface _ui;
        public static RhythmUIState UIState { get; private set; }

        public override void Load()
        {
            if (!Main.dedServ)
            {
                _ui = new UserInterface();
                UIState = new RhythmUIState();
                UIState.Activate();
            }
        }

        public override void PostUpdateEverything()
        {
            var rhythm = RhythmSystem.Instance;
            if (rhythm == null) return;

            // 在这里订阅事件（只订阅一次）
            rhythm.OnBeatHit -= OnBeatHit;
            rhythm.OnBeatHit += OnBeatHit;
            rhythm.OnBeatMiss -= OnBeatMiss;
            rhythm.OnBeatMiss += OnBeatMiss;
        }

        private static void OnBeatHit() => UIState?.ShowHit();
        private static void OnBeatMiss() => UIState?.ShowMiss();

        public override void UpdateUI(GameTime gameTime)
        {
            if (RhythmSystem.Instance?.IsActive == true)
                _ui?.Update(gameTime);
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int idx = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
            if (idx >= 0)
            {
                layers.Insert(idx, new LegacyGameInterfaceLayer(
                    "CosmicIndifference: RhythmBar",
                    () =>
                    {
                        if (RhythmSystem.Instance?.IsActive == true)
                            UIState?.Draw(Main.spriteBatch);
                        return true;
                    },
                    InterfaceScaleType.UI));
            }
        }
    }
}
