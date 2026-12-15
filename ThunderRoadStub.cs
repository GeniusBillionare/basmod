// Compile-only placeholders. The game supplies the real ThunderRoad code.
namespace ThunderRoad
{
    public class ThunderScript { }
    public class ModOption : System.Attribute
    {
        public ModOption(string name, string tooltip, string valueSourceName) { }
        public int defaultValueIndex { get; set; }
    }
    public class ModOptionBool { public ModOptionBool(string name, bool value) { } }
    public class ModOptionInt { public ModOptionInt(string name, int value) { } }
    public class ModOptionFloat { public ModOptionFloat(string name, float value) { } }
    public class SpellCaster { }
    public class SpellCastCharge
    {
        public SpellCaster spellCaster;
        public virtual void Load(SpellCaster spellCaster) { }
        public virtual void Unload() { }
        public virtual void Fire(bool active) { }
    }
}
