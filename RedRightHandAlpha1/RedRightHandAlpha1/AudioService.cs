using System;
using System.IO;
using AudioApi.Dummies;
using LabApi.Features.Console;

namespace RedRightHandAlpha1
{
    public sealed class AudioService
    {
        public void PlayEntry(Alpha1Plugin plugin)
        {
            Alpha1Config config = plugin != null ? plugin.Config : null;
            if (config == null || !config.EntryMusicEnabled || string.IsNullOrWhiteSpace(config.EntryMusicFilePath))
            {
                return;
            }

            string path = ResolvePath(plugin, config.EntryMusicFilePath);
            if (!File.Exists(path))
            {
                Logger.Warn("Alpha-1 entry music file does not exist: " + path);
                return;
            }

            try
            {
                if (!VoiceDummy.List.ContainsKey(config.EntryMusicDummyId))
                {
                    VoiceDummy.Add(config.EntryMusicDummyId, config.EntryMusicDummyName);
                }

                VoiceDummy.StopAudio(config.EntryMusicDummyId);
                VoiceDummy.Play(config.EntryMusicDummyId, path, config.EntryMusicVolume, config.EntryMusicLoop);
            }
            catch (Exception exception)
            {
                Logger.Error("Failed to play Alpha-1 entry music: " + exception);
            }
        }

        public void Stop(Alpha1Config config)
        {
            if (config == null)
            {
                return;
            }

            try
            {
                VoiceDummy.StopAudio(config.EntryMusicDummyId);
            }
            catch
            {
            }
        }

        private static string ResolvePath(Alpha1Plugin plugin, string configuredPath)
        {
            if (Path.IsPathRooted(configuredPath))
            {
                return configuredPath;
            }

            string pluginDirectory = plugin != null ? Path.GetDirectoryName(plugin.FilePath) : null;
            if (string.IsNullOrEmpty(pluginDirectory))
            {
                pluginDirectory = AppDomain.CurrentDomain.BaseDirectory;
            }

            return Path.GetFullPath(Path.Combine(pluginDirectory, configuredPath));
        }
    }
}
