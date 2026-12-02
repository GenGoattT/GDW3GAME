// weapons with their own left click implement this
public interface IWeaponPrimaryFire
{
    float PrimaryCooldown { get; }
    void FirePrimary();
}

// weapons with their own right click implement this
public interface IWeaponAltFire
{
    void TryAltFire();

    // 0 right after using it, 1 when its ready again
    float AltReady01 { get; }
}
