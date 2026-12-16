// Compile-only placeholders. The game supplies the real Unity code.
namespace UnityEngine
{
    public class Object
    {
        public static void Destroy(Object obj) { }
        public static void DontDestroyOnLoad(Object target) { }
        public static Object[] FindObjectsOfType(System.Type type) { return null; }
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
        public Component[] GetComponents(System.Type type) { return null; }
        public void SetActive(bool value) { }
        public static GameObject CreatePrimitive(PrimitiveType type) { return null; }
        public bool activeInHierarchy { get { return false; } }
        public Transform transform { get { return null; } }
    }
    public class Component : Object
    {
        public GameObject gameObject { get { return null; } }
        public Transform transform { get { return null; } }
        public Component GetComponentInParent(System.Type t) { return null; }
        public Component[] GetComponentsInChildren(System.Type t) { return null; }
    }
    public enum PrimitiveType { Sphere = 0, Capsule = 1, Cylinder = 2, Cube = 3, Plane = 4, Quad = 5 }
    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion operator *(Quaternion a, Quaternion b) { return a; }
        public static Quaternion Inverse(Quaternion rotation) { return rotation; }
        public static Quaternion LookRotation(Vector3 forward) { return new Quaternion(); }
    }
    public class Application { public static string persistentDataPath { get { return ""; } } }
    public class Texture : Object { }
    public class Texture2D : Texture
    {
        public Texture2D(int width, int height) { }
        public void SetPixel(int x, int y, Color color) { }
        public void Apply() { }
    }
    public class Camera : Behaviour
    {
        public static Camera main { get { return null; } }
    }
    public class Transform : Component
    {
        public Vector3 position { get { return new Vector3(); } set { } }
        public Vector3 forward { get { return new Vector3(); } set { } }
        public Quaternion rotation { get { return new Quaternion(); } set { } }
        public Vector3 localScale { get { return new Vector3(); } set { } }
        public Vector3 InverseTransformPoint(Vector3 position) { return position; }
        public Vector3 TransformPoint(Vector3 position) { return position; }
    }
    public struct Bounds
    {
        public Vector3 center { get { return new Vector3(); } }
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
    public struct GradientColorKey { public GradientColorKey(Color col, float time) { } }
    public struct GradientAlphaKey { public GradientAlphaKey(float alpha, float time) { } }
    public class Gradient { public void SetKeys(GradientColorKey[] colorKeys, GradientAlphaKey[] alphaKeys) { } }
    public class Shader : Object
    {
        public static Shader Find(string name) { return null; }
    }
    public class Material : Object
    {
        public Material(Shader shader) { }
        public Color color { get { return new Color(); } set { } }
        public Texture mainTexture { get { return null; } set { } }
    }
    public class Renderer : Component
    {
        public Material material { get { return null; } set { } }
        public Material sharedMaterial { get { return null; } set { } }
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
        public static float deltaTime { get { return 0f; } }
    }
    public class Debug
    {
        public static void Log(object message) { }
    }
}
