using System.Collections.Generic;
using System.Globalization;

namespace Presentador
{
    public static class Constants
    {        
        static public List<CultureInfo> AvailableLanguages = new List<CultureInfo>();

        static Constants()
        {
            AvailableLanguages.Add(CultureInfo.CreateSpecificCulture("es-ES"));
            AvailableLanguages.Add(CultureInfo.CreateSpecificCulture("en-US"));
            AvailableLanguages.Add(CultureInfo.CreateSpecificCulture("de-CH"));
        }
    }
}
