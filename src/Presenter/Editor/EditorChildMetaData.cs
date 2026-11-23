using Presentador.Persistence;

namespace Presentador.Editor
{
    public class EditorChildMetaData
    {
        public string Filename { get; set; }
        public int? HashCode { get; set; }
        public ISongFilePlugin Format { get; set; }

        public EditorChildMetaData(string filename, int? hashCode, ISongFilePlugin format)
        {
            Filename = filename;
            HashCode = hashCode;
            Format = format;
        }
    }
}
