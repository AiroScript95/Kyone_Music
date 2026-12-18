using KyoneMusic.Models;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace KyoneMusic.Services
{
    public class M3uService
    {
        // .m3u8 = UTF-8; sem BOM para outros players não estranharem o início do ficheiro
        private static readonly UTF8Encoding Utf8SemBom = new(false);

        // a fila tem sempre o mesmo ficheiro, por isso o serviço é que sabe onde está
        private static readonly string CaminhoFila = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Kyone Music", "Music", "queue.m3u8");

        public bool GuardarFila(IEnumerable<Music> fila) => Guardar(fila, CaminhoFila);

        public bool Guardar(IEnumerable<Music> musicas, string destino, bool caminhosRelativos = false)
        {
            ArgumentNullException.ThrowIfNull(musicas);
            ArgumentException.ThrowIfNullOrWhiteSpace(destino);

            try {
                string destinoCompleto = Path.GetFullPath(destino);
                string pastaDestino = Path.GetDirectoryName(destinoCompleto)!;
                Directory.CreateDirectory(pastaDestino);

                List<string> linhas = new() { "#EXTM3U" };

                foreach (Music musica in musicas) {
                    int segundos = (int)Math.Round(musica.Duracao.TotalSeconds);
                    linhas.Add($"#EXTINF:{segundos},{Limpar(musica.Artista)} - {Limpar(musica.Titulo)}");

                    // GetRelativePath devolve o caminho completo se estiver noutra unidade
                    linhas.Add(caminhosRelativos
                        ? Path.GetRelativePath(pastaDestino, musica.Caminho)
                        : musica.Caminho);
                }

                string caminhoTemp = destinoCompleto + ".tmp";
                File.WriteAllLines(caminhoTemp, linhas, Utf8SemBom);

                if (File.Exists(destinoCompleto))
                    File.Replace(caminhoTemp, destinoCompleto, null);
                else
                    File.Move(caminhoTemp, destinoCompleto);

                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) {
                Debug.WriteLine($"Erro ao guardar M3U: {ex.Message}");
                return false;
            }
        }

        // Devolve caminhos completos, pela ordem do ficheiro (repetidos incluídos)
        public List<string> Carregar()
        {
            List<string> caminhos = new();

            try {
                string origemCompleta = Path.GetFullPath(CaminhoFila);
                if (!File.Exists(origemCompleta)) return caminhos;

                string pastaBase = Path.GetDirectoryName(origemCompleta)!;

                foreach (string linha in File.ReadLines(origemCompleta)) {
                    string texto = linha.Trim();
                    if (texto.Length == 0 || texto[0] == '#') continue;

                    // caminhos relativos resolvem-se a partir da pasta do .m3u8
                    caminhos.Add(Path.GetFullPath(texto, pastaBase));
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) {
                Debug.WriteLine($"Erro ao ler M3U: {ex.Message}");
            }

            return caminhos;
        }

        private static string Limpar(string? texto)
        {
            return ( texto ?? string.Empty ).Replace('\r', ' ').Replace('\n', ' ').Trim();
        }
    }
}