using System;

namespace Presentador.Persistence.CCLI
{
    public class SongSelectFilePlugin : AbstractSongFilePlugin<SongSelectFile>
    {
        public SongSelectFilePlugin()
        {
            Reader = new SongSelectFileReader();
            Mapper = new SongSelectFileMapper();
        }

        public override string GetFileExtension()
        {
            return ".usr";
        }

        public override string GetFileTypeDescription()
        {
            return "Archivo de importación SongSelect";
        }

        public override bool IsImportSupported()
        {
            return true;
        }

        public override int LoadingOrder()
        {
            return 2;
        }
    }
}
