using Microsoft.Xna.Framework;

namespace AServerMod.Framework
{
    class ModConfig {
        public int TimeUntilCanSkipDay { get; set; } = 2200;
        public Point? BedCoordinates { get; set; } = null;
    }    
}