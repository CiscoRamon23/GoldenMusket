using Triforge.Api;

namespace GoldenHandgun;

internal static class HandgunLoot
{
    internal static void Install(ModContext context, HandgunFire gun)
    {
        var bulletPicture = context.LoadImage("Content/rifle_bullet.png");
        var table = context.AddLootTable("bullet_drops", "Golden Musket bullets");
        var thing = LootThing.Own(
            "Rifle Bullet",
            bulletPicture,
            got => gun.AddAmmo(got.Count)
        );
        var entry = table.Add(thing, 1, "rifle_bullet");

        // Keep the original arrow drop and add one rifle bullet beside it.
        // The rolled result is checked so non-arrow loot is left untouched.
        Game.Loot.Rolled.Subscribe(roll =>
        {
            if (!roll.Got.Any(got =>
                got.What?.Name.Contains("arrow", StringComparison.OrdinalIgnoreCase) == true))
                return;

            roll.Got.Add(new LootGot(entry, 1));
        });
    }
}
