using System;
using System.Collections.Generic;
using System.Reflection;
using ThunderRoad;
using UnityEngine;
using Object = UnityEngine.Object;

// Super Glue for Blade & Sorcery Nomad 1.0
// Inspired by Dodeadam's Super Glue (U12), recreated with his permission. All code here is original.
namespace SuperGlueNomad
{
    public class GlueSettings : ThunderScript
    {
        public static ModOptionInt[] orbValues = { new ModOptionInt("30", 30), new ModOptionInt("50", 50), new ModOptionInt("70 (Default)", 70), new ModOptionInt("100", 100), new ModOptionInt("150", 150) };
        public static ModOptionFloat[] speedValues = { new ModOptionFloat("0.5x", 0.5f), new ModOptionFloat("1x", 1f), new ModOptionFloat("1.5x (Default)", 1.5f), new ModOptionFloat("2x", 2f), new ModOptionFloat("3x", 3f) };
        public static ModOptionFloat[] sizeValues = { new ModOptionFloat("0.5x", 0.5f), new ModOptionFloat("0.75x", 0.75f), new ModOptionFloat("1x (Default)", 1f), new ModOptionFloat("1.5x", 1.5f), new ModOptionFloat("2x", 2f) };
        public static ModOptionInt[] burstValues = { new ModOptionInt("Off", 0), new ModOptionInt("9", 9), new ModOptionInt("18 (Default)", 18), new ModOptionInt("30", 30) };
        public static ModOptionFloat[] lifetimeValues = { new ModOptionFloat("Permanent", 0f), new ModOptionFloat("1 minute", 60f), new ModOptionFloat("5 minutes", 300f), new ModOptionFloat("10 minutes", 600f), new ModOptionFloat("15 minutes", 900f), new ModOptionFloat("30 minutes", 1800f), new ModOptionFloat("1 hour", 3600f), new ModOptionFloat("2 hours", 7200f) };
        public static ModOptionBool[] onOffValues = { new ModOptionBool("Off", false), new ModOptionBool("On", true) };
        public static ModOptionFloat[] heightValues = { new ModOptionFloat("At hand", 0.02f), new ModOptionFloat("Close", 0.035f), new ModOptionFloat("Default", 0.05f), new ModOptionFloat("Further", 0.07f), new ModOptionFloat("Far", 0.09f), new ModOptionFloat("Farthest", 0.12f) };
        public static ModOptionFloat[] gapValues = { new ModOptionFloat("Tight", 0.032f), new ModOptionFloat("Close", 0.04f), new ModOptionFloat("Default", 0.05f), new ModOptionFloat("Wide", 0.06f), new ModOptionFloat("Wider", 0.075f) };
        public static ModOptionBool[] flipValues = { new ModOptionBool("Normal", false), new ModOptionBool("Flipped", true) };

        [ModOption("Wrist Orbs", "How many orbs circle your wrist.", "orbValues", defaultValueIndex = 2)]
        public static int orbs = 70;
        [ModOption("Orb Speed", "How fast the orbs spin.", "speedValues", defaultValueIndex = 2)]
        public static float speed = 1.5f;
        [ModOption("Orb Size", "Size of the orbs.", "sizeValues", defaultValueIndex = 2)]
        public static float size = 1f;
        [ModOption("Ring Gap", "Space between the orb ring and your wrist.", "gapValues", defaultValueIndex = 2)]
        public static float gap = 0.05f;
        [ModOption("Orb Height", "How far up the wrist the orbs sit.", "heightValues", defaultValueIndex = 2)]
        public static float height = 0.05f;
        [ModOption("Spin Direction", "Flip which way the ring spins.", "flipValues")]
        public static bool flip = false;
        [ModOption("Glue Burst", "Droplets that spray out when glue lands.", "burstValues", defaultValueIndex = 2)]
        public static int burst = 18;
        [ModOption("Glue Lifetime", "How long glue lasts before it dissolves.", "lifetimeValues", defaultValueIndex = 0)]
        public static float lifetime = 0f;
        [ModOption("Glued Items Never Despawn", "Stops the game from despawning anything that is glued.", "onOffValues", defaultValueIndex = 1)]
        public static bool noDespawn = true;
        [ModOption("Glue Live NPCs", "Makes an NPC go limp while it is glued to the map or to another body, so the glue can hold.", "onOffValues", defaultValueIndex = 1)]
        public static bool liveNpc = true;
    }

