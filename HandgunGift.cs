using Triforge.Api;

namespace GoldenHandgun;

public static class HandgunGift
{
    public static void Install(ModContext context, ModItemType handgun)
    {
        bool handled = false;

        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (handled || !Game.World.IsPlaying)
                return;

            handled = true;

            // Check whether this save already received the handgun.
            bool alreadyReceived =
                context.FileData.Get("HandgunReceived", false);

            if (alreadyReceived)
                return;

            // Give and equip the handgun.
            Game.Items.Mods.Give(handgun);
            Game.Items.Mods.Equip(handgun);

            // Save the delivery status.
            context.FileData.Set("HandgunReceived", true);

            context.Log("Golden Musket given to Link!");
        });
    }
}
