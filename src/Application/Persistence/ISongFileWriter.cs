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
    /// <summary>Escribe canciones en un formato de archivo determinado.</summary>
    /// <typeparam name="T">Tipo que representa la canción en el formato de destino.</typeparam>
    public interface ISongFileWriter<in T> where T : ISongFile
    {
        /// <summary>Serializa la representación de la canción en la ruta indicada.</summary>
        /// <param name="filename">Ruta del archivo de destino.</param>
        /// <param name="sng">Representación de la canción que se guardará.</param>
        void Save(string filename, T sng);
        /// <summary>Devuelve la extensión que usa el formato de salida.</summary>
        string GetFileExtension();
        /// <summary>Devuelve el nombre con el que se presenta el formato al usuario.</summary>
        string GetFileTypeDescription();
    }
}