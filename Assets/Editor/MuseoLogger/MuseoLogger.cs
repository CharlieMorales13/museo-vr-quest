using System;
using System.IO;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

// Escribe los mensajes de la consola y los errores de compilacion en MuseoLog.txt
// (en la raiz del proyecto) para poder revisarlos fuera de Unity.
[InitializeOnLoad]
public static class MuseoLogger
{
    const string LogPath = "MuseoLog.txt";

    static MuseoLogger()
    {
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        CompilationPipeline.assemblyCompilationFinished -= OnCompiled;
        CompilationPipeline.assemblyCompilationFinished += OnCompiled;
        Write("INFO", "Logger listo. Build target: " + EditorUserBuildSettings.activeBuildTarget);
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        if (type == LogType.Log && !msg.StartsWith("[Museo]")) return;
        Write(type.ToString().ToUpper(), msg + (type == LogType.Log ? "" : "\n" + stack));
    }

    static void OnCompiled(string assembly, CompilerMessage[] messages)
    {
        foreach (var m in messages)
            if (m.type == CompilerMessageType.Error)
                Write("COMPILE", Path.GetFileName(assembly) + ": " + m.message);
    }

    static void Write(string level, string msg)
    {
        try { File.AppendAllText(LogPath, $"{DateTime.Now:HH:mm:ss} [{level}] {msg}\n"); } catch { }
    }
}
