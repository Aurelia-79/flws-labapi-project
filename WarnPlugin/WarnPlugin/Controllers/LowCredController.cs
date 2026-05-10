using UnityEngine;

namespace WarnPlugin.Controllers
{
    public sealed class LowCredController : MonoBehaviour
    {
        private WarnPluginMain plugin;
        private float nextRunAt;

        public void Initialize(WarnPluginMain plugin)
        {
            this.plugin = plugin;
            nextRunAt = 0f;
        }

        private void Update()
        {
            if (plugin == null || plugin.Config == null)
            {
                return;
            }

            if (Time.unscaledTime < nextRunAt)
            {
                return;
            }

            plugin.EnforceOnlinePlayers();
            nextRunAt = Time.unscaledTime + Mathf.Max(0.05f, plugin.Config.EnforcementIntervalSeconds);
        }
    }
}
