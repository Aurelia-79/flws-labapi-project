using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Console;
using UnityEngine;
using LabLogger = LabApi.Features.Console.Logger;

namespace SeeNoEvilServerBridge
{
    internal static class ConsoleLogCapture
    {
        private const string OutputIdValue = "SeeNoEvilServerBridge.ConsoleCapture";
        private static readonly object SyncRoot = new object();
        private static readonly Queue<string> Lines = new Queue<string>();
        private static int _maxLines = 3000;
        private static CaptureOutput _output;

        public static void Start(int maxLines)
        {
            lock (SyncRoot)
            {
                _maxLines = Math.Max(100, maxLines);
                if (_output == null)
                {
                    _output = new CaptureOutput();
                }

                ConcurrentDictionary<string, IOutput> outputs = ServerConsole.ConsoleOutputs;
                outputs[OutputIdValue] = _output;
                AddLine("[SeeNoEvilBridge] Console capture started.");
                LabLogger.Info(string.Format("[SeeNoEvilBridge] Console capture registered. max_lines={0}", _maxLines));
            }
        }

        public static void Stop()
        {
            lock (SyncRoot)
            {
                if (ServerConsole.ConsoleOutputs != null)
                {
                    IOutput removed;
                    ServerConsole.ConsoleOutputs.TryRemove(OutputIdValue, out removed);
                }
                AddLine("[SeeNoEvilBridge] Console capture stopped.");
            }
        }

        public static string[] GetLastLines(int count)
        {
            lock (SyncRoot)
            {
                return Lines.Skip(Math.Max(0, Lines.Count - Math.Max(1, count))).ToArray();
            }
        }

        private static void AddLine(string text)
        {
            lock (SyncRoot)
            {
                Lines.Enqueue(string.Format("[{0:yyyy-MM-dd HH:mm:ss}] {1}", DateTime.Now, text ?? string.Empty));
                while (Lines.Count > _maxLines)
                {
                    Lines.Dequeue();
                }
            }
        }

        private sealed class CaptureOutput : IOutput
        {
            public string OutputId
            {
                get { return OutputIdValue; }
            }

            public bool Available()
            {
                return true;
            }

            public void Print(string text)
            {
                AddLine(text);
            }

            public void Print(string text, ConsoleColor color)
            {
                AddLine(text);
            }

            public void Print(string text, ConsoleColor consoleColor, Color unityColor)
            {
                AddLine(text);
            }
        }
    }
}
