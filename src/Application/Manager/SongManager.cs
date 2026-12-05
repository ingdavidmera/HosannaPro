/*
 *   HosannaPro
 *   The open source lyrics and image projection software for churches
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

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Presentador.Model.Song;
using Presentador.Persistence;
using Presentador.Util;

namespace Presentador.Manager
{
    /// <summary>
    ///     Holds a list of all songs and provides
    ///     searching in the songlist
    /// </summary>
    public class SongManager
    {
        private readonly ISongFiles _files;
        private readonly Action<string, Exception> _reportError;

        /// <summary>
        ///     The constructor
        /// </summary>
        public SongManager(string songDirPath, ISongFiles files, Action<string, Exception> reportError = null)
        {
            _files = files;
            _reportError = reportError;
            CurrentPartNr = -1;
            CurrentSlideNr = -1;
            SongDirPath = songDirPath;
            SongList = new Dictionary<string, SongItem>();
        }

        /// <summary>
        ///     List of all availabe songs
        /// </summary>
        public Dictionary<string, SongItem> SongList { get; protected set; }

        public IReadOnlyList<SongLoadFailure> LoadFailures { get; private set; } = [];

        /// <summary>
        ///     Gets or sets the current song object
        /// </summary>
        public SongItem CurrentSong { get; set; }

        /// <summary>
        ///     Gets or sets the current part number
        /// </summary>
        public int CurrentPartNr { get; set; }

        /// <summary>
        ///     Gets or sets the current slide number
        /// </summary>
        public int CurrentSlideNr { get; set; }

        /// <summary>
        ///     Path to the song root directory
        /// </summary>
        public string SongDirPath { get; set; }

        /// <summary>
        ///     Gets the current slide
        /// </summary>
        public SongSlide GetCurrentSlide()
        {
            return CurrentSong.Song.Parts[CurrentPartNr].Slides[CurrentSlideNr];
        }

        /// <summary>
        ///     Reloads all songs from the song direcory
        ///     specified in the application settings
        /// </summary>
        public void Reload()
        {
            var songPaths = _files.List(SongDirPath);
            var cnt = songPaths.Count;

            // Load songs into list
            var i = 0;
            var songs = new Dictionary<string, SongItem>();
            var failures = new List<SongLoadFailure>();
            foreach (var path in songPaths)
            {
                try
                {
                    var plugin = _files.Resolve(path);
                    var song = plugin.Load(path);
                    var si = new SongItem
                    {
                        Plugin = plugin,
                        Filename = path,
                        Song = song,
                        SearchText = SongSearchUtil.GetSearchableSongText(song)
                    };
                    songs.Add(path, si);
                    if (i % 25 == 0)
                    {
                        var e = new SongLoadEventArgs(i, cnt);
                        if (SongLoaded != null)
                        {
                            SongLoaded(e);
                        }
                    }
                    i++;
                }
                catch (Exception e)
                {
                    failures.Add(new SongLoadFailure(path, e.Message));
                    _reportError?.Invoke("No se pudo cargar la canción " + path, e);
                }
            }
            SongList = songs;
            LoadFailures = failures.AsReadOnly();
        }

        /// <summary>
        ///     Returns the list id of the song with specified title
        /// </summary>
        /// <param name="title">The title of the song</param>
        /// <returns>Returns the position in the songlist</returns>
        public string GetKeyByTitle(string title)
        {
            return (from kvp in SongList where kvp.Value.Song.Title == title select kvp.Key).FirstOrDefault();
        }

        /// <summary>
        ///     Reloads the given song
        /// </summary>
        /// <param name="si">Path to the song file</param>
        public void ReloadSongItem(SongItem si)
        {
            if (si != null)
            {
                try
                {
                    var song = si.Plugin.Load(si.Filename);
                    si.Song = song;
                    si.SearchText = SongSearchUtil.GetSearchableSongText(song);
                }
                catch (Exception e)
                {
                    _reportError?.Invoke("No se pudo cargar la canción " + si.Filename, e);
                }
            }
        }

        /// <summary>
        ///     Gets the song with the specified path
        /// </summary>
        /// <param name="path">Path to the song file</param>
        public SongItem GetSongItemByPath(string path)
        {
            if (!string.IsNullOrEmpty(path))
            {
                return (from kvp in SongList where string.Compare(Path.GetFullPath(kvp.Value.Filename).TrimEnd('\\'), Path.GetFullPath(path).TrimEnd('\\'), StringComparison.InvariantCultureIgnoreCase) == 0 select kvp.Value).FirstOrDefault();
            }
            return null;
        }

        /// <summary>
        ///     Search the songlist for a given pattern and returns the matching songs
        /// </summary>
        /// <param name="needle">The search pattern</param>
        /// <param name="searchMode">
        ///     If set to 1, the sogtext is also searched for the pattern. If set to 0, only the song title
        ///     will be used
        /// </param>
        /// <returns>Returns a list of matches songs</returns>
        public Dictionary<string, SongItem> GetSearchResults(string needle, SongSearchMode searchMode)
        {
            var query = SongSearchUtil.PrepareSearchText(needle);
            if (query.Length == 0)
                return new Dictionary<string, SongItem>(SongList);

            var terms = query.Split(' ');
            return SongList.Where(entry =>
            {
                var title = SongSearchUtil.PrepareSearchText(entry.Value.Song.Title);
                return terms.All(term => SongSearchUtil.ContainsSearchText(title, term)) ||
                       (searchMode == SongSearchMode.TitleAndText && SongSearchUtil.ContainsSearchText(entry.Value.SearchText, query));
            }).ToDictionary(entry => entry.Key, entry => entry.Value);
        }

        /// <summary>
        ///     Saves the currently active song
        /// </summary>
        public void SaveCurrentSong()
        {
            if (CurrentSong == null) return;

            if (CurrentSong.Plugin.IsWritingSupported())
            {
                _files.Save(CurrentSong.Song, CurrentSong.Filename, CurrentSong.Plugin);
            }
            else
            {
                throw new Exception("No se puede guardar el archivo " + CurrentSong.Filename +
                                    " con este formato.");
            }
        }

        /// <summary>
        ///     Save song identified by key
        /// </summary>
        /// <param name="key"></param>
        public void SaveSong(string key)
        {
            if (!SongList.ContainsKey(key))
            {
                return;
            }
            var item = SongList[key];
            if (item.Plugin.IsWritingSupported())
            {
                _files.Save(item.Song, item.Filename, item.Plugin);
                item.SearchText = SongSearchUtil.GetSearchableSongText(item.Song);
            }
            else
            {
                throw new Exception("No se puede guardar el archivo " + item.Filename +
                                    " con este formato.");
            }
        }

        #region Events

        public delegate void SongLoad(SongLoadEventArgs e);

        public event SongLoad SongLoaded;

        public class SongLoadEventArgs : EventArgs
        {
            public SongLoadEventArgs(int number, int total)
            {
                Number = number;
                Total = total;
            }

            public int Number { get; set; }
            public int Total { get; set; }
        }

        #endregion Events
    }
}
