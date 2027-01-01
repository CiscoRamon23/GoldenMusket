using Triforge.Api;
using Triforge.Presentation.Ui;
using Microsoft.Xna.Framework;

namespace GoldenHandgun;

internal sealed class HandgunFire
{
    const bool UseFasterShot = false; // false = 2.5x, true = 3x
    const string ShotSound = UseFasterShot ? "Content/musket_shot_3x.wav" : "Content/musket_shot.wav";
    const int Capacity = 50, PricePerRound = 2;
    const int Speed = 8, Range = 192, Damage = 4;
    const int BarrelLength = 10;
    readonly List<Bullet> bullets = new();
    readonly ModContext context;
    int Rounds
    {
        get => Math.Clamp(context.FileData.Get("HandgunAmmo", Capacity), 0, Capacity);
        set => context.FileData.Set("HandgunAmmo", value);
    }

    HandgunFire(ModContext context) => this.context = context;
    ModImage projectile;

    sealed class Bullet
    {
        public double X, Y;
        public int Dx, Dy, Floor, Travel;
        public PictureStyle Style;
    }

    // Shared by the gun artwork and the barrel, in world pixels.
    internal static (double, double) Grip(WeaponSwing swing)
    {
        var (x, y) = swing.Hand;
        return swing.Facing switch
        {
            Facing.Up => (x - 8, y + 4),
            Facing.Down => (x + 7, y + 1),
            _ => (x, y)
        };
    }

    internal static void Install(ModContext context, ModWeapon weapon, WeaponStroke stroke, ModItemType item)
    {
        var gun = new HandgunFire(context) { projectile = context.LoadImage("Content/bullet_firing.png") };
        var icon = context.LoadImage("Content/bullet_firing2.png");
        var pixels = icon.GetPixels();
        // Availability checks can run repeatedly. Only a started shot spends rupees.
        weapon.CanStrike = () => gun.Rounds > 0 || Game.Link.Rupees >= PricePerRound;
        stroke.Started = gun.Fire;
        Game.Events.Frame.Ended.Subscribe(_ => gun.Tick());
        Game.Events.World.RoomChanged.Subscribe(_ => gun.bullets.Clear());
        Game.Events.World.AreaEntered.Subscribe(_ => gun.bullets.Clear());
        Game.Events.Game.FileStarted.Subscribe(_ => gun.bullets.Clear());
        Game.Events.Game.StateLoaded.Subscribe(_ => gun.bullets.Clear());
        HandgunLoot.Install(context, gun);
        HandgunShops.Install(context, gun);

        Game.Ui.Hud.Add("GoldenHandgun.Ammo", "Golden Musket ammo", ui =>
        {
            if (!Game.World.IsPlaying || !Game.Graphics.IsHudShown || Game.Items.Mods.Equipped != item)
                return;
            string label = $"{gun.Rounds}/{Capacity}";
            var size = ui.Measure(label, UiTextSize.Small);
            int unit = Math.Max(1, (int)Math.Round(size.Y / 6));
            int w = icon.Width * unit, h = icon.Height * unit;
            int x = 4 * unit, y = ui.Height - 4 * unit - (int)size.Y;
            ui.Fill(new Rectangle(x - unit, y - unit, w + (int)size.X + 4 * unit,
                (int)size.Y + 2 * unit), Color.Black * 0.7f);
            ui.Pixels(icon.Width, icon.Height, pixels, new Rectangle(x, y + ((int)size.Y - h) / 2, w, h));
            ui.Text(label, x + w + 2 * unit, y, Color.White, UiTextSize.Small);
        });
    }

    bool TrySpendRound()
    {
        int available = Rounds;
        if (available == 0)
        {
            int wallet = Game.Link.Rupees;
            available = Math.Min(Capacity, wallet / PricePerRound);
            if (available <= 0) return false;
            Game.Link.Rupees = wallet - available * PricePerRound;
        }
        Rounds = available - 1;
        return true;
    }

    internal void AddAmmo(int amount)
    {
        if (amount <= 0) return;
        Rounds = Math.Min(Capacity, Rounds + amount);
    }

    internal bool CanReceiveAmmo => Rounds < Capacity;

    static bool HasSilverArrows()
    {
        // FileField.Bow values are none, bow, bow + arrows, silver bow,
        // and silver bow + arrows. Both silver-arrow states count here.
        return Game.File[FileField.Bow] >= 3;
    }

    static int DamageFor(Sprite enemy)
    {
        if (!HasSilverArrows()) return Damage;

        // The standard silver-arrow damage used by the base game is 24.
        // The handgun becomes 50% stronger when silver arrows are owned.
        return 24 * 3 / 2;
    }

    void Fire(WeaponSwing swing)
    {
        if (!TrySpendRound()) return;
        if (!Game.Sound.PlayEffectFile(context, ShotSound, 0f))
            Game.Sound.PlayEffect(SoundEffect.ArrowShoot);
        var (x, y) = Grip(swing);
        var (dx, dy, angle) = swing.Facing switch
        {
            Facing.Up => (0, -1, -90),
            Facing.Down => (0, 1, 90),
            Facing.Left => (-1, 0, 180),
            _ => (1, 0, 0)
        };
        // The horizontal barrel is six source pixels above the grip at half scale.
        bullets.Add(new Bullet {
            X = x, Y = y - (dy == 0 ? 3 : 0), Dx = dx, Dy = dy, Floor = Game.Link.Floor,
            // Projectile scale is independent from the gun's 50% artwork scale.
            Style = new PictureStyle { Angle = angle, Scale = 1.0, InFront = true, Priority = 2 }
        });
    }

    void Tick()
    {
        if (!Game.World.IsPlaying) { bullets.Clear(); return; }
        if (Game.Actors.AreHeld) return;
        for (int i = bullets.Count - 1; i >= 0; --i)
        {
            var b = bullets[i];
            if (!Advance(b)) { bullets.RemoveAt(i); continue; }
            Game.Graphics.DrawWorld(projectile, 0, b.X - projectile.Width / 2.0,
                b.Y - projectile.Height / 2.0, b.Style);
        }
    }

    static bool Advance(Bullet b)
    {
        // Sweep from the grip through the muzzle too, so adjacent walls block shots.
        int steps = b.Travel == 0 ? BarrelLength : Speed;
        for (int step = 0; step < steps; step++)
        {
            b.X += b.Dx;
            b.Y += b.Dy;
            if (++b.Travel > Range + BarrelLength) return false;
            int x = (int)Math.Floor(b.X), y = (int)Math.Floor(b.Y);
            if (!Game.World.IsOnScreen(x, y, 1, 1) ||
                Game.World.Tiles.BehaviorAt(x, y, b.Floor) is null or TileBehavior.Solid)
                return false;
            foreach (var enemy in Game.Actors.Enemies)
            {
                if (enemy.Floor != b.Floor ||
                    !enemy.HitBox.Contains(x, y) || !enemy.IsFairTarget) continue;
                enemy.HurtBy(DamageFor(enemy), Game.Link, 0);
                Game.Sound.PlayEffect(SoundEffect.ArrowHit);
                return false;
            }
        }
        return true;
    }
}
