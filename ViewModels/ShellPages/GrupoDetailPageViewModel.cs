using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using KyoneMusic.Models;
using KyoneMusic.Helpers;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using KyoneMusic.Services;
using CommunityToolkit.Mvvm.Messaging;
using System.Windows;

namespace KyoneMusic.ViewModels.ShellPages
{
    public partial class GrupoDetailPageViewModel : INotifyPropertyChanged
    {
        public ShellViewModel Shell { get; set; }
        private readonly Func<object> _voltarPara;
        public PlayerViewModel PlayerViewModel { get; }
        private string _nomeGrupo = "";

        public bool IsCircular { get; set; }

        public ObservableCollection<Music> Musicas { get; } = new();

        private string _nome = "";

        public string Nome {
            get => _nome;
            private set { _nome = value; OnPropertyChanged(); }
        }

        private byte[]? _capa;

        //private Func<AlbunsPageViewModel> value;

        public byte[]? Capa {
            get => _capa;
            private set { _capa = value; OnPropertyChanged(); }
        }

        public string NumMusicas => TextoHelper.Texto("Str_NumMusicas", Musicas.Count.ToString());

        public string DuracaoTotalFormatada {
            get {
                var totalSegundos = Musicas.Sum(m => ( m.Duracao.TotalSeconds )); // supondo que existe esse campo em segundos
                var ts = TimeSpan.FromSeconds(totalSegundos);
                return ts.TotalHours >= 1 ? TextoHelper.Texto("Str_DuracaoHorasMin", (int)ts.TotalHours, ts.Minutes) : TextoHelper.Texto("Str_DuracaoMin", ts.Minutes);
            }
        }

        public GrupoDetailPageViewModel(ShellViewModel shell, Func<object> voltarPara, bool isCircular)
        {
            Shell = shell;
            PlayerViewModel = App.ServiceProvider.GetRequiredService<PlayerViewModel>();
            _voltarPara = voltarPara;
            IsCircular = isCircular;

            Musicas.CollectionChanged += (s, e) =>
            {
                OnPropertyChanged(nameof(NumMusicas));
                OnPropertyChanged(nameof(DuracaoTotalFormatada));
            };

            WeakReferenceMessenger.Default.Register<BibliotecaAlteradaMessage>(this, (r, m) =>
            {
                var vm = (GrupoDetailPageViewModel)r;
                Application.Current.Dispatcher.InvokeAsync(vm.Recarregar);
            });
        }

        public void Carregar(GrupoMusicas grupo)
        {
            _nomeGrupo = grupo.Nome;
            Nome = TextoHelper.NormalizarTexto(grupo.Nome);
            Capa = grupo.Capa;
            Musicas.Clear();
            foreach (Music m in grupo.Musicas) Musicas.Add(m);
        }

        private async Task Recarregar()
        {
            if (!ReferenceEquals(Shell.CurrentPage, this)) return;
            var servico = App.ServiceProvider.GetRequiredService<GruposService>();
            servico.Invalidar();

            var grupos = IsCircular
                ? await servico.ObterArtistasAsync()
                : await servico.ObterAlbunsAsync();

            var grupo = grupos.FirstOrDefault(g => g.Nome == _nomeGrupo);

            if (grupo == null || grupo.Musicas.Count == 0) {
                Voltar();
                return;
            }

            var existentes = grupo.Musicas.Select(x => x.Caminho).ToHashSet();

            for (int i = Musicas.Count - 1; i >= 0; i--)
                if (!existentes.Contains(Musicas[i].Caminho))
                    Musicas.RemoveAt(i);

            Capa = grupo.Capa;
        }

        public void TocarMusica(Music musica, List<Music>? lista = null)
            => PlayerViewModel.TocarMusica(musica, lista ?? Musicas.ToList());

        [RelayCommand]
        private void TocarOrdemAleatorio()
        {
            if (Musicas.Count == 0) return;

            Music[] embaralhada = Musicas.ToArray();
            Random.Shared.Shuffle(embaralhada);
            PlayerViewModel.TocarMusica(embaralhada[0], embaralhada.ToList());
        }

        [RelayCommand]
        private void TocarLista()
        {
            PlayerViewModel.TocarMusica(Musicas[0], Musicas.ToList());
        }

        [RelayCommand]
        private void Voltar() => Shell.CurrentPage = _voltarPara();


        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = "")
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    }
}