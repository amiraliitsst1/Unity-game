using UnityEngine;

namespace IranHighway.Traffic
{
    /// <summary>One pooled traffic vehicle. Plain class so the manager can loop it fast.</summary>
    public class TrafficCar
    {
        public GameObject Go;
        public Transform T;
        public TrafficModel Model;
        public int Variant;
        public int Lane;
        public int Direction = 1;      // +1 towards +Z, -1 oncoming
        public float SpeedMs;          // current speed
        public float DesiredSpeedMs;   // cruising speed
        public float TargetSpeedMs;
        public bool Passed;            // player has gone past it (for near miss scoring)
        public bool WasCounted;
        public bool Active;
        public float SpawnTime;

        public float Length => Model != null ? Model.Length : 4.5f;
        public float Width => Model != null ? Model.Width : 1.8f;
        public float Z => T != null ? T.position.z : 0f;
        public float X => T != null ? T.position.x : 0f;

        public void SetActive(bool active, Transform parent)
        {
            Active = active;
            if (Go == null) return;
            Go.SetActive(active);
            if (active) Go.transform.SetParent(parent, false);
        }
    }
}
