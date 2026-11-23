/*
 *   PraiseBase Presenter
 *   The open source lyrics and image projection software for churches
 *
 *   http://praisebase.org
 *
 *   This program is free software; you can redistribute it and/or
 *   modify it under the terms of the GNU General Public License
 *   as published by the Free Software Foundation; either version 2
 *   of the License, or (at your option) any later version.
 *
 *   This program is distributed in the hope that it will be useful,
 *   but WITHOUT ANY WARRANTY; without even the implied warranty of
 *   MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 *   GNU General Public License for more details.
 *
 *   You should have received a copy of the GNU General Public License
 *   along with this program; if not, write to the Free Software
 *   Foundation, Inc., 51 Franklin Street, Fifth Floor, Boston, MA  02110-1301, USA.
 *
 */

namespace Presentador.Persistence
{
    /// <summary>Lee canciones almacenadas en un formato de archivo determinado.</summary>
    /// <typeparam name="T">Tipo que representa la canción en el formato de origen.</typeparam>
    public interface ISongFileReader<out T> where T : ISongFile
    {
        /// <summary>Lee el contenido del archivo y devuelve su representación en el formato de origen.</summary>
        /// <param name="filename">Ruta del archivo de canción.</param>
        T Load(string filename);

        /// <summary>Lee el título de la canción guardada en el archivo indicado.</summary>
        string ReadTitle(string filename);

        /// <summary>Indica si el lector reconoce el archivo indicado.</summary>
        bool IsFileSupported(string filename);
    }
}
