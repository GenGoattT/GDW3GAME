using Project.Combat;

namespace Project.Scoring
{
    // the different style moves you can get points for
    public enum Deed
    {
        None = 0,
        PistolKill = 1,
        ShardKill = 2,
        ZipKill = 3,
        ShotgunKill = 4,
        StakeKill = 5,
        WallSnap = 6,
        SkullSnap = 7,
        Constrict = 8,
        TripwireKill = 9,
        Colossus = 20,
        Airborne = 30,
        Sliding = 31,
        Dashing = 32,
        LongRange = 33,
        PointBlank = 34,
        QuickSwap = 35,
        LastStand = 36,
        MultiKill = 37,
        ArenaCleared = 50
    }

    public static class Deeds
    {
        // turn the weapon that did the hit into a deed
        public static Deed FromSource(HitSource source)
        {
            switch (source)
            {
                case HitSource.Pistol: return Deed.PistolKill;
                case HitSource.ShardThrow: return Deed.ShardKill;
                case HitSource.ShardZip: return Deed.ZipKill;
                case HitSource.Shotgun: return Deed.ShotgunKill;
                case HitSource.Stake: return Deed.StakeKill;
                case HitSource.SnapWall: return Deed.WallSnap;
                case HitSource.SnapCollide: return Deed.SkullSnap;
                case HitSource.Constrict: return Deed.Constrict;
                case HitSource.Tripwire: return Deed.TripwireKill;
                default: return Deed.None;
            }
        }
    }

    // info sent to the HUD when a deed happens
    public struct DeedReport
    {
        public readonly string Title;
        public readonly string Detail;
        public readonly int Renown;
        public readonly bool IsMajor;
        public readonly bool IsRepeat;

        public DeedReport(string title, string detail, int renown, bool isMajor, bool isRepeat)
        {
            Title = title;
            Detail = detail;
            Renown = renown;
            IsMajor = isMajor;
            IsRepeat = isRepeat;
        }
    }
}
