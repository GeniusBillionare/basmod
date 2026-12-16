// Compile-only placeholders. The game supplies the real Unity particle code.
namespace UnityEngine
{
    public enum ParticleSystemSimulationSpace { Local = 0, World = 1, Custom = 2 }
    public enum ParticleSystemShapeType { Sphere = 0, Circle = 10 }
    public class ParticleSystemRenderer : Renderer { }
    public class ParticleSystem : Component
    {
        public struct MinMaxCurve
        {
            public MinMaxCurve(float constant) { }
            public MinMaxCurve(float min, float max) { }
        }
        public struct MinMaxGradient
        {
            public MinMaxGradient(Color color) { }
            public MinMaxGradient(Gradient gradient) { }
        }
        public struct MainModule
        {
            public bool loop { get { return false; } set { } }
            public bool playOnAwake { get { return false; } set { } }
            public int maxParticles { get { return 0; } set { } }
            public ParticleSystemSimulationSpace simulationSpace { get { return 0; } set { } }
            public MinMaxCurve startLifetime { get { return new MinMaxCurve(); } set { } }
            public MinMaxCurve startSpeed { get { return new MinMaxCurve(); } set { } }
            public MinMaxCurve startSize { get { return new MinMaxCurve(); } set { } }
            public MinMaxGradient startColor { get { return new MinMaxGradient(); } set { } }
        }
        public struct EmissionModule
        {
            public bool enabled { get { return false; } set { } }
            public MinMaxCurve rateOverTime { get { return new MinMaxCurve(); } set { } }
        }
        public struct ShapeModule
        {
            public bool enabled { get { return false; } set { } }
            public ParticleSystemShapeType shapeType { get { return 0; } set { } }
            public float radius { get { return 0f; } set { } }
            public float radiusThickness { get { return 0f; } set { } }
            public float arc { get { return 0f; } set { } }
        }
        public struct VelocityOverLifetimeModule
        {
            public bool enabled { get { return false; } set { } }
            public ParticleSystemSimulationSpace space { get { return 0; } set { } }
            public MinMaxCurve x { get { return new MinMaxCurve(); } set { } }
            public MinMaxCurve y { get { return new MinMaxCurve(); } set { } }
            public MinMaxCurve z { get { return new MinMaxCurve(); } set { } }
            public MinMaxCurve orbitalX { get { return new MinMaxCurve(); } set { } }
            public MinMaxCurve orbitalY { get { return new MinMaxCurve(); } set { } }
            public MinMaxCurve orbitalZ { get { return new MinMaxCurve(); } set { } }
        }
        public struct NoiseModule
        {
            public bool enabled { get { return false; } set { } }
            public MinMaxCurve strength { get { return new MinMaxCurve(); } set { } }
            public float frequency { get { return 0f; } set { } }
        }
        public struct ColorOverLifetimeModule
        {
            public bool enabled { get { return false; } set { } }
            public MinMaxGradient color { get { return new MinMaxGradient(); } set { } }
        }
        public MainModule main { get { return new MainModule(); } }
        public EmissionModule emission { get { return new EmissionModule(); } }
        public ShapeModule shape { get { return new ShapeModule(); } }
        public VelocityOverLifetimeModule velocityOverLifetime { get { return new VelocityOverLifetimeModule(); } }
        public NoiseModule noise { get { return new NoiseModule(); } }
        public ColorOverLifetimeModule colorOverLifetime { get { return new ColorOverLifetimeModule(); } }
        public bool isPlaying { get { return false; } }
        public void Play() { }
        public void Stop() { }
        public void Emit(int count) { }
    }
}