    public static class Cfg
    {
        public static int Orbs { get { try { return Math.Max(0, Math.Min(150, GlueSettings.orbs)); } catch { return 70; } } }
        public static float Speed { get { try { return GlueSettings.speed; } catch { return 1.5f; } } }
        public static float Size { get { try { return GlueSettings.size; } catch { return 1f; } } }
        public static float RingGap { get { try { return GlueSettings.gap; } catch { return 0.05f; } } }
        public static float RingHeight { get { try { return GlueSettings.height; } catch { return 0.05f; } } }
        public static bool Flip { get { try { return GlueSettings.flip; } catch { return false; } } }
        public static int Burst { get { try { return Math.Max(0, GlueSettings.burst); } catch { return 18; } } }
        public static float Lifetime { get { try { return GlueSettings.lifetime; } catch { return 0f; } } }
        public static bool NoDespawn { get { try { return GlueSettings.noDespawn; } catch { return true; } } }
        public static bool LiveNpc { get { try { return GlueSettings.liveNpc; } catch { return true; } } }
    }

    public class SpellSuperGlue : SpellCastCharge
    {
        public static readonly bool[] equipped = new bool[2];
        private int slot = -1;

        public override void Load(SpellCaster caster)
        {
            base.Load(caster);
            object hand = GlueManager.Read(spellCaster, "ragdollHand");
            object side = GlueManager.Read(hand, "side");
            if (side == null) return;
            slot = side.ToString() == "Left" ? 0 : 1;
            equipped[slot] = true;
            GlueManager.Ensure();
        }

        public override void Unload()
        {
            if (slot >= 0) equipped[slot] = false;
            slot = -1;
            base.Unload();
        }

        // The trigger is read by GlueManager, so the spell itself never charges or casts
        public override void Fire(bool active) { }
    }

    public class Bond
    {
        public ConfigurableJoint joint;
        public Rigidbody a;
        public Rigidbody b;
        public bool world;          // glued to the map, so there is no second body
        public bool ball;           // weak glue: position locked, rotation free
        public float born;
        public bool watchA, watchB; // false for NPC limbs, which are left to the game's own physics
        public bool kinA, kinB;
        public bool downA, downB;   // this glue made the NPC go limp
        public int itA, vitA, itB, vitB;
        public Vector3 anchor;
        public Vector3 connectedAnchor;
        public Vector3 worldPos;
        public Quaternion worldRot;
        public Vector3 relPos;
        public Quaternion relRot;
    }

    public class HandState
    {
        public bool wasPressed;
        public bool startedEmpty;
        public float pressedAt;
        public int mode;            // each hand keeps its own glue mode
        public float dir = 1f;
        public GameObject psObj;
        public ParticleSystem ps;
    }

    public class GlueManager : MonoBehaviour
    {
        public const int Strong = 0;
        public const int Weak = 1;
        public const int Unglue = 2;

        private static GameObject host;
        private static Material ringMaterial;

        private readonly List<Bond> bonds = new List<Bond>();
        private readonly HandState[] hands = { new HandState(), new HandState() };
        private readonly HashSet<Rigidbody> heldNow = new HashSet<Rigidbody>();

        private Type playerType, creatureType, controlType, itemType, breakableType;
        private float nextProtect;
        private Type guardType;
        private readonly List<FieldInfo> guardFlags = new List<FieldInfo>();
        private FieldInfo guardTouch;
        private ParticleSystem burstFx;
        private bool burstFailed, ringFailed, logged;

        public static void Ensure()
        {
            if (host != null) return;
            host = new GameObject("SuperGlueHost");
            Object.DontDestroyOnLoad(host);
            host.AddComponent(typeof(GlueManager));
        }

        // ---------------------------------------------------------------- frame loop

