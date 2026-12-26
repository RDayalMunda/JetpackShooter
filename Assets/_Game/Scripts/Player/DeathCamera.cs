using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Steps back from the player's own body while they wait to respawn.</summary>
    public class DeathCamera : MonoBehaviour
    {
        [SerializeField] Fighter fighter;
        [SerializeField] Transform cameraPivot;
        [SerializeField] float distance = 3.5f;
        [SerializeField] float height = 1.8f;
        [SerializeField] float smoothSeconds = 0.25f;

        Vector3 offset, speed;

        void OnEnable() => fighter.Died += OnDied;
        void OnDisable() => fighter.Died -= OnDied;

        void OnDied(Fighter victim, Fighter killer)
        {
            Vector3 back = -cameraPivot.forward;
            back.y = 0f;
            offset = back.normalized * distance + Vector3.up * height;
            speed = Vector3.zero;
        }

        void LateUpdate()
        {
            if (fighter.IsInPlay || fighter.Body == null) return;

            // The body lies on the floor, so it looks from a little above it.
            Vector3 focus = fighter.Body.Center + Vector3.up * 0.4f;
            float room = Sight.SphereCast(focus, 0.25f, offset.normalized, offset.magnitude, fighter.transform, out RaycastHit hit)
                ? hit.distance : offset.magnitude;
            Vector3 position = Vector3.SmoothDamp(cameraPivot.position, focus + offset.normalized * room, ref speed, smoothSeconds);
            Quaternion look = Quaternion.LookRotation(focus - position);
            float turn = 1f - Mathf.Exp(-Time.deltaTime / smoothSeconds * 2f);
            cameraPivot.SetPositionAndRotation(position, Quaternion.Slerp(cameraPivot.rotation, look, turn));
        }
    }
}
