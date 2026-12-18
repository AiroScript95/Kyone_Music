using KyoneMusic.Models;

namespace KyoneMusic.Services
{
    public class OrdenacaoService(DatabaseService database)
    {
        protected DatabaseService _database = database;
        private static readonly Random _random = new Random();

        public List<Music> Ordenar(List<Music> lista, string criterio, bool ordemDesc)
        {
            if (lista == null) return [];

            return criterio switch
            {
                "Alfabetica" => ordemDesc
                    ? lista.OrderByDescending(m => m.Titulo).ThenBy(m => m.Caminho, StringComparer.OrdinalIgnoreCase).ToList()
                    : lista.OrderBy(m => m.Titulo).ThenBy(m => m.Caminho, StringComparer.OrdinalIgnoreCase).ToList(),
                "MaisRecente" => ordemDesc
                    ? lista.OrderByDescending(m => m.DataAdicionado).ThenBy(m => m.Caminho, StringComparer.OrdinalIgnoreCase).ToList()
                    : lista.OrderBy(m => m.DataAdicionado).ThenBy(m => m.Caminho, StringComparer.OrdinalIgnoreCase).ToList(),
                "MaisTocada" => ordemDesc
                    ? lista.OrderByDescending(m => m.VezesTocada).ThenBy(m => m.Caminho, StringComparer.OrdinalIgnoreCase).ToList()
                    : lista.OrderBy(m => m.VezesTocada).ThenBy(m => m.Caminho, StringComparer.OrdinalIgnoreCase).ToList(),
                "Duracao" => ordemDesc
                    ? lista.OrderByDescending(m => m.Duracao).ThenBy(m => m.Caminho, StringComparer.OrdinalIgnoreCase).ToList()
                    : lista.OrderBy(m => m.Duracao).ThenBy(m => m.Caminho, StringComparer.OrdinalIgnoreCase).ToList(),
                "Aleatorio" => Shuffle(lista),
                _ => lista
            };
        }

        public List<Music> OrdenarPlaylist(List<Music> lista, string criterio, bool ordemDesc)
        {
            if (lista == null) return [];

            return criterio switch
            {
                "Alfabetica" => ordemDesc
                    ? lista.OrderByDescending(m => m.Titulo).ThenBy(m => m.Caminho, StringComparer.OrdinalIgnoreCase).ToList()
                    : lista.OrderBy(m => m.Titulo).ThenBy(m => m.Caminho, StringComparer.OrdinalIgnoreCase).ToList(),
                "MaisRecente" => ordemDesc
                    ? lista.OrderByDescending(m => m.DataAdicionado).ThenBy(m => m.Caminho, StringComparer.OrdinalIgnoreCase).ToList()
                    : lista.OrderBy(m => m.DataAdicionado).ThenBy(m => m.Caminho, StringComparer.OrdinalIgnoreCase).ToList(),
                "MaisTocada" => ordemDesc
                    ? lista.OrderByDescending(m => m.VezesTocada).ThenBy(m => m.Caminho, StringComparer.OrdinalIgnoreCase).ToList()
                    : lista.OrderBy(m => m.VezesTocada).ThenBy(m => m.Caminho, StringComparer.OrdinalIgnoreCase).ToList(),
                "Duracao" => ordemDesc
                    ? lista.OrderByDescending(m => m.Duracao).ThenBy(m => m.Caminho, StringComparer.OrdinalIgnoreCase).ToList()
                    : lista.OrderBy(m => m.Duracao).ThenBy(m => m.Caminho, StringComparer.OrdinalIgnoreCase).ToList(),
                "Aleatorio" => Shuffle(lista),
                _ => lista
            };
        }

        private static List<T> Shuffle<T>(List<T> list)
        {
            var copy = list.ToList();
            for (int i = copy.Count - 1; i > 0; i--) {
                int j = _random.Next(i + 1);
                (copy[i], copy[j]) = (copy[j], copy[i]);
            }
            return copy;
        }
    }
}