        private void Update()
        {
            try
            {
                try { Clean(); }
                catch (Exception e) { Debug.Log("[SuperGlue] clean " + e.Message); Purge(); }
                Protect();

                if (playerType == null) playerType = FindType("ThunderRoad.Player");
                if (controlType == null) controlType = FindType("ThunderRoad.PlayerControl");
                if (playerType == null || controlType == null) return;

                object player = Member(playerType, null, "local");
                object creature = player == null ? null : Read(player, "creature");
                if (creature == null) return;

                heldNow.Clear();
                hands[0].dir = Cfg.Flip ? 1f : -1f;
                hands[1].dir = Cfg.Flip ? -1f : 1f;
                UpdateHand(Read(creature, "handLeft") as Component, hands[0], SpellSuperGlue.equipped[0]);
                UpdateHand(Read(creature, "handRight") as Component, hands[1], SpellSuperGlue.equipped[1]);
            }
            catch (Exception e)
            {
                if (!logged) Debug.Log("[SuperGlue] " + e);
                logged = true;
            }
        }

        private void UpdateHand(Component hand, HandState state, bool hasSpell)
        {
            if (hand != null)
            {
                Component held = Read(hand, "grabbedHandle") as Component;
                Rigidbody heldBody = held == null ? null : held.GetComponentInParent(typeof(Rigidbody)) as Rigidbody;
                if (heldBody != null) heldNow.Add(heldBody);
            }

            if (hand == null || !hasSpell)
            {
                state.wasPressed = false;
                state.startedEmpty = false;
                if (state.ps != null && state.ps.isPlaying) state.ps.Stop();
                return;
            }

            DrawRing(hand, state);

            bool pressed = IsTriggerPressed(hand);
            Component handle = Read(hand, "grabbedHandle") as Component;
            bool empty = handle == null;

            // Telekinesis uses the trigger too, so never glue or change mode while it is in use
            if (Telekinesis(hand))
            {
                state.wasPressed = pressed;
                return;
            }

            if (pressed && !state.wasPressed)
            {
                state.startedEmpty = empty;
                state.pressedAt = Time.time;
            }

            // A quick tap with an empty hand changes this hand's mode
            if (!pressed && state.wasPressed && state.startedEmpty && empty && Time.time - state.pressedAt < 0.3f)
                state.mode = (state.mode + 1) % 3;

            state.wasPressed = pressed;
            if (!pressed || empty) return;

            // Works for items and for NPC body parts
            Rigidbody body = handle.GetComponentInParent(typeof(Rigidbody)) as Rigidbody;
            if (body == null) return;

            if (state.mode == Unglue)
            {
                Release(body);
                return;
            }

            TrySelfGlue(body, state.mode);

            GlueContact contact = body.gameObject.GetComponent(typeof(GlueContact)) as GlueContact;
            if (contact == null) contact = body.gameObject.AddComponent(typeof(GlueContact)) as GlueContact;
            contact.manager = this;
            contact.body = body;
            contact.mode = state.mode;
            contact.armedUntil = Time.time + 0.15f;
        }

        // ---------------------------------------------------------------- gluing

        public void Glue(Rigidbody body, Rigidbody other, Vector3 point, int mode)
        {
            if (mode == Unglue || body == null || body == other) return;
            if (IsTk(body) || (other != null && IsTk(other))) return;
            if (other != null && playerType != null && other.GetComponentInParent(playerType) != null) return;

            foreach (Bond bond in bonds)
                if ((bond.a == body && bond.b == other) || (bond.a == other && bond.b == body)) return;

            Bond made = new Bond();
            made.a = body;
            made.b = other;
            made.world = other == null;
            made.ball = mode == Weak;
            made.born = Time.time;
            made.anchor = body.transform.InverseTransformPoint(point);
            made.connectedAnchor = other == null ? point : other.transform.InverseTransformPoint(point);
            made.worldPos = body.transform.position;
            made.worldRot = body.transform.rotation;
            if (other != null)
            {
                made.relPos = other.transform.InverseTransformPoint(body.transform.position);
                made.relRot = Quaternion.Inverse(other.transform.rotation) * body.transform.rotation;
            }
            made.watchA = !InCreature(body);
            made.kinA = body.isKinematic;
            made.watchB = other != null && !InCreature(other);
            made.kinB = other != null && other.isKinematic;

            // An NPC only goes limp when glued to the map or another body, never when an item is glued onto it
            if (Cfg.LiveNpc)
            {
                bool partnerIsBody = other == null || InCreature(other);
                if (partnerIsBody && !made.watchA) made.downA = SetRagdoll(body, "Inert", "Destabilized");
                if (other != null && !made.watchA && !made.watchB) made.downB = SetRagdoll(other, "Inert", "Destabilized");
            }

            Attach(made);
            bonds.Add(made);
            Guard(body, true);
            Guard(other, true);
            Burst(point, mode);
        }

