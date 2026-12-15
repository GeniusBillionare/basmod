// Compile-only placeholders. The game supplies the real Unity code.
namespace UnityEngine
{
    public class Object
    {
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
        public Component GetComponent(System.Type type) { return null; }
        public void SetActive(bool value) { }
        public bool activeInHierarchy { get { return false; } }
    }
    public class Component : Object
    {
        public GameObject gameObject { get { return null; } }
        public Transform transform { get { return null; } }
        public Component GetComponentInParent(System.Type t) { return null; }
    }
    public class Transform : Component
    {
        public Vector3 position { get { return new Vector3(); } set { } }
        public Vector3 forward { get { return new Vector3(); } set { } }
        public Vector3 InverseTransformPoint(Vector3 position) { return position; }
    }
    public class Behaviour : Component { }
    public class MonoBehaviour : Behaviour { }
    public struct Vector3
    {
        public float x;
        public float y;
        public float z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
    }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
    }
    public class Shader : Object
    {
        public static Shader Find(string name) { return null; }
    }
    public class Material : Object
    {
        public Material(Shader shader) { }
        public Color color { get { return new Color(); } set { } }
    }
    public class Renderer : Component
    {
        public Material material { get { return null; } set { } }
    }
    public class LineRenderer : Renderer
    {
        public int numCapVertices { get { return 0; } set { } }
        public int positionCount { get { return 0; } set { } }
        public bool loop { get { return false; } set { } }
        public float startWidth { get { return 0f; } set { } }
        public float endWidth { get { return 0f; } set { } }
        public void SetPosition(int index, Vector3 position) { }
    }
    public class Time
    {
        public static float time { get { return 0f; } }
    }
    public class Debug
    {
        public static void Log(object message) { }
    }
}
