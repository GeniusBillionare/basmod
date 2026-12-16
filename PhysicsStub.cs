// Compile-only placeholders. The game supplies the real Unity physics code.
namespace UnityEngine
{
    public enum RigidbodyConstraints { None = 0, FreezeAll = 126 }
    public class Collider : Component
    {
        public Bounds bounds { get { return new Bounds(); } }
        public Vector3 ClosestPoint(Vector3 position) { return position; }
    }
    public class Rigidbody : Component
    {
        public bool isKinematic { get { return false; } set { } }
        public RigidbodyConstraints constraints { get { return 0; } set { } }
        public Vector3 velocity { get { return new Vector3(); } set { } }
        public Vector3 angularVelocity { get { return new Vector3(); } set { } }
        public int solverIterations { get { return 0; } set { } }
        public int solverVelocityIterations { get { return 0; } set { } }
    }
    public class Joint : Component
    {
        public Rigidbody connectedBody { get { return null; } set { } }
        public Vector3 anchor { get { return new Vector3(); } set { } }
        public Vector3 connectedAnchor { get { return new Vector3(); } set { } }
        public bool autoConfigureConnectedAnchor { get { return false; } set { } }
        public float breakForce { get { return 0f; } set { } }
        public float breakTorque { get { return 0f; } set { } }
    }
    public class FixedJoint : Joint { }
    public enum JointProjectionMode { None = 0, PositionAndRotation = 1 }
    public enum ConfigurableJointMotion { Locked = 0, Limited = 1, Free = 2 }
    public class ConfigurableJoint : Joint
    {
        public ConfigurableJointMotion xMotion { get { return 0; } set { } }
        public ConfigurableJointMotion yMotion { get { return 0; } set { } }
        public ConfigurableJointMotion zMotion { get { return 0; } set { } }
        public ConfigurableJointMotion angularXMotion { get { return 0; } set { } }
        public ConfigurableJointMotion angularYMotion { get { return 0; } set { } }
        public ConfigurableJointMotion angularZMotion { get { return 0; } set { } }
        public JointProjectionMode projectionMode { get { return 0; } set { } }
        public float projectionDistance { get { return 0f; } set { } }
        public float projectionAngle { get { return 0f; } set { } }
    }
    public struct ContactPoint
    {
        public Vector3 point { get { return new Vector3(); } }
    }
    public class Collision
    {
        public Rigidbody rigidbody { get { return null; } }
        public int contactCount { get { return 0; } }
        public ContactPoint GetContact(int index) { return new ContactPoint(); }
    }
}
