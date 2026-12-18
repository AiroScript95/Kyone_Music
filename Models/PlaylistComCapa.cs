using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace KyoneMusic.Models
{
    public class PlaylistComCapa : INotifyPropertyChanged
    {
        private Playlist playlist;
        public Playlist Playlist {
            get => playlist;
            set {
                playlist = value;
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

        private List<string> listaMusicas;
        public List<string> ListaMusicas {
            get => listaMusicas;
            set {
                listaMusicas = value;
                OnPropertyChanged();
            }
        }

        private bool menuOpen;
        public bool MenuOpen {
            get => menuOpen;
            set {
                menuOpen = value;
                OnPropertyChanged();
            }
        }

        public PlaylistComCapa(Playlist playlist, byte[]? capa, List<string> listaMusicas, bool menuOpen)
        {
            this.playlist = playlist;
            this.capa = capa;
            this.listaMusicas = listaMusicas;
            this.menuOpen = menuOpen;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}