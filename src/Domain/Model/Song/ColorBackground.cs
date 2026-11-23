using System;
using System.Drawing;
using System.Runtime.Serialization;

namespace Presentador.Model.Song
{
    [Serializable]
    public class ColorBackground : IBackground
    {
        /// <summary>
        ///     Constructor
        /// </summary>
        /// <param name="color">Color</param>
        public ColorBackground(Color color)
        {
            Color = color;
        }

        /// <summary>
        ///     The color
        /// </summary>
        public Color Color { get; set; }

        /// <summary>
        ///     Clone method
        /// </summary>
        /// <returns></returns>
        public object Clone()
        {
            return new ColorBackground(Color);
        }

        /// <summary>
        ///     Gets the object data for serialization
        /// </summary>
        /// <param name="info"></param>
        /// <param name="context"></param>
        public void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            info.AddValue("Color", Color);
        }

        public override int GetHashCode()
        {
            return Color.GetHashCode();
        }

        public override bool Equals(object obj)
        {
            return obj is ColorBackground background && GetType() == background.GetType() && Color.Equals(background.Color);
        }
    }
}
