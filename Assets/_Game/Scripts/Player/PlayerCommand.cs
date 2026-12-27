namespace JetpackShooter
{
    /// <summary>What happens by itself after the last bullet of a magazine.</summary>
    public enum EmptyMagazine { Nothing, Reload, SwitchGun }

    /// <summary>
    /// Everything a player asks for in one simulation tick. This is the only input the motor sees,
    /// so it can come from the keyboard, a bot, or the network.
    /// </summary>
    public struct PlayerCommand
    {
        public UnityEngine.Vector2 Move;
        public float Yaw;
        public float Pitch;
        public bool Jump;
        public bool Crouch;
        /// <summary>Dash in the direction of Move, or straight ahead without one.</summary>
        public bool Dash;
        /// <summary>Dash straight up.</summary>
        public bool DashUp;
        public bool Fire;
        /// <summary>Holding fire also repeats guns that normally fire once for each press.</summary>
        public bool RepeatFire;
        public EmptyMagazine WhenEmpty;
        /// <summary>A gun without any bullets left makes way for the other one.</summary>
        public bool SwitchWhenOut;
        public bool Reload;
        public bool ThrowGrenade;
        /// <summary>Choose the other kind of grenade, before throwing.</summary>
        public bool SwitchGrenade;
        /// <summary>The interact button was pressed.</summary>
        public bool Interact;
        /// <summary>The interact button is down, for actions that take time.</summary>
        public bool InteractHeld;
        public bool Aim;
        /// <summary>Weapon slot to switch to, counted from 1. Zero keeps the current weapon.</summary>
        public int SelectSlot;
        /// <summary>Switch to the other weapon, for controls with a single switch button.</summary>
        public bool SwapWeapon;
    }

    public interface IPlayerCommandSource
    {
        /// <summary>Called once per simulation tick.</summary>
        PlayerCommand NextCommand();
    }
}
