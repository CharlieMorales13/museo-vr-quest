using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Corre el Project Setup Tool de Meta (Fix All) para Android, saltando cualquier tarea del Meta XR Simulator.
public static class MuseoSetupTool
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    static object Prop(object o, string n) => o.GetType().GetProperty(n, F)?.GetValue(o);
    static object Llamar(object o, string n, params object[] a) => o.GetType().GetMethod(n, F)?.Invoke(o, a);

    [MenuItem("Museo/3b Project Setup Tool (sin Simulator)")]
    public static void Revisar()
    {
        var grupo = BuildTargetGroup.Android;
        var tipoSetup = typeof(OVRProjectSetup);
        var tareas = (IEnumerable)tipoSetup.GetMethod("GetTasks", F).Invoke(null, new object[] { grupo });
        int arregladas = 0, saltadas = 0, manuales = 0;
        foreach (var t in tareas)
        {
            if ((bool)Llamar(t, "IsIgnored", grupo)) continue;
            var isDone = (System.Delegate)Prop(t, "IsDone");
            if ((bool)isDone.DynamicInvoke(grupo)) continue;
            int nivel = (int)Llamar(Prop(t, "Level"), "GetValue", grupo);
            if (nivel < 1) continue; // solo Recommended (1) y Required (2)
            string msg = (Llamar(Prop(t, "Message"), "GetValue", grupo) as string) ?? "";
            if (msg.ToLower().Contains("simulator")) { saltadas++; Debug.Log("[Museo] SALTADA (simulator): " + msg); continue; }
            if (Prop(t, "FixAction") == null && Prop(t, "AsyncFixAction") == null) { manuales++; Debug.Log("[Museo] MANUAL nivel " + nivel + ": " + msg); continue; }
            bool ok = false;
            try { ok = (bool)Llamar(t, "Fix", grupo); } catch (System.Exception e) { Debug.Log("[Museo] Error al arreglar: " + (e.InnerException ?? e).Message); }
            if (ok) arregladas++;
            Debug.Log("[Museo] " + (ok ? "ARREGLADA" : "NO SE PUDO") + " nivel " + nivel + ": " + msg);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[Museo] Setup Tool: " + arregladas + " arregladas, " + manuales + " manuales, " + saltadas + " de simulator saltadas");
    }
}
