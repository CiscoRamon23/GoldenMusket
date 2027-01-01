using Triforge.Api;

namespace GoldenHandgun;

public sealed class GoldenHandgunMod : Mod
{
    public override string Id => "GoldenHandgun";
    public override string Name => "Golden Musket";
    public override Version Version => new(1, 0, 0);
    public override string Author => "Cisco";
    public override string Description => "Adds a golden musket to the game. Gun sprite by AuraSoft (Aura Game Studio): https://auragamestudio.itch.io/pixel-art-gun-icons-16x16?download";
    public override string Website => "https://github.com/CiscoRamon23/GoldenMusket";

    public override void LoadServer(ModServer server)
    {
    }

    public override void Load(ModContext context)
    {
        // Gun artwork credit: AuraSoft (Aura Game Studio),
        // https://auragamestudio.itch.io/pixel-art-gun-icons-16x16?download
        // Load the inventory icon.
        var icon = context.LoadImage("Content/golden_musket_icon.png");
        var verticalImage = context.LoadImage("Content/golden_musket_n-s.png");

        // Load the firing animation.
        var animation = context.LoadAseprite(
            "Content/golden_musket_animated.aseprite"
        );

        // Create the custom weapon.
        var weapon = context.AddWeapon(
            "goldenhandgun",
            "Golden Musket"
        );

        // Use the firing animation as the weapon image.
        weapon.Image = animation.Image;

        // Center of the handle pixel (2, 10) in the original right-facing artwork.
        const double handleX = 2.5, handleY = 10.5;
        // South-facing sprite, centered on the grip near the top.
        const double verticalGripX = 6.5, verticalGripY = 2.5;
        // Don't show the weapon while charging.
        weapon.ShowsCharging = false;

        // Create a 13-frame firing stroke.
        var firingStroke = WeaponStroke.Thrust(
            reach: 0,
            frames: animation.Image.FrameCount
        );

        // Only the projectile should damage enemies.
        firingStroke.Cuts = 0;
        firingStroke.Push = 0;

        firingStroke.Sound = null; // HandgunFire plays the selected musket sound.

        // Render only while this stroke is active. Keep the handle fixed at the hand.
        firingStroke.Draw = swing =>
        {
            if ((uint)swing.Frame >= (uint)animation.Image.FrameCount) return;
            bool vertical = swing.Facing is Facing.Up or Facing.Down;
            var image = vertical ? verticalImage : animation.Image;
            int frame = vertical ? 0 : swing.Frame;

            var (x, y) = HandgunFire.Grip(swing);
            bool left = swing.Facing == Facing.Left;
            // Mirror the pivot with the artwork. Scaling happens around this point.
            double pivotX = vertical ? verticalGripX : left ? image.FrameWidth - handleX : handleX;
            double pivotY = vertical ? verticalGripY : handleY;
            var style = new PictureStyle
            {
                Scale = 0.5,
                FlipX = left,
                Angle = swing.Facing == Facing.Up ? 180 : 0,
                PivotX = pivotX,
                PivotY = pivotY,
                InFront = true,
                Priority = 2
            };
            Game.Graphics.DrawWorld(image, frame, x - pivotX, y - pivotY, style);
        };

        weapon.Strokes.Add(firingStroke);

        // Register the weapon as an inventory item.
        var handgun = context.RegisterItem(
            new GoldenHandgunItem(weapon, icon)
        );

        HandgunFire.Install(context, weapon, firingStroke, handgun);
        HandgunGift.Install(context, handgun);

        Log("Golden Musket registered!");
    }
}
