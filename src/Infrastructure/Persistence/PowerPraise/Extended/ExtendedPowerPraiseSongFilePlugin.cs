using System;

namespace Presentador.Persistence.PowerPraise.Extended
{
    public class ExtendedPowerPraiseSongFilePlugin : AbstractSongFilePlugin<ExtendedPowerPraiseSong>
    {
        public ExtendedPowerPraiseSongFilePlugin()
        {
            Reader = new ExtendedPowerPraiseSongFileReader();
            Mapper = new ExtendedPowerPraiseSongFileMapper();
            Writer = new ExtendedPowerPraiseSongFileWriter();
        }

        public override string GetFileExtension()
        {
            return ".ppl";
        }

        public override string GetFileTypeDescription()
        {
            return "Canción PowerPraise (extendida)";
        }

        public override bool IsImportSupported()
        {
            return false;
        }

        public override int LoadingOrder()
        {
            return 0;
        }
    }
}