        private static void Attach(Bond bond)
        {
            ConfigurableJoint joint = bond.a.gameObject.AddComponent(typeof(ConfigurableJoint)) as ConfigurableJoint;
            joint.autoConfigureConnectedAnchor = false;
            joint.connectedBody = bond.b;
            joint.anchor = bond.anchor;
            joint.connectedAnchor = bond.connectedAnchor;
            joint.xMotion = ConfigurableJointMotion.Locked;
            joint.yMotion = ConfigurableJointMotion.Locked;
            joint.zMotion = ConfigurableJointMotion.Locked;
            if (!bond.ball)
            {
                joint.angularXMotion = ConfigurableJointMotion.Locked;
                joint.angularYMotion = ConfigurableJointMotion.Locked;
                joint.angularZMotion = ConfigurableJointMotion.Locked;
            }
            joint.breakForce = float.PositiveInfinity;
            joint.breakTorque = float.PositiveInfinity;
            joint.projectionMode = JointProjectionMode.PositionAndRotation;
            joint.projectionDistance = 0.004f;
            joint.projectionAngle = 0.4f;

            // Extra solver work keeps glue rigid; the original values are restored when the glue ends
            if (bond.watchA && bond.itA == 0)
            {
                bond.itA = bond.a.solverIterations;
                bond.vitA = bond.a.solverVelocityIterations;
                bond.a.solverIterations = 68;
                bond.a.solverVelocityIterations = 17;
            }
            if (bond.b != null && bond.watchB && bond.itB == 0)
            {
                bond.itB = bond.b.solverIterations;
                bond.vitB = bond.b.solverVelocityIterations;
                bond.b.solverIterations = 68;
                bond.b.solverVelocityIterations = 17;
            }
            bond.joint = joint;
        }

        private void Release(Rigidbody body)
        {
            for (int i = bonds.Count - 1; i >= 0; i--)
            {
                if (bonds[i].a != body && bonds[i].b != body) continue;
                Drop(i);
            }
        }

        private void Drop(int index)
        {
            Bond bond = bonds[index];
            bonds.RemoveAt(index);
            if (bond.joint != null) Object.Destroy(bond.joint);
            Relax(bond.a, bond.itA, bond.vitA);
            Relax(bond.b, bond.itB, bond.vitB);
            Guard(bond.a, false);
            Guard(bond.b, false);
            if (bond.downA) Revive(bond.a);
            if (bond.downB) Revive(bond.b);
        }

        private bool InUse(Rigidbody body)
        {
            foreach (Bond b in bonds)
                if (b.a == body || b.b == body) return true;
            return false;
        }

        private void Relax(Rigidbody body, int iterations, int velocityIterations)
        {
            if (body == null || iterations == 0 || InUse(body)) return;
            body.solverIterations = iterations;
            body.solverVelocityIterations = velocityIterations;
        }

        // Drops bonds whose objects despawned or broke, and remakes any joint something else removed
        private void Clean()
        {
            for (int i = bonds.Count - 1; i >= 0; i--)
            {
                Bond bond = bonds[i];
                bool alive = bond.a != null && bond.a.gameObject.activeInHierarchy
                    && (bond.world || (bond.b != null && bond.b.gameObject.activeInHierarchy));
                if (alive && Broken(bond)) alive = false;
                if (alive && Cfg.Lifetime > 0f && Time.time - bond.born > Cfg.Lifetime) alive = false;
                if (alive)
                {
                    if (bond.joint == null) Attach(bond);
                    Enforce(bond);
                    continue;
                }
                DespawnBroken(bond.a);
                DespawnBroken(bond.b);
                Drop(i);
            }
        }

        // Last resort if cleanup throws: drop only bonds whose objects no longer exist
        private void Purge()
        {
            for (int i = bonds.Count - 1; i >= 0; i--)
            {
                Bond bond = bonds[i];
                if (bond.a != null && (bond.world || bond.b != null)) continue;
                if (bond.joint != null) Object.Destroy(bond.joint);
                bonds.RemoveAt(i);
            }
        }

