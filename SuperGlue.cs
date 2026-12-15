using System;
using System.Collections.Generic;
using System.Reflection;
using ThunderRoad;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SuperGlueNomad
{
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

        // Trigger is read by GlueManager, so the spell never charges or casts
        public override void Fire(bool active) { }
    }

    public class Bond
    {
        public Joint joint;
        public Rigidbody a;
        public Rigidbody b;
        public bool world;      // glued to the map, so there is no second body
        public bool ball;
        public Vector3 anchor;
        public Vector3 connectedAnchor;
    }

    public class HandState
    {
        public bool wasPressed;
        public bool startedEmpty;
        public float pressedAt;
        public GameObject ring;
        public Material material;
        public LineRenderer[] dots;
    }

    public class GlueManager : MonoBehaviour
    {
        public const int Strong = 0;
        public const int Weak = 1;
        public const int Unglue = 2;
        private const int DotCount = 16;

        private int mode = Strong;
        private readonly List<Bond> bonds = new List<Bond>();
        private readonly HandState[] hands = { new HandState(), new HandState() };
        private Type playerType;
        private Type creatureType;
        private Type controlType;
        private bool logged;
        private static GameObject host;

        public static void Ensure()
        {
            if (host != null) return;
            host = new GameObject("SuperGlueHost");
            Object.DontDestroyOnLoad(host);
            host.AddComponent(typeof(GlueManager));
        }

        private void Update()
        {
            try
            {
                Clean();

                if (playerType == null) playerType = FindType("ThunderRoad.Player");
                if (controlType == null) controlType = FindType("ThunderRoad.PlayerControl");
                if (playerType == null || controlType == null) return;

                object player = ReadStatic(playerType, "local");
                object creature = player == null ? null : Read(player, "creature");
                if (creature == null) return;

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
            if (hand == null || !hasSpell)
            {
                state.wasPressed = false;
                state.startedEmpty = false;
                ShowRing(state, false);
                return;
            }
            DrawRing(hand, state);

            bool pressed = IsTriggerPressed(hand);
            object handle = Read(hand, "grabbedHandle");
            Component handleComponent = handle as Component;
            bool empty = handleComponent == null;

            if (pressed && !state.wasPressed)
            {
                state.startedEmpty = empty;
                state.pressedAt = Time.time;
            }

            // Quick tap with an empty hand changes the mode
            if (!pressed && state.wasPressed && state.startedEmpty && empty && Time.time - state.pressedAt < 0.3f)
                mode = (mode + 1) % 3;

            state.wasPressed = pressed;
            if (!pressed || empty) return;

            // Works for items and for NPC body parts
            Rigidbody body = handleComponent.GetComponentInParent(typeof(Rigidbody)) as Rigidbody;
            if (body == null) return;

            if (mode == Unglue)
            {
                Release(body);
                return;
            }

            GlueContact contact = body.gameObject.GetComponent(typeof(GlueContact)) as GlueContact;
            if (contact == null) contact = body.gameObject.AddComponent(typeof(GlueContact)) as GlueContact;
            contact.manager = this;
            contact.body = body;
            contact.armedUntil = Time.time + 0.15f;
        }

        public void Glue(Rigidbody body, Rigidbody other, Vector3 point)
        {
            if (mode == Unglue || body == null || body == other) return;
            if (other != null && playerType != null && other.GetComponentInParent(playerType) != null) return;

            // Stop an NPC's limbs from gluing to their own body
            if (creatureType == null) creatureType = FindType("ThunderRoad.Creature");
            if (other != null && creatureType != null)
            {
                Component own = body.GetComponentInParent(creatureType);
                if (own != null && own == other.GetComponentInParent(creatureType)) return;
            }

            foreach (Bond bond in bonds)
                if ((bond.a == body && bond.b == other) || (bond.a == other && bond.b == body)) return;

            Bond made = new Bond();
            made.a = body;
            made.b = other;
            made.world = other == null;
            made.ball = mode == Weak;
            made.anchor = body.transform.InverseTransformPoint(point);
            made.connectedAnchor = other == null ? point : other.transform.InverseTransformPoint(point);
            Attach(made);
            bonds.Add(made);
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
            joint.projectionDistance = 0.01f;
            joint.projectionAngle = 2f;
            bond.joint = joint;
        }

        private void Release(Rigidbody body)
        {
            for (int i = bonds.Count - 1; i >= 0; i--)
            {
                if (bonds[i].a != body && bonds[i].b != body) continue;
                if (bonds[i].joint != null) Object.Destroy(bonds[i].joint);
                bonds.RemoveAt(i);
            }
        }

        // Drop bonds whose objects despawned, and remake any joint something else removed
        private void Clean()
        {
            for (int i = bonds.Count - 1; i >= 0; i--)
            {
                Bond bond = bonds[i];
                bool alive = bond.a != null && bond.a.gameObject.activeInHierarchy
                    && (bond.world || (bond.b != null && bond.b.gameObject.activeInHierarchy));
                if (alive)
                {
                    if (bond.joint == null) Attach(bond);
                    continue;
                }
                if (bond.joint != null) Object.Destroy(bond.joint);
                bonds.RemoveAt(i);
            }
        }

        private void RemoveAll()
        {
            foreach (Bond bond in bonds)
                if (bond.joint != null) Object.Destroy(bond.joint);
            bonds.Clear();
        }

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

        private void DrawRing(Component hand, HandState state)
        {
            if (state.ring == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("UI/Default");
                if (shader == null) return;
                state.ring = new GameObject("SuperGlueRing");
                Object.DontDestroyOnLoad(state.ring);
                state.material = new Material(shader);
                state.dots = new LineRenderer[DotCount];
                for (int i = 0; i < DotCount; i++)
                {
                    GameObject dot = new GameObject("SuperGlueDot");
                    Object.DontDestroyOnLoad(dot);
                    LineRenderer line = dot.AddComponent(typeof(LineRenderer)) as LineRenderer;
                    line.material = state.material;
                    line.positionCount = 2;
                    line.numCapVertices = 8; // rounded caps turn a tiny line into a circle
                    state.dots[i] = line;
                }
            }

            ShowRing(state, true);
            if (mode == Strong) state.material.color = new Color(0.1f, 0.4f, 1f, 1f);
            else if (mode == Weak) state.material.color = new Color(0.1f, 1f, 0.2f, 1f);
            else state.material.color = new Color(1f, 0.1f, 0.1f, 1f);
            for (int i = 0; i < DotCount; i++) state.dots[i].material.color = state.material.color;

            Vector3 center = hand.transform.position;
            Vector3 axis = hand.transform.forward;
            Component arm = Read(hand, "lowerArmPart") as Component;
            if (arm != null)
            {
                Vector3 from = arm.transform.position;
                axis = Normalize(new Vector3(center.x - from.x, center.y - from.y, center.z - from.z));
            }

            Vector3 helper = Math.Abs(axis.y) < 0.9f ? new Vector3(0f, 1f, 0f) : new Vector3(1f, 0f, 0f);
            Vector3 u = Normalize(Cross(axis, helper));
            Vector3 v = Cross(axis, u);

            for (int i = 0; i < DotCount; i++)
            {
                double angle = i * Math.PI * 2.0 / DotCount + Time.time * 2.0;
                double wave = Time.time * 3.0 + i * 1.7;
                float radius = 0.05f + (float)Math.Sin(wave) * 0.006f;
                float lift = (float)Math.Cos(wave) * 0.008f;
                float c = (float)Math.Cos(angle) * radius;
                float s = (float)Math.Sin(angle) * radius;
                Vector3 p = new Vector3(
                    center.x + u.x * c + v.x * s + axis.x * lift,
                    center.y + u.y * c + v.y * s + axis.y * lift,
                    center.z + u.z * c + v.z * s + axis.z * lift);
                float size = i % 3 == 0 ? 0.008f : 0.0055f;
                state.dots[i].startWidth = size;
                state.dots[i].endWidth = size;
                state.dots[i].SetPosition(0, p);
                state.dots[i].SetPosition(1, new Vector3(p.x + axis.x * 0.0004f, p.y + axis.y * 0.0004f, p.z + axis.z * 0.0004f));
            }
        }

        private static void ShowRing(HandState state, bool visible)
        {
            if (state.dots == null) return;
            foreach (LineRenderer dot in state.dots)
                if (dot != null) dot.gameObject.SetActive(visible);
        }

        private void OnDestroy()
        {
            RemoveAll();
            foreach (HandState state in hands)
            {
                if (state.ring != null) Object.Destroy(state.ring);
                if (state.dots == null) continue;
                foreach (LineRenderer dot in state.dots)
                    if (dot != null) Object.Destroy(dot.gameObject);
            }
        }

        private static Vector3 Cross(Vector3 a, Vector3 b)
        {
            return new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        }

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

        private static object ReadStatic(Type type, string name)
        {
            return Member(type, null, name);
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
            manager.Glue(body, collision.rigidbody, collision.GetContact(0).point);
        }
    }
}
