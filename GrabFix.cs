using System;
using System.Collections.Generic;
using System.Reflection;
using ThunderRoad;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GrabFix
{
    public class GrabFixScript : ThunderScript
    {
        public static ModOptionBool[] onOffValues = { new ModOptionBool("Off", false), new ModOptionBool("On", true) };
        public static ModOptionFloat[] delayValues = { new ModOptionFloat("0.3 seconds", 0.3f), new ModOptionFloat("0.5 seconds (Default)", 0.5f), new ModOptionFloat("0.75 seconds", 0.75f), new ModOptionFloat("1 second", 1f) };
        public static ModOptionFloat[] distanceValues = { new ModOptionFloat("0.5 m", 0.5f), new ModOptionFloat("0.8 m", 0.8f), new ModOptionFloat("1.2 m", 1.2f) };

        [ModOption("Grab Fix", "Releases a hand that is stuck holding something it should not.", "onOffValues", defaultValueIndex = 1)]
        public static bool enabled = true;
        [ModOption("Release When Grip Is Open", "Lets go of anything still held after you open your hand. Turn off if items drop from your hand.", "onOffValues", defaultValueIndex = 1)]
        public static bool gripCheck = true;
        [ModOption("Open Grip Delay", "How long your grip must stay open before a stuck item is released.", "delayValues", defaultValueIndex = 1)]
        public static float gripDelay = 0.5f;
        [ModOption("Release When Too Far", "Lets go of a held object that is farther than this from your hand.", "distanceValues", defaultValueIndex = 1)]
        public static float maxDistance = 0.8f;
        [ModOption("Write Log", "Writes GrabFixLog.txt each time a stuck grab is released, to help find the real cause.", "onOffValues", defaultValueIndex = 1)]
        public static bool writeLog = true;

        private GameObject host;

        public override void ScriptEnable()
        {
            base.ScriptEnable();
            host = new GameObject("GrabFixHost");
            Object.DontDestroyOnLoad(host);
            host.AddComponent(typeof(Watchdog));
        }

        public override void ScriptDisable()
        {
            if (host != null) Object.Destroy(host);
            host = null;
            base.ScriptDisable();
        }
    }

    public class Watchdog : MonoBehaviour
    {
        private readonly float[] farTime = new float[2];
        private readonly float[] openTime = new float[2];
        private readonly Component[] lastHandle = new Component[2];
        private readonly bool[] gripSeen = new bool[2];
        private Type playerType;
        private Type controlType;
        private bool failedOnce;

        private void Update()
        {
            try
            {
                if (!GrabFixScript.enabled) return;
                if (playerType == null) playerType = FindType("ThunderRoad.Player");
                if (playerType == null) return;
                object player = Member(playerType, null, "local");
                object creature = Read(player, "creature");
                if (creature == null) return;
                Check(Read(creature, "handLeft") as Component, 0);
                Check(Read(creature, "handRight") as Component, 1);
            }
            catch (Exception e)
            {
                if (!failedOnce) Log("error " + e);
                failedOnce = true;
            }
        }

        private void Check(Component hand, int slot)
        {
            Component handle = hand == null ? null : Read(hand, "grabbedHandle") as Component;
            if (handle == null)
            {
                farTime[slot] = 0f;
                openTime[slot] = 0f;
                lastHandle[slot] = null;
                gripSeen[slot] = false;
                return;
            }
            // A new hold starts fresh, so items placed in the hand by a spell or the book are left alone
            if (handle != lastHandle[slot])
            {
                lastHandle[slot] = handle;
                gripSeen[slot] = false;
                openTime[slot] = 0f;
            }

            // Telekinesis holds from a distance on purpose
            object item = Read(handle, "item");
            object tk = item == null ? null : Read(item, "isTelekinesisGrabbed");
            if (tk is bool && (bool)tk) { farTime[slot] = 0f; openTime[slot] = 0f; return; }

            Vector3 a = hand.transform.position, b = handle.transform.position;
            float dx = a.x - b.x, dy = a.y - b.y, dz = a.z - b.z;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);

            farTime[slot] = dist > GrabFixScript.maxDistance ? farTime[slot] + Time.deltaTime : 0f;
            bool pressed = GripPressed(hand);
            if (pressed) gripSeen[slot] = true;
            // Only counts as stuck if you gripped this object and then opened your hand
            openTime[slot] = GrabFixScript.gripCheck && gripSeen[slot] && !pressed ? openTime[slot] + Time.deltaTime : 0f;

            string why = null;
            if (farTime[slot] > 0.2f) why = "too far (" + dist.ToString("0.00") + " m)";
            else if (openTime[slot] > GripDelay()) why = "grip open";
            if (why == null) return;

            farTime[slot] = 0f;
            openTime[slot] = 0f;
            bool released = Release(hand);
            Log((slot == 0 ? "left" : "right") + " hand, handle '" + handle.gameObject.name + "', " + why + ", released=" + released);
        }

        private static float GripDelay()
        {
            try { return GrabFixScript.gripDelay; } catch { return 0.5f; }
        }

        private bool GripPressed(Component hand)
        {
            object input = Read(Read(hand, "playerHand"), "controlHand");
            object value = Read(input, "gripPressed");
            return value is bool && (bool)value;
        }

        private static bool Release(Component hand)
        {
            foreach (MethodInfo m in hand.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public))
            {
                if (m.Name != "UnGrab") continue;
                ParameterInfo[] ps = m.GetParameters();
                object[] args = new object[ps.Length];
                for (int i = 0; i < ps.Length; i++)
                    args[i] = ps[i].ParameterType == typeof(bool) ? (object)false : (ps[i].IsOptional ? Type.Missing : null);
                m.Invoke(hand, args);
                return true;
            }
            return false;
        }

        private static void Log(string line)
        {
            Debug.Log("[GrabFix] " + line);
            try
            {
                if (GrabFixScript.writeLog)
                    System.IO.File.AppendAllText(Application.persistentDataPath + "/GrabFixLog.txt", DateTime.Now.ToString("HH:mm:ss") + " " + line + "\n");
            }
            catch { }
        }

        private static object Member(Type type, object target, string name)
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (Type t = type; t != null; t = t.BaseType)
            {
                FieldInfo field = t.GetField(name, all);
                if (field != null) return field.GetValue(target);
                PropertyInfo property = t.GetProperty(name, all);
                if (property != null) return property.GetValue(target, null);
            }
            return null;
        }

        private static object Read(object target, string name)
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
}
