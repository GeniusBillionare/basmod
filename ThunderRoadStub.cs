// Compile-only placeholders. The game supplies the real ThunderRoad code.
namespace ThunderRoad
{
    public class SpellCaster { }
    public class SpellCastCharge
    {
        public SpellCaster spellCaster;
        public virtual void Load(SpellCaster spellCaster) { }
        public virtual void Unload() { }
        public virtual void Fire(bool active) { }
    }
}
