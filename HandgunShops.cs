using Triforge.Api;

namespace GoldenHandgun;

internal static class HandgunShops
{
    internal static void Install(ModContext context, HandgunFire gun)
    {
        var bulletPicture = context.LoadImage("Content/rifle_bullet.png");

        Game.Shops.Wares = place =>
        {
            if (place.Ware != ShopWareKind.Heart)
                return null;

            int price = place.Area switch
            {
                AreaId.Kakariko => 50, // 50 bullets at 1 rupee each.
                AreaId.LakeHylia => 75, // 50 bullets at 1.5 rupees each.
                AreaId.DeathMountainEast => 90, // 50 bullets at 1.8 rupees each.
                AreaId.DarkDeathMountainEast => 90,
                _ => -1
            };
            if (price < 0)
                return null;

            return new ShopWare
            {
                Picture = bulletPicture,
                Price = price,
                Stays = true,
                CanBuy = () => gun.CanReceiveAmmo,
                Bought = () => gun.AddAmmo(50)
            };
        };
    }
}
