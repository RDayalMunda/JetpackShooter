using UnityEngine;
using UnityEngine.InputSystem;
using Gyroscope = UnityEngine.InputSystem.Gyroscope;

namespace JetpackShooter
{
    /// <summary>Turns the view as the device is turned. The sensor only runs while this is switched on.</summary>
    public class GyroscopeLook
    {
        const float ReadingsPerSecond = 60f;

        Gyroscope sensor;

        public void SwitchOn()
        {
            sensor = GameOptions.Gyroscope ? Gyroscope.current : null;
            if (sensor == null) return;
            InputSystem.EnableDevice(sensor);
            sensor.samplingFrequency = ReadingsPerSecond;
        }

        public void SwitchOff()
        {
            if (sensor != null && sensor.added) InputSystem.DisableDevice(sensor);
            sensor = null;
        }

        /// <summary>Degrees to the right and up since the last frame.</summary>
        public Vector2 Read(float seconds)
        {
            if (sensor == null || !sensor.added) return Vector2.zero;
            // Around the axes to the right of the screen and up along it, whichever way the device is held.
            Vector3 speed = sensor.angularVelocity.ReadValue();
            return new Vector2(-speed.y, speed.x) * (Mathf.Rad2Deg * seconds * GameOptions.GyroscopeLook);
        }
    }
}
