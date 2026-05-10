using LabApi.Loader.Features.Plugins;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HammerDawnSec
{
    public class HammerDawn : Plugin<Config>
    {
        public static HammerDawn __Instance;
        public override string Author => "安诺";
        public override string Name => "Nu-7Bot";
        public override string Description => "MTF HammerDawn";
        public override Version Version => new(1, 0, 0, 0);
        public override Version RequiredApiVersion => new(1, 1, 4, 0);
        public override void Enable()
            {
            __Instance = this;
            EventHandler.Register();
            }
        public override void Disable()
            {
            EventHandler.Unregister();
            }
        }
    }
