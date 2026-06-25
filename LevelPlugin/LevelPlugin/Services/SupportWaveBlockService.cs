using System;
using System.Linq;
using System.Reflection;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Features.Console;
using SeeNoEvilLevelPlugin.Configs;

namespace SeeNoEvilLevelPlugin.Services
{
    public sealed class SupportWaveBlockService
    {
        private const string EmergencyEscapePluginTypeName = "FinalEmergencyEscapePlugin.EmergencyEscapePlugin";

        private readonly SeeNoEvilLevelPluginConfig config;
        private bool loggedBlockedWaveForCurrentEmergency;

        public SupportWaveBlockService(SeeNoEvilLevelPluginConfig config)
        {
            this.config = config;
        }

        public void HandleWaveTeamSelecting(WaveTeamSelectingEventArgs ev)
        {
            if (!ShouldBlockSupportWaves())
            {
                return;
            }

            ev.IsAllowed = false;
            LogBlockedWaveOnce("team selection", ev.Wave?.GetType().Name);
        }

        public void HandleWaveRespawning(WaveRespawningEventArgs ev)
        {
            if (!ShouldBlockSupportWaves())
            {
                return;
            }

            ev.IsAllowed = false;
            LogBlockedWaveOnce("respawn", ev.Wave?.GetType().Name);
        }

        public void ResetRoundState()
        {
            loggedBlockedWaveForCurrentEmergency = false;
        }

        private bool ShouldBlockSupportWaves()
        {
            if (!config.BlockSupportWavesDuringEmergencyEscape)
            {
                return false;
            }

            bool isActive = IsEmergencyEscapeActive();
            if (!isActive)
            {
                loggedBlockedWaveForCurrentEmergency = false;
            }

            return isActive;
        }

        private static bool IsEmergencyEscapeActive()
        {
            try
            {
                Type? pluginType = AppDomain.CurrentDomain
                    .GetAssemblies()
                    .Select(assembly => assembly.GetType(EmergencyEscapePluginTypeName, false))
                    .FirstOrDefault(type => type != null);

                object? pluginInstance = pluginType?.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
                object? controller = pluginInstance?.GetType().GetProperty("Controller", BindingFlags.Public | BindingFlags.Instance)?.GetValue(pluginInstance);
                object? activeValue = controller?.GetType().GetProperty("IsEmergencyEscapeActive", BindingFlags.Public | BindingFlags.Instance)?.GetValue(controller);
                return activeValue is bool isActive && isActive;
            }
            catch (Exception ex)
            {
                Logger.Warn("SeeNoEvilLevelPlugin failed to read FinalEmergencyEscapePlugin emergency state: " + ex.Message);
                return false;
            }
        }

        private void LogBlockedWaveOnce(string phase, string? waveType)
        {
            if (loggedBlockedWaveForCurrentEmergency)
            {
                return;
            }

            loggedBlockedWaveForCurrentEmergency = true;
            Logger.Info(string.Format(
                "SeeNoEvilLevelPlugin blocked support wave {0} during emergency escape. Wave={1}",
                phase,
                string.IsNullOrWhiteSpace(waveType) ? "<unknown>" : waveType));
        }
    }
}
