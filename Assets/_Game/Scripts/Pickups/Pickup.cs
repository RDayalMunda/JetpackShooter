using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// A gun or some grenades to take. It floats on a spawner circle, or lies on the floor where
    /// physics let it fall. It disappears after a while.
    /// </summary>
    [RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
    public class Pickup : MonoBehaviour
    {
        const float LowestHeight = -30f;
        const float StillSpeed = 0.08f, StillSeconds = 0.5f;

        [Tooltip("Turns slowly while floating. The gun's model is put in here.")]
        [SerializeField] Transform display;
        [SerializeField] GameObject fragModel, flashModel, mineModel;
        [Tooltip("The shape that hits the floor.")]
        [SerializeField] BoxCollider shape;
        [SerializeField] Vector3 grenadeSize = new Vector3(0.55f, 0.24f, 0.24f);
        [SerializeField] float turnSpeed = 70f;
        [SerializeField] float floatHeight = 0.7f;

        SphereCollider area;
        Rigidbody body;
        PickupField field;
        Gun gun;
        GameObject gunModel;
        float secondsLeft, still;

        /// <summary>The same on every device.</summary>
        public ushort Id { get; set; }
        public bool IsGun => gun.Definition != null;
        public Gun Gun => gun;
        public GrenadeSet Grenades { get; private set; }
        /// <summary>The spawner circle that offers it, or null when someone dropped it.</summary>
        public SpawnerCircle Circle { get; private set; }
        public bool IsOnCircle => Circle != null;
        public bool IsFalling => !body.isKinematic;
        public Vector3 Velocity => IsFalling ? body.linearVelocity : Vector3.zero;
        public Vector3 Center => display.position;

        void Awake()
        {
            area = GetComponent<SphereCollider>();
            body = GetComponent<Rigidbody>();
        }

        /// <summary>Set one of the two: a gun, or some grenades.</summary>
        public void Show(PickupField owner, Gun newGun, GrenadeSet grenades, float seconds, SpawnerCircle circle)
        {
            field = owner;
            gun = newGun;
            ShowGrenades(grenades);
            secondsLeft = seconds;
            Circle = circle;

            if (gunModel != null) Destroy(gunModel);
            Vector3 size = grenadeSize;
            if (IsGun) gunModel = WeaponModel.Create(gun.Definition, display, out size);

            Vector3 center = circle != null ? Vector3.up * floatHeight : Vector3.zero;
            display.SetLocalPositionAndRotation(center, Quaternion.identity);
            area.center = center;
            shape.size = Vector3.Scale(size, display.localScale);
            SetFalling(false);
        }

        /// <summary>Lets it fly, tumble and come to rest.</summary>
        public void Throw(Vector3 velocity)
        {
            SetFalling(true);
            body.position = transform.position;
            body.rotation = transform.rotation;
            body.linearVelocity = velocity;
            body.angularVelocity = Tumble() * 6f;
        }

        /// <summary>Different for every item, but the same for one item on every device.</summary>
        Vector3 Tumble() => Quaternion.Euler(Id * 77f, Id * 131f, 0f) * Vector3.right;

        /// <summary>Lies down where the host says it came to rest.</summary>
        public void Settle(Vector3 position, Quaternion rotation)
        {
            SetFalling(false);
            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>Shows what the host says is left.</summary>
        public void SetContent(Gun left, GrenadeSet grenades)
        {
            gun = left;
            ShowGrenades(grenades);
        }

        void ShowGrenades(GrenadeSet grenades)
        {
            Grenades = grenades;
            fragModel.SetActive(grenades.Frags > 0);
            flashModel.SetActive(grenades.Flashes > 0);
            mineModel.SetActive(grenades.Mines > 0);
        }

        void SetFalling(bool falling)
        {
            still = 0f;
            body.isKinematic = !falling;
            shape.gameObject.SetActive(falling);
        }

        void Update()
        {
            if (IsOnCircle) display.Rotate(0f, turnSpeed * Time.deltaTime, 0f);
            else if (!body.isKinematic) RestWhenStill();

            if (!field.Decides) return;
            secondsLeft -= Time.deltaTime;
            if (secondsLeft <= 0f || transform.position.y < LowestHeight) field.Remove(this);
        }

        /// <summary>Costs nothing any more once it lies on the floor.</summary>
        void RestWhenStill()
        {
            bool moving = body.linearVelocity.sqrMagnitude > StillSpeed * StillSpeed || body.angularVelocity.sqrMagnitude > 0.05f;
            still = moving ? 0f : still + Time.deltaTime;
            if (still < StillSeconds) return;
            SetFalling(false);
            field.ReportSettled(this);
        }

        /// <summary>A gun of a kind this character does not have yet.</summary>
        public bool CanReplace(PlayerCombat user) => IsGun && user.SlotOf(gun.Definition) < 0;

        public string PromptFor(PlayerCombat user)
        {
            return $"Replace {user.CurrentWeapon.displayName} with {gun.Definition.displayName}";
        }

        /// <summary>Swaps this gun with the one in hand, which falls to the floor.</summary>
        public void Replace(PlayerCombat user)
        {
            Gun old = user.ReplaceCurrent(gun);
            PickupField owner = field;
            owner.Remove(this);
            Vector3 ahead = user.transform.forward;
            owner.Drop(old, default, user.transform.position + Vector3.up * 1.1f + ahead * 0.3f, ahead * 2.2f + Vector3.up, user.IsStartingWeapon(old.Definition));
        }

        /// <summary>Gives whatever can be taken without asking: bullets for the same gun, or grenades.</summary>
        public void Refill(PlayerCombat user)
        {
            if (IsGun)
            {
                int taken = user.AddAmmo(gun.Definition, gun.Total);
                int fromSpare = Mathf.Min(taken, gun.Spare);
                gun.Spare -= fromSpare;
                gun.Loaded -= taken - fromSpare;
                if (taken <= 0) return;
                // A circle's gun is used up by one refill. A dropped gun keeps its other bullets.
                if (IsOnCircle || gun.IsEmpty) field.Remove(this);
                else field.ReportChanged(this);
            }
            else
            {
                GrenadeSet taken = user.AddGrenades(Grenades);
                if (taken.Total == 0) return;
                ShowGrenades(Grenades - taken);
                if (Grenades.Total == 0) field.Remove(this);
                else field.ReportChanged(this);
            }
        }
    }
}
