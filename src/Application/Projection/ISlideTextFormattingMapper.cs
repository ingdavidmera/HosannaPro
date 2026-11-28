namespace Presentador.Projection
{
    /// <summary>Adapta la configuración de texto de un origen al formato que usa la proyección.</summary>
    /// <typeparam name="T">Tipo de la configuración de origen.</typeparam>
    public interface ISlideTextFormattingMapper<in T>
    {
        /// <summary>Aplica la configuración de origen al formato de texto de la diapositiva.</summary>
        /// <param name="s">Configuración de origen.</param>
        /// <param name="slideFormatting">Formato de destino que el adaptador puede actualizar por referencia.</param>
        void Map(T s, ref SlideTextFormatting slideFormatting);
    }
}
