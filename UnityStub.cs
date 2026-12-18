// Compile-only placeholders. The game supplies the real Unity code.
namespace UnityEngine
{
    public class Object
    {
        public string name { get { return null; } set { } }
        public static void Destroy(Object obj) { }
        public static void DontDestroyOnLoad(Object target) { }
        public static bool operator ==(Object x, Object y) { return false; }
        public static bool operator !=(Object x, Object y) { return false; }
        public override bool Equals(object other) { return false; }
        public override int GetHashCode() { return 0; }
    }
    public class GameObject : Object
    {
        public GameObject(string name) { }
        public Component AddComponent(System.Type componentType) { return null; }
    }
    public class Component : Object
    {
        public GameObject gameObject { get { return null; } }
        public Transform transform { get { return null; } }
    }
    public class Transform : Component
    {
        public Vector3 position { get { return new Vector3(); } set { } }
    }
    public class Behaviour : Component { }
    public class MonoBehaviour : Behaviour { }
    public struct Vector3
    {
        public float x;
        public float y;
        public float z;
    }
    public class Time
    {
        public static float deltaTime { get { return 0f; } }
    }
    public class Application { public static string persistentDataPath { get { return ""; } } }
    public class Debug
    {
        public static void Log(object message) { }
    }
}
