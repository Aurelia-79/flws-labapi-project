using System;
using System.IO;
using System.Linq;
using System.Reflection;
using LabApi.Features.Console;

namespace Omaga1
{
    public sealed class AudioPlayerBridge
    {
        private readonly System.Collections.Generic.HashSet<string> loadedClipAliases =
            new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public void LoadClip(string path, string alias)
        {
            if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(alias))
            {
                return;
            }

            if (!File.Exists(path))
            {
                Logger.Warn("Entry music file does not exist: " + path);
                return;
            }

            Type storageType = FindType("AudioClipStorage");
            if (storageType == null)
            {
                Logger.Warn("AudioPlayerApi was not found. Entry music is disabled until AudioPlayerApi is installed.");
                return;
            }

            try
            {
                MethodInfo loadClip = storageType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "LoadClip"
                        && m.GetParameters().Length == 2
                        && m.GetParameters()[0].ParameterType == typeof(string));

                if (loadClip == null)
                {
                    Logger.Warn("AudioPlayerApi AudioClipStorage.LoadClip(string,string) was not found.");
                    return;
                }

                object loaded = loadClip.Invoke(null, new object[] { path, alias });
                bool clipLoaded = loaded is bool && (bool)loaded;
                if (!clipLoaded)
                {
                    clipLoaded = IsClipAlreadyLoaded(storageType, alias);
                }

                if (clipLoaded)
                {
                    loadedClipAliases.Add(alias);
                }
            }
            catch (Exception exception)
            {
                Logger.Error("Failed to load entry music with AudioPlayerApi: " + exception);
            }
        }

        public void PlayGlobal(string alias, float volume)
        {
            if (string.IsNullOrWhiteSpace(alias))
            {
                return;
            }

            Type playerType = FindType("AudioPlayer");
            if (playerType == null)
            {
                Logger.Warn("AudioPlayerApi was not found. Cannot play entry music.");
                return;
            }

            if (!loadedClipAliases.Contains(alias))
            {
                Logger.Warn("Entry music clip was not loaded: " + alias);
                return;
            }

            try
            {
                MethodInfo createOrGet = playerType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "CreateOrGet" && m.GetParameters().Length == 9);

                if (createOrGet == null)
                {
                    Logger.Warn("AudioPlayerApi AudioPlayer.CreateOrGet overload was not found.");
                    return;
                }

                object player = createOrGet.Invoke(null, new object[]
                {
                    "LawLeftHand_Entry_" + alias,
                    null,
                    null,
                    false,
                    true,
                    null,
                    (byte)255,
                    null,
                    null,
                });

                if (player == null)
                {
                    return;
                }

                MethodInfo getOrAddSpeaker = playerType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .FirstOrDefault(m => m.Name == "GetOrAddSpeaker"
                        && m.GetParameters().Length == 5
                        && m.GetParameters()[0].ParameterType == typeof(string)
                        && m.GetParameters()[1].ParameterType == typeof(float));

                if (getOrAddSpeaker != null)
                {
                    getOrAddSpeaker.Invoke(player, new object[] { "Main", 1f, false, 5f, 5000f });
                }

                MethodInfo addClip = playerType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .FirstOrDefault(m => m.Name == "AddClip" && m.GetParameters().Length == 4);

                if (addClip == null)
                {
                    Logger.Warn("AudioPlayerApi AudioPlayer.AddClip overload was not found.");
                    return;
                }

                addClip.Invoke(player, new object[] { alias, volume, false, true });
            }
            catch (Exception exception)
            {
                Logger.Error("Failed to play entry music with AudioPlayerApi: " + exception);
            }
        }

        private static Type FindType(string typeName)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(typeName, false);
                if (type != null)
                {
                    return type;
                }
            }

            try
            {
                Assembly audioAssembly = Assembly.Load("AudioPlayerApi");
                return audioAssembly.GetType(typeName, false);
            }
            catch
            {
                return null;
            }
        }

        private static bool IsClipAlreadyLoaded(Type storageType, string alias)
        {
            PropertyInfo property = storageType.GetProperty("AudioClips", BindingFlags.Public | BindingFlags.Static);
            if (property == null)
            {
                return false;
            }

            object value = property.GetValue(null, null);
            System.Collections.IDictionary dictionary = value as System.Collections.IDictionary;
            return dictionary != null && dictionary.Contains(alias);
        }
    }
}
