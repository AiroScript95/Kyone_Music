using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace KyoneMusic.Models
{
    public class Playlist : INotifyPropertyChanged
    {
        public int Id { get; set; }
        public const int IdComLetra = -2;

        private string name = string.Empty;
        public string Name {
            get => name;
            set {
                name = value;
                OnPropertyChanged();
            }
        }

        private DateTime dataCriacao;
        public DateTime DataCriacao {
            get => dataCriacao;
            set {
                dataCriacao = value;
                OnPropertyChanged();
            }
        }

        private List<Music> musics = new List<Music>();
        public List<Music> Musics {
            get => musics;
            set {
                musics = value;
                OnPropertyChanged();
            }
        }

        private string ordem = "Manual";
        public string Ordem {
            get => ordem;
            set {
                ordem = value;
                OnPropertyChanged();
            }
        }

        private bool direcao = false;
        public bool Direcao {
            get => direcao;
            set {
                direcao = value;
                OnPropertyChanged();
            }
        }

        private string numMusicas = string.Empty;
        public string NumMusicas {
            get => numMusicas;
            set {
                numMusicas = value;
                OnPropertyChanged();
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}