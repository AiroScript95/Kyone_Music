using System.ComponentModel;
using System.Runtime.CompilerServices;
using KyoneMusic.Helpers;

namespace KyoneMusic.Models
{
    public class GrupoMusicas : INotifyPropertyChanged
    {
        private string nome = "";
        public string Nome {
            get => nome;
            set {
                nome = value;
                OnPropertyChanged();
            }
        }

        private byte[]? capa;
        public byte[]? Capa {
            get => capa;
            set {
                capa = value;
                OnPropertyChanged();
            }
        }

        private List<string> listaMusicas = new();
        public List<string> ListaMusicas {
            get => listaMusicas;
            set {
                listaMusicas = value;
                OnPropertyChanged();
            }
        }

        private List<Music> musicas = new();
        public List<Music> Musicas {
            get => musicas;
            set {
                musicas = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(NumMusicas));
            }
        }

        public string NumMusicas => TextoHelper.Texto("Str_NumMusicas", Musicas.Count.ToString());

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}