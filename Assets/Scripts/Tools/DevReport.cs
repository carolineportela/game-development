using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SugarRushGirl
{
    public sealed class DevReport : IDisposable
    {
        public static string OutputFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"));

        public int ErrorCount { get; private set; }

        readonly StreamWriter writer;

        public DevReport(string fileName)
        {
            Directory.CreateDirectory(OutputFolder);
            writer = new StreamWriter(Path.Combine(OutputFolder, fileName), false);
            Application.logMessageReceived += OnLog;
        }

        public static bool HasArgument(string flag) => Environment.GetCommandLineArgs().Contains(flag);

        public void Write(string line)
        {
            writer.WriteLine(line);
            writer.Flush();
        }

        void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            ErrorCount++;
            Write($"[{type}] {condition}\n{stackTrace}");
        }

        public void Dispose()
        {
            Application.logMessageReceived -= OnLog;
            writer.Dispose();
        }
    }
}
