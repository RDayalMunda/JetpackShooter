using System;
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
        [SerializeField] GameObject grenadeModel;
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

        /// <summary>Raised once, when it has been taken or its time is over.</summary>
        public event Action Removed;

        public bool IsGun => gun.Definition != null;
        public Gun Gun => gun;
        public int Grenades { get; private set; }
        /// <summary>Offered by a spawner circle, not dropped by someone.</summary>
        public bool IsOnCircle { get; private set; }
        public Vector3 Center => display.position;

        void Awake()
        {
            area = GetComponent<SphereCollider>();
            body = GetComponent<Rigidbody>();
        }

        /// <summary>Set one of the two: a gun, or a number of grenades.</summary>
        public void Show(PickupField owner, Gun newGun, int grenades, float seconds, bool floating)
        {
            field = owner;
            gun = newGun;
            Grenades = grenades;
            secondsLeft = seconds;
            IsOnCircle = floating;

            if (gunModel != null) Destroy(gunModel);
            grenadeModel.SetActive(!IsGun);
            Vector3 size = grenadeSize;
            if (IsGun) gunModel = WeaponModel.Create(gun.Definition, display, out size);

            Vector3 center = floating ? Vector3.up * floatHeight : Vector3.zero;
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
            body.angularVelocity = UnityEngine.Random.insideUnitSphere * 6f;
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

            secondsLeft -= Time.deltaTime;
            if (secondsLeft <= 0f || transform.position.y < LowestHeight) field.Remove(this);
        }

        /// <summary>Costs nothing any more once it lies on the floor.</summary>
        void RestWhenStill()
        {
            bool moving = body.linearVelocity.sqrMagnitude > StillSpeed * StillSpeed || body.angularVelocity.sqrMagnitude > 0.05f;
            still = moving ? 0f : still + Time.deltaTime;
            if (still >= StillSeconds) SetFalling(false);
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
            owner.Drop(old, 0, user.transform.position + Vector3.up * 1.1f + ahead * 0.3f, ahead * 2.2f + Vector3.up, user.IsStartingWeapon(old.Definition));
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
                // A circle's gun is used up by one refill. A dropped gun keeps its other bullets.
                if (taken > 0 && (IsOnCircle || gun.IsEmpty)) field.Remove(this);
            }
            else
            {
                Grenades -= user.AddGrenades(Grenades);
                if (Grenades <= 0) field.Remove(this);
            }
        }

        /// <summary>Called by the field after taking this off its list.</summary>
        public void NotifyRemoved()
        {
            Action listeners = Removed;
            Removed = null; // the pool uses this object again for something else
            listeners?.Invoke();
        }
    }
}
