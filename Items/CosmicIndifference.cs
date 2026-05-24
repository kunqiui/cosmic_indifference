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
        private ActiveSound _activeMusic;

        public override void SetDefaults()
        {
            Item.width = 32;
            Item.height = 32;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.autoReuse = true;
            Item.noMelee = true;
            Item.channel = true;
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
            if (!player.channel)
            {
                _activeMusic?.Stop();
                _activeMusic = null;
                return;
            }

            if (_activeMusic == null || !_activeMusic.IsPlaying)
                _activeMusic = new ActiveSound(MusicStyle, player.Center);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            int projectileCount = 12;
            for (int i = 0; i < projectileCount; i++)
            {
                float angle = MathHelper.TwoPi / projectileCount * i;
                Vector2 dir = new Vector2((float)System.Math.Cos(angle), (float)System.Math.Sin(angle)) * Item.shootSpeed;
                Projectile.NewProjectile(source, position, dir, type, damage, knockback, player.whoAmI);
            }
            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.Wood, 5)
                .Register();
        }
    }
}
