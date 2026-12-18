// Compile-only placeholders. The game supplies the real ThunderRoad code.
namespace ThunderRoad
{
    public class ThunderScript
    {
        public virtual void ScriptEnable() { }
        public virtual void ScriptDisable() { }
    }
    public class ModOption : System.Attribute
    {
        public ModOption(string name, string tooltip, string valueSourceName) { }
        public int defaultValueIndex { get; set; }
    }
    public class ModOptionBool { public ModOptionBool(string name, bool value) { } }
    public class ModOptionFloat { public ModOptionFloat(string name, float value) { } }
}