        // Stiff glue cannot separate: if anything pushes it out of place, it is put straight back
        private void Enforce(Bond bond)
        {
            if (bond.ball) return;
            if (!bond.watchA || (bond.b != null && !bond.watchB)) return; // NPC limbs spasm if snapped
            bool held = heldNow.Contains(bond.a) || (bond.b != null && heldNow.Contains(bond.b));
            if (held) return;

            Vector3 pos;
            Quaternion rot;
            if (bond.world)
            {
                pos = bond.worldPos;
                rot = bond.worldRot;
            }
            else
            {
                pos = bond.b.transform.TransformPoint(bond.relPos);
                rot = bond.b.transform.rotation * bond.relRot;
            }
            Vector3 p = bond.a.transform.position;
            float dx = p.x - pos.x, dy = p.y - pos.y, dz = p.z - pos.z;
            if (dx * dx + dy * dy + dz * dz > 0.0016f)
            {
                bond.a.transform.position = pos;
                bond.a.transform.rotation = rot;
                bond.a.velocity = new Vector3(0f, 0f, 0f);
                bond.a.angularVelocity = new Vector3(0f, 0f, 0f);
            }
        }

        // ---------------------------------------------------------------- NPCs

        // Limbs of one NPC rarely touch each other, so glue them by closeness instead
        private void TrySelfGlue(Rigidbody body, int mode)
        {
            if (!InCreature(body) || IsPlayerBody(body)) return;
            Component owner = body.GetComponentInParent(creatureType);
            if (owner == null) return;

            Collider[] mine = CollidersOf(body);
            foreach (Component c in owner.GetComponentsInChildren(typeof(Rigidbody)))
            {
                Rigidbody other = c as Rigidbody;
                if (other == null || other == body || Linked(body, other)) continue;
                Vector3 mid = new Vector3(0f, 0f, 0f);
                float best = 1000f;
                foreach (Collider a in mine)
                    foreach (Collider b in CollidersOf(other))
                    {
                        Vector3 pa = a.ClosestPoint(b.bounds.center);
                        Vector3 pb = b.ClosestPoint(pa);
                        float dx = pa.x - pb.x, dy = pa.y - pb.y, dz = pa.z - pb.z;
                        float d2 = dx * dx + dy * dy + dz * dz;
                        if (d2 < best) { best = d2; mid = new Vector3((pa.x + pb.x) * 0.5f, (pa.y + pb.y) * 0.5f, (pa.z + pb.z) * 0.5f); }
                    }
                if (best < 0.0016f) Glue(body, other, mid, mode);
            }
        }

        private static Collider[] CollidersOf(Rigidbody body)
        {
            List<Collider> list = new List<Collider>();
            foreach (Component c in body.GetComponentsInChildren(typeof(Collider)))
            {
                Collider col = c as Collider;
                if (col != null && col.GetComponentInParent(typeof(Rigidbody)) == body) list.Add(col);
            }
            return list.ToArray();
        }

        // Ragdoll neighbours (hand and forearm) are already joined, so they do not count
        private static bool Linked(Rigidbody a, Rigidbody b)
        {
            foreach (Component c in a.gameObject.GetComponents(typeof(Joint)))
                if (((Joint)c).connectedBody == b) return true;
            foreach (Component c in b.gameObject.GetComponents(typeof(Joint)))
                if (((Joint)c).connectedBody == a) return true;
            return false;
        }

        private bool InCreature(Rigidbody body)
        {
            if (creatureType == null) creatureType = FindType("ThunderRoad.Creature");
            return body != null && creatureType != null && body.GetComponentInParent(creatureType) != null;
        }

        private bool IsPlayerBody(Rigidbody body)
        {
            return playerType != null && body.GetComponentInParent(playerType) != null;
        }

        // Switches an NPC's ragdoll state; tries each state name until one exists
        private bool SetRagdoll(Rigidbody body, string first, string second)
        {
            try
            {
                if (!InCreature(body) || IsPlayerBody(body)) return false;
                Component creature = body.GetComponentInParent(creatureType);
                object killed = Read(creature, "isKilled");
                if (killed is bool && (bool)killed) return false;
                object ragdoll = Read(creature, "ragdoll");
                if (ragdoll == null) return false;
                foreach (MethodInfo m in ragdoll.GetType().GetMethods())
                {
                    if (m.Name != "SetState") continue;
                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length == 0 || !ps[0].ParameterType.IsEnum) continue;
                    string name = Enum.IsDefined(ps[0].ParameterType, first) ? first : second;
                    if (!Enum.IsDefined(ps[0].ParameterType, name)) return false;
                    object[] args = new object[ps.Length];
                    args[0] = Enum.Parse(ps[0].ParameterType, name);
                    for (int i = 1; i < ps.Length; i++)
                        args[i] = ps[i].IsOptional ? Type.Missing : (ps[i].ParameterType.IsValueType ? Activator.CreateInstance(ps[i].ParameterType) : null);
                    m.Invoke(ragdoll, args);
                    return true;
                }
            }
            catch (Exception e) { Debug.Log("[SuperGlue] ragdoll " + e.Message); }
            return false;
        }

