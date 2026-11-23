using Presentador.Model;

namespace Presentador.Persistence.Setlists;

public sealed class FileSetlistStore : ISetlistStore
{
    public Setlist Read(string path) => new SetlistReader().read(path);

    public void Write(string path, Setlist setlist) => new SetlistWriter().Write(path, setlist);
}
