using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace HalfGrip.ModLoader
{
    public sealed class ModLogger
    {
        public struct LogEntry
        {
            public string Timestamp;
            public string Level;
            public string Source;
            public string Message;
        }

        private static readonly object FileLock = new object();
        private static readonly List<LogEntry> RingBuffer = new List<LogEntry>(512);
        private const int MaxEntries = 400;
        private static string _logFilePath;

        private readonly string _source;

        public ModLogger(string source)
        {
            _source = string.IsNullOrWhiteSpace(source) ? "ModLoader" : source;
        }

        public static string LogFilePath => _logFilePath;

        public static void InitFile(string path)
        {
            lock (FileLock)
            {
                _logFilePath = path;
                try
                {
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    File.WriteAllText(path,
                        $"=== HalfGrip ModLoader Log ({DateTime.Now:yyyy-MM-dd HH:mm:ss}) ==={Environment.NewLine}",
                        Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[HalfGrip.ModLoader] Could not initialize log file: " + ex.Message);
                }
            }
        }

        public static IReadOnlyList<LogEntry> Snapshot()
        {
            lock (FileLock)
            {
                return RingBuffer.ToArray();
            }
        }

        public static void ClearBuffer()
        {
            lock (FileLock)
            {
                RingBuffer.Clear();
            }
        }

        public void Info(string message) => Write("INFO", message, false);
        public void Warn(string message) => Write("WARN", message, false);
        public void Error(string message) => Write("ERROR", message, true);
        public void Exception(string message, Exception ex) => Write("ERROR", $"{message}: {ex}", true);

        private void Write(string level, string message, bool isError)
        {
            string ts = DateTime.Now.ToString("HH:mm:ss.fff");
            string formatted = $"[{ts}] [{level}] [{_source}] {message}";

            lock (FileLock)
            {
                RingBuffer.Add(new LogEntry
                {
                    Timestamp = ts,
                    Level = level,
                    Source = _source,
                    Message = message
                });
                if (RingBuffer.Count > MaxEntries)
                {
                    RingBuffer.RemoveAt(0);
                }

                if (!string.IsNullOrEmpty(_logFilePath))
                {
                    try
                    {
                        File.AppendAllText(_logFilePath, formatted + Environment.NewLine, Encoding.UTF8);
                    }
                    catch
                    {
                    }
                }
            }

            if (isError)
            {
                Debug.LogError(formatted);
            }
            else if (level == "WARN")
            {
                Debug.LogWarning(formatted);
            }
            else
            {
                Debug.Log(formatted);
            }
        }
    }
}