        // Once nothing holds an NPC any more, let it get back up
        private void Revive(Rigidbody body)
        {
            if (body == null || !body.gameObject.activeInHierarchy || !InCreature(body)) return;
            Component creature = body.GetComponentInParent(creatureType);
            foreach (Bond b in bonds)
            {
                if ((b.a != null && b.a.GetComponentInParent(creatureType) == creature) ||
                    (b.b != null && b.b.GetComponentInParent(creatureType) == creature)) return;
            }
            SetRagdoll(body, "Destabilized", "Standing");
        }

        // ---------------------------------------------------------------- breakables and despawning

        // A glued plate that breaks is replaced by pieces, which used to pin the other object in place
        private bool Broken(Bond bond)
        {
            if (bond.watchA && bond.a.isKinematic != bond.kinA) return true;
            if (bond.watchB && bond.b != null && bond.b.isKinematic != bond.kinB) return true;
            return IsBroken(bond.a) || IsBroken(bond.b);
        }

        private Component BreakableOf(Rigidbody body)
        {
            if (breakableType == null) breakableType = FindType("ThunderRoad.Breakable");
            return breakableType == null ? null : body.gameObject.GetComponent(breakableType);
        }

        private bool IsBroken(Rigidbody body)
        {
            if (body == null) return false;
            Component breakable = BreakableOf(body);
            if (breakable == null) return false;
            object broken = Read(breakable, "isBroken");
            return broken is bool && (bool)broken;
        }

        private Component ItemOf(Rigidbody body)
        {
            if (itemType == null) itemType = FindType("ThunderRoad.Item");
            return itemType == null || body == null ? null : body.gameObject.GetComponent(itemType);
        }

        private void DespawnBroken(Rigidbody body)
        {
            try
            {
                if (body == null || !IsBroken(body)) return;
                Component item = ItemOf(body);
                if (item == null) return;
                MethodInfo despawn = item.GetType().GetMethod("Despawn", Type.EmptyTypes);
                if (despawn != null) despawn.Invoke(item, null);
            }
            catch { }
        }

        private bool IsTk(Rigidbody body)
        {
            Component item = ItemOf(body);
            object flag = item == null ? null : Read(item, "isTelekinesisGrabbed");
            return flag is bool && (bool)flag;
        }

        private bool Telekinesis(Component hand)
        {
            object tk = Read(Read(hand, "caster"), "telekinesis");
            return tk != null && Read(tk, "catchedHandle") != null;
        }

        // The game's Item has a disallowDespawn flag; glued items keep it set so they never vanish
        private void Protect()
        {
            if (!Cfg.NoDespawn || Time.time < nextProtect) return;
            nextProtect = Time.time + 2f;
            foreach (Bond bond in bonds)
            {
                Guard(bond.a, true);
                Guard(bond.b, true);
            }
        }

        private void Guard(Rigidbody body, bool on)
        {
            try
            {
                if (body == null || (!on && InUse(body))) return;
                if (on && !Cfg.NoDespawn) return;
                Component item = ItemOf(body);
                if (item == null) return;
                // Breakables clean themselves up when they break; protecting them left an invisible copy behind
                if (on && BreakableOf(body) != null) return;
                if (guardType != itemType)
                {
                    guardType = itemType;
                    guardFlags.Clear();
                    guardTouch = null;
                    for (Type t = itemType; t != null; t = t.BaseType)
                        foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                        {
                            string n = f.Name.ToLowerInvariant();
                            if (f.FieldType == typeof(bool) && n == "disallowdespawn") guardFlags.Add(f);
                            if (f.FieldType == typeof(float) && n == "lastinteractiontime") guardTouch = f;
                        }
                }
                foreach (FieldInfo f in guardFlags) f.SetValue(item, on);
                if (on && guardTouch != null) guardTouch.SetValue(item, Time.time);
            }
            catch (Exception e) { Debug.Log("[SuperGlue] guard " + e.Message); }
        }

