using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CosmicIndifference.Items
{
    public class CosmicIndifference : ModItem
    {
        private static readonly SoundStyle MusicStyle = new SoundStyle("CosmicIndifference/Sounds/Music/CosmicIndifference");

        public override void SetDefaults()
        {
            Item.width = 32;
            Item.height = 32;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = 1;
            Item.useAnimation = 1;
            Item.autoReuse = false;
            Item.noMelee = true;
            Item.channel = false;
            Item.DamageType = DamageClass.Magic;
            Item.damage = 50;
            Item.knockBack = 5f;
            Item.mana = 0;
            Item.value = Item.buyPrice(0, 10, 0, 0);
            Item.rare = ItemRarityID.Purple;
            Item.shoot = ProjectileID.Starfury;
            Item.shootSpeed = 8f;
        }

        public override void HoldItem(Player player)
        {
            var rhythm = RhythmSystem.Instance;
            if (rhythm == null) return;

            if (!rhythm.IsActive)
            {
                if (rhythm.PlaybackTime > 0f)
                    rhythm.ResumeRhythm(MusicStyle, player);
                else
                    rhythm.StartRhythm(MusicStyle, player);
            }
        }

        public override void UpdateInventory(Player player)
        {
            if (player.HeldItem != Item)
            {
                var rhythm = RhythmSystem.Instance;
                if (rhythm != null && rhythm.IsActive)
                    rhythm.StopRhythm();
            }
        }

        public override bool CanUseItem(Player player)
        {
            var rhythm = RhythmSystem.Instance;
            if (rhythm == null || !rhythm.IsActive) return false;

            if (rhythm.TryHit())
                FireProjectiles(player);

            return false;
        }

        private void FireProjectiles(Player player)
        {
            var rhythm = RhythmSystem.Instance;
            var source = player.GetSource_ItemUse(Item);

            // 基础1个弹幕，每5个perfect多1个，最多20个
            int baseCount = 1;
            int bonusCount = rhythm != null ? rhythm.StarCount : 0;
            int projectileCount = System.Math.Min(baseCount + bonusCount, 20);

            // 伤害乘以倍率
            int damage = (int)(Item.damage * (rhythm?.DamageMultiplier ?? 1f));

            for (int i = 0; i < projectileCount; i++)
            {
                float angle = MathHelper.TwoPi / projectileCount * i;
                Vector2 dir = new Vector2((float)System.Math.Cos(angle), (float)System.Math.Sin(angle)) * Item.shootSpeed;
                Projectile.NewProjectile(source, player.Center, dir, Item.shoot, damage, Item.knockBack, player.whoAmI);
            }
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.Wood, 5)
                .Register();
        }
    }
}