        // ---------------------------------------------------------------- input

        private bool IsTriggerPressed(Component hand)
        {
            object side = Read(hand, "side");
            if (side == null) return false;
            MethodInfo getHand = controlType.GetMethod("GetHand", new Type[] { side.GetType() });
            if (getHand == null) return false;
            object input = getHand.Invoke(null, new object[] { side });
            if (input == null) return false;
            object value = Read(input, "usePressed");
            return value is bool && (bool)value;
        }

        // ---------------------------------------------------------------- visuals

        private static Color ColorFor(int mode)
        {
            if (mode == Strong) return new Color(0.118f, 0.612f, 1f, 1f);
            if (mode == Weak) return new Color(0.196f, 1f, 0.392f, 1f);
            return new Color(1f, 0.157f, 0.157f, 1f);
        }

        // Orb texture measured from the showcase video: a soft centered glow fading to a darker rim
        private static bool EnsureMaterial()
        {
            if (ringMaterial != null) return true;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("UI/Default");
            if (shader == null) return false;
            Texture2D tex = new Texture2D(64, 64);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float nx = (x - 31.5f) / 32f, ny = (y - 31.5f) / 32f;
                    float r2 = nx * nx + ny * ny;
                    if (r2 >= 1f) { tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f)); continue; }
                    float edge = (float)Math.Sqrt(r2);
                    float shade = 0.4f + 0.5f * (float)Math.Exp(-r2 / 0.18f);
                    float fall = Math.Max(0f, Math.Min(1f, (1f - edge) / 0.3f));
                    tex.SetPixel(x, y, new Color(shade, shade, shade, fall * fall * (3f - 2f * fall)));
                }
            tex.Apply();
            ringMaterial = new Material(shader);
            ringMaterial.mainTexture = tex;
            return true;
        }

        private static ParticleSystem MakeSystem(string name, bool ring)
        {
            GameObject go = new GameObject(name);
            Object.DontDestroyOnLoad(go);
            ParticleSystem ps = go.AddComponent(typeof(ParticleSystem)) as ParticleSystem;
            ps.Stop();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ring ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f);
            ParticleSystemRenderer renderer = go.GetComponent(typeof(ParticleSystemRenderer)) as ParticleSystemRenderer;
            renderer.material = ringMaterial;

            Gradient fade = new Gradient();
            fade.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(1f, 1f, 1f, 1f), 0f), new GradientColorKey(new Color(1f, 1f, 1f, 1f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(ring ? 0f : 1f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule fadeModule = ps.colorOverLifetime;
            fadeModule.enabled = true;
            fadeModule.color = new ParticleSystem.MinMaxGradient(fade);
            return ps;
        }

        private void DrawRing(Component hand, HandState state)
        {
            if (ringFailed || !EnsureMaterial()) return;
            try
            {
                Vector3 center = hand.transform.position;
                Vector3 axis = hand.transform.forward;
                Component arm = Read(hand, "lowerArmPart") as Component;
                if (arm != null)
                {
                    Vector3 from = arm.transform.position;
                    axis = Normalize(new Vector3(center.x - from.x, center.y - from.y, center.z - from.z));
                }
                // Move from the palm back to the wrist
                center = new Vector3(center.x - axis.x * Cfg.RingHeight, center.y - axis.y * Cfg.RingHeight, center.z - axis.z * Cfg.RingHeight);

                if (state.ps == null)
                {
                    state.ps = MakeSystem("SuperGlueRingFX", true);
                    state.psObj = state.ps.gameObject;
                    ParticleSystem.ShapeModule shape = state.ps.shape;
                    shape.enabled = true;
                    shape.shapeType = ParticleSystemShapeType.Circle;
                    shape.radiusThickness = 0f; // orbs spawn on the rim, so it reads as a ring
                    shape.arc = 360f;
                    ParticleSystem.NoiseModule noise = state.ps.noise;
                    noise.enabled = true;
                    noise.strength = new ParticleSystem.MinMaxCurve(0.004f);
                    noise.frequency = 1.5f;
                    ParticleSystem.VelocityOverLifetimeModule vel = state.ps.velocityOverLifetime;
                    vel.enabled = true;
                    vel.space = ParticleSystemSimulationSpace.Local;
                    // Every velocity curve must use the same mode; z spreads the orbs into a band along the wrist
                    vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
                    vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
                    vel.z = new ParticleSystem.MinMaxCurve(-0.012f, 0.012f);
                    vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
                    vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
                }

                Transform t = state.psObj.transform;
                t.position = center;
                t.rotation = Quaternion.LookRotation(axis);

                ParticleSystem.ShapeModule ringShape = state.ps.shape;
                ringShape.radius = Cfg.RingGap;
                ParticleSystem.MainModule main = state.ps.main;
                main.startColor = new ParticleSystem.MinMaxGradient(ColorFor(state.mode));
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.010f * Cfg.Size, 0.020f * Cfg.Size);
                ParticleSystem.EmissionModule emission = state.ps.emission;
                emission.rateOverTime = new ParticleSystem.MinMaxCurve(Cfg.Orbs / 0.75f);
                ParticleSystem.VelocityOverLifetimeModule spin = state.ps.velocityOverLifetime;
                spin.orbitalZ = new ParticleSystem.MinMaxCurve(4.2f * Cfg.Speed * state.dir, 6.6f * Cfg.Speed * state.dir);
                if (!state.ps.isPlaying) state.ps.Play();
            }
            catch (Exception e)
            {
                ringFailed = true;
                Debug.Log("[SuperGlue] ring " + e.Message);
            }
        }

        // Droplets that spray out of the glue point and fade
        private void Burst(Vector3 point, int mode)
        {
            if (burstFailed || Cfg.Burst <= 0 || !EnsureMaterial()) return;
            try
            {
                if (burstFx == null)
                {
                    burstFx = MakeSystem("SuperGlueBurstFX", false);
                    ParticleSystem.EmissionModule emission = burstFx.emission;
                    emission.enabled = false;
                    ParticleSystem.ShapeModule shape = burstFx.shape;
                    shape.enabled = true;
                    shape.shapeType = ParticleSystemShapeType.Sphere;
                    shape.radius = 0.015f;
                    burstFx.Play();
                }
                burstFx.gameObject.transform.position = point;
                ParticleSystem.MainModule main = burstFx.main;
                main.startColor = new ParticleSystem.MinMaxGradient(ColorFor(mode));
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.4f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.012f * Cfg.Size, 0.024f * Cfg.Size);
                burstFx.Emit(Cfg.Burst);
            }
            catch (Exception e)
            {
                burstFailed = true;
                Debug.Log("[SuperGlue] burst " + e.Message);
            }
        }

        private void OnDestroy()
        {
            foreach (Bond bond in bonds)
                if (bond.joint != null) Object.Destroy(bond.joint);
            bonds.Clear();
            foreach (HandState state in hands)
                if (state.psObj != null) Object.Destroy(state.psObj);
            if (burstFx != null) Object.Destroy(burstFx.gameObject);
        }

        // ---------------------------------------------------------------- helpers

        private static Vector3 Normalize(Vector3 a)
        {
            float length = (float)Math.Sqrt(a.x * a.x + a.y * a.y + a.z * a.z);
            if (length < 0.0001f) return new Vector3(0f, 0f, 1f);
            return new Vector3(a.x / length, a.y / length, a.z / length);
        }

        private const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
            | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private static object Member(Type type, object target, string name)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                FieldInfo field = t.GetField(name, All);
                if (field != null) return field.GetValue(target);
                PropertyInfo property = t.GetProperty(name, All);
                if (property != null) return property.GetValue(target, null);
            }
            return null;
        }

        public static object Read(object target, string name)
        {
            return target == null ? null : Member(target.GetType(), target, name);
        }

        private static Type FindType(string fullName)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(fullName);
                if (type != null) return type;
            }
            return null;
        }
    }

    public class GlueContact : MonoBehaviour
    {
        public GlueManager manager;
        public Rigidbody body;
        public float armedUntil;
        public int mode;

        private void OnCollisionStay(Collision collision)
        {
            Touch(collision);
        }

        private void OnCollisionEnter(Collision collision)
        {
            Touch(collision);
        }

        private void Touch(Collision collision)
        {
            if (manager == null || Time.time > armedUntil || collision.contactCount == 0) return;
            manager.Glue(body, collision.rigidbody, collision.GetContact(0).point, mode);
        }
    }
}
