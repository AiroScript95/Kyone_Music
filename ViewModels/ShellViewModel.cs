using CommunityToolkit.Mvvm.Input;
using KyoneMusic.Helpers;
using KyoneMusic.Models;
using KyoneMusic.Services;
using KyoneMusic.ViewModels.ShellPages;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using static KyoneMusic.ViewModels.PlayerViewModel;

namespace KyoneMusic.ViewModels
{
    public partial class ShellViewModel : INotifyPropertyChanged
    {
        /* ESTADOS - (Campos/Propriedades) */
        protected DatabaseService _databaseService;
        public PlayerViewModel Player {
            get; set;
        }
        protected ConfiguracaoService configuracaoService;
        protected AudioPlayerService audio;
        private PlaylistsPageViewModel playlistPageViewModel;
        private readonly OrdenacaoService _ordenacaoService;
        private readonly BibliotecaService _biblioteca;
        public ObservableCollection<Music> Musicas { get; set; } = new();
        private Dictionary<string, Music> _porCaminho;
        private string _caminhoBackground = string.Empty;
        private const int MaxResultados = 2;
        private readonly DispatcherTimer _debounce;

        public string CaminhoBackground {
            get => _caminhoBackground;
            set {
                _caminhoBackground = value;
                OnPropertyChanged();
            }
        }

        private string _tema = string.Empty;

        public string Tema {
            get => _tema;
            set {
                _tema = value;
                OnPropertyChanged();
            }
        }

        private object? _currentPage;

        public object? CurrentPage {
            get => _currentPage;
            set {
                _currentPage = value;
                OnPropertyChanged();
            }
        }

        private string _border = string.Empty;

        public string Border {
            get => _border;
            set {
                _border = value;
                OnPropertyChanged();
            }
        }

        private string _formatoLista = "List";

        public string FormatoLista {
            get => _formatoLista;
            set {
                _formatoLista = value;
                OnPropertyChanged();
            }
        }

        private string _page = "MusicList";

        public string Page {
            get => _page;
            set {
                _page = value;
                OnPropertyChanged();
            }
        }

        public bool _mostrarImage = false;

        public bool MostrarImage {
            get => _mostrarImage;
            set {
                _mostrarImage = value;
                OnPropertyChanged();
            }
        }

        private bool _estaCarregandoMusicas;

        public bool EstaCarregandoMusicas {
            get => _estaCarregandoMusicas;
            set {
                _estaCarregandoMusicas = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<string> PastasEmFalta { get; } = new();

        private bool _mostrarAvisoPastas;

        public bool MostrarAvisoPastas {
            get => _mostrarAvisoPastas;
            set {
                _mostrarAvisoPastas = value;
                OnPropertyChanged();
            }
        }

        private bool _mostrarModalCriarPlaylist = false;

        public bool MostrarModalCriarPlaylist {
            get => _mostrarModalCriarPlaylist;
            set {
                _mostrarModalCriarPlaylist = value;
                OnPropertyChanged();
            }
        }

        private string _novaPlaylist = string.Empty;

        public string NovaPlaylist {
            get => _novaPlaylist;
            set {
                _novaPlaylist = value;
                OnPropertyChanged();
            }
        }

        private string _playlistParaExcluir = string.Empty;

        public string PlayListParaExcluir {
            get => _playlistParaExcluir;
            set {
                _playlistParaExcluir = value;
                OnPropertyChanged();
            }
        }

        private bool mostrarConfirmacaoExclusaoPlaylist;

        public bool MostrarConfirmacaoExclusaoPlaylist {
            get => mostrarConfirmacaoExclusaoPlaylist;
            set {
                mostrarConfirmacaoExclusaoPlaylist = value;
                OnPropertyChanged();
            }
        }

        private ObservableCollection<Music> _todasAsMusicas = new();

        public ObservableCollection<Music> TodasAsMusicas {
            get => _todasAsMusicas;
            set {
                _todasAsMusicas = value;
                OnPropertyChanged();
            }
        }

        private List<Music> _todasAsMusicasOriginal = new();
        private string _textoPesquisaAdicionar = string.Empty;

        public string TextoPesquisaAdicionar {
            get => _textoPesquisaAdicionar;
            set {
                _textoPesquisaAdicionar = value;
                OnPropertyChanged();
                AtualizarFiltroAdicionar();
            }
        }

        private string _textoPesquisa = string.Empty;

        public string TextoPesquisa {
            get => _textoPesquisa;
            set {
                _textoPesquisa = value;
                OnPropertyChanged();
                _debounce.Stop();
                _debounce.Start();
            }
        }

        private bool _pesquisaAberta;

        public bool PesquisaAberta {
            get => _pesquisaAberta;
            set {
                _pesquisaAberta = value;
                OnPropertyChanged();
            }
        }

        private ObservableCollection<Music> _resultadosMusica = new();

        public ObservableCollection<Music> ResultadosMusica {
            get => _resultadosMusica;
            private set {
                _resultadosMusica = value;
                OnPropertyChanged();
            }
        }

        private ObservableCollection<GrupoMusicas> _resultadosAlbuns = new();

        public ObservableCollection<GrupoMusicas> ResultadosAlbuns {
            get => _resultadosAlbuns;
            private set {
                _resultadosAlbuns = value;
                OnPropertyChanged();
            }
        }

        private ObservableCollection<GrupoMusicas> _resultadosArtistas = new();

        public ObservableCollection<GrupoMusicas> ResultadosArtistas {
            get => _resultadosArtistas;
            private set {
                _resultadosArtistas = value;
                OnPropertyChanged();
            }
        }

        private ObservableCollection<Playlist> _resultadosPlaylists = new();

        public ObservableCollection<Playlist> ResultadosPlaylists {
            get => _resultadosPlaylists;
            private set {
                _resultadosPlaylists = value;
                OnPropertyChanged();
            }
        }

        public Playlist? Playlist;

        private TextAlignment _align = TextAlignment.Left;

        public TextAlignment Align {
            get => _align;
            set {
                _align = value;
                OnPropertyChanged();
            }
        }

        private bool modoControleHorizontal = false;
        public bool ModoControleHorizontal {
            get => modoControleHorizontal;
            set {
                modoControleHorizontal = value;
                OnPropertyChanged();
            }
        }

        public bool _oculatarControles = false;

        public bool OcultarControles {
            get => _oculatarControles;
            set {
                _oculatarControles = value;
                OnPropertyChanged();
            }
        }

        public ShellViewModel()
        {
            Player = App.ServiceProvider.GetRequiredService<PlayerViewModel>();
            configuracaoService = App.ServiceProvider.GetRequiredService<ConfiguracaoService>();
            audio = App.ServiceProvider.GetRequiredService<AudioPlayerService>();
            _ordenacaoService = App.ServiceProvider.GetRequiredService<OrdenacaoService>();
            _biblioteca = App.ServiceProvider.GetRequiredService<BibliotecaService>();
            _databaseService = App.ServiceProvider.GetRequiredService<DatabaseService>();
            playlistPageViewModel = new(this);

            Configuracao config = configuracaoService.CarregarConfiguracao();
            CaminhoBackground = config.Background;
            MostrarImage = config.MostarImage;
            Border = config.BorderColor;
            FormatoLista = config.FormatoLista;
            ModoControleHorizontal = config.ModoControle == "Horizontal";
            if (ModoControleHorizontal) {
                OcultarControles = true;
            }
            else {
                OcultarControles = false;
            }

            _biblioteca.PastasEmFalta += OnPastasEmFalta;
            _biblioteca.BibliotecaCarregada += OnBibliotecaCarregada;

            _ = CarregarBiblioteca(config.RotaMusica);

            CurrentPage = new MusicListPageViewModel(this);

            AplicarMascote(config.Theme);
            audio.AplicarDispositivoGuardado(config.DispositivoNome, config.DispositivoDriver);
            _porCaminho = _biblioteca.Musicas.ToDictionary(m => m.Caminho, StringComparer.OrdinalIgnoreCase);
            var candidatas = _biblioteca.Musicas.Where(m => !Musicas.Any(x => x.Caminho == m.Caminho));
            _todasAsMusicasOriginal = _ordenacaoService.Ordenar(candidatas.ToList(), "Alfabetica", false);
            TodasAsMusicas = new ObservableCollection<Music>(_todasAsMusicasOriginal);
            _debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _debounce.Tick += (s, e) =>
            {
                _debounce.Stop();
                _ = Pesquisar();
            };
        }

        /* METODOS */

        private async Task CarregarBiblioteca(List<string> rotaMusica)
        {
            EstaCarregandoMusicas = true;
            try {
                await _biblioteca.GarantirBibliotecaCarregadaAsync(rotaMusica);
            }
            catch (Exception ex) {
                System.Diagnostics.Debug.WriteLine($"Erro em CarregarBiblioteca: {ex}");
            }
            finally {
                EstaCarregandoMusicas = false;
            }
        }

        private void OnBibliotecaCarregada()
        {
            if (!Player.AbertoPorFicheiro)
                Player.RestaurarUltimaMusica();
        }

        private async void OnPastasEmFalta(List<string> pastas)
        {
            if (pastas.Count == 0) {
                MostrarAvisoPastas = false;
                return;
            }
            MostrarAvisoPastas = true;
            await Task.Delay(1000);
            foreach (string p in pastas) {
                string texto = TextoHelper.Texto("Str_PastasEmFalta", p);
                await Task.Delay(500);
                PastasEmFalta.Add(texto);
            }
        }

        public void AplicarMascote(string tema)
        {
            string caminhoMascote = tema switch
            {
                "Yoru" => "/Resources/Mascotes/yoru.svg",
                "Yako" => "/Resources/Mascotes/yako.svg",
                "Asa" => "/Resources/Mascotes/asa.svg",
                "Zenko" => "/Resources/Mascotes/zenko.svg",
                "Nogitsune" => "/Resources/Mascotes/nogitsune.svg",
                _ => "/Resources/Mascotes/asa.svg"
            };
            Tema = caminhoMascote;
        }

        /* RELAYCOMMANDS */

        [RelayCommand]
        public void AlternarControles()
        {
            OcultarControles = !OcultarControles;
        }

        [RelayCommand]
        private void IrParaMusicas()
        {
            Page = "MusicList";
            CurrentPage = new MusicListPageViewModel(this);
        }

        [RelayCommand]
        private void IrParaPlaylist()
        {
            Page = "Playlist";
            CurrentPage = new PlaylistsPageViewModel(this);
        }

        [RelayCommand]
        private void IrParaConfiguracoes()
        {
            Page = "Config";
            CurrentPage = new ConfiguracoesPageViewModel(this);
        }

        [RelayCommand]
        private void IrParaArtistas()
        {
            Page = "Artistas";
            CurrentPage = new ArtistasPageViewModel(this);
        }

        [RelayCommand]
        private void IrParaAlbuns()
        {
            Page = "Albuns";
            CurrentPage = new AlbunsPageViewModel(this);
        }

        [RelayCommand]
        private void AbrirFavoritos()
        {
            Playlist? favoritos = _databaseService.ListarPlaylists().FirstOrDefault(p => p.Name == "Favoritos");
            if (favoritos == null)
                return;
            PlaylistDetailPageViewModel detalhe = new(this, () => new PlaylistsPageViewModel(this));
            detalhe.Carregar(favoritos);
            Page = "Favoritos";
            CurrentPage = detalhe;
        }

        [RelayCommand]
        private void FecharAvisoPastas()
        {
            PastasEmFalta.Clear();
            MostrarAvisoPastas = false;
        }

        [RelayCommand]
        private void CriarPlaylist()
        {
            if (string.IsNullOrWhiteSpace(NovaPlaylist))
                return;

            _databaseService.CriarPlaylist(NovaPlaylist);

            List<Playlist> atualizadas = _databaseService.ListarPlaylists();
            playlistPageViewModel.Playlists.Clear();
            playlistPageViewModel.Playlists.Add(playlistPageViewModel.PlaylistLetras());
            foreach (Playlist p in atualizadas) {
                playlistPageViewModel.Playlists.Add(playlistPageViewModel.CarregarComCapa(p, _porCaminho));
            }

            NovaPlaylist = string.Empty;
            MostrarModalCriarPlaylist = false;

            if (CurrentPage is PlaylistsPageViewModel)
                CurrentPage = new PlaylistsPageViewModel(this);
        }

        [RelayCommand]
        private void FecharModal()
        {
            NovaPlaylist = string.Empty;
            MostrarModalCriarPlaylist = false;
        }

        private void RemoverPlaylist(Playlist playlist)
        {
            // Impede apagar a playlist de sistema
            if (playlist.Name == "Favoritos")
                return;

            _databaseService.RemoverPlaylist(playlist.Id);
            PlaylistComCapa? item = playlistPageViewModel.Playlists.FirstOrDefault(p => p.Playlist.Id == playlist.Id);
            if (item != null)
                playlistPageViewModel.Playlists.Remove(item);

            if (CurrentPage is PlaylistsPageViewModel)
                CurrentPage = new PlaylistsPageViewModel(this);
        }

        [RelayCommand]
        private void ConfirmarExclusaoPlaylist()
        {
            if (Playlist != null)
                RemoverPlaylist(Playlist);
            MostrarConfirmacaoExclusaoPlaylist = false;
            Playlist = null;
        }

        [RelayCommand]
        private void CancelarExclusaoPlaylist()
        {
            MostrarConfirmacaoExclusaoPlaylist = false;
            Playlist = null;
        }

        private void AtualizarFiltroAdicionar()
        {
            if (string.IsNullOrWhiteSpace(TextoPesquisaAdicionar)) {
                TodasAsMusicas = new ObservableCollection<Music>(_todasAsMusicasOriginal);
                return;
            }

            var termo = TextoPesquisaAdicionar.Trim();
            var filtradas = _todasAsMusicasOriginal.Where(m =>
                                                                                                                                                                ( m.Titulo?.Contains(termo, StringComparison.OrdinalIgnoreCase) ?? false ) ||
                                                                                                                                                                ( m.Artista?.Contains(termo, StringComparison.OrdinalIgnoreCase) ?? false ) ||
                                                                                                                                                                ( m.Album?.Contains(termo, StringComparison.OrdinalIgnoreCase) ?? false ));

            TodasAsMusicas = new ObservableCollection<Music>(filtradas);
        }

        private async Task Pesquisar()
        {
            string termo = TextoPesquisa.Trim();
            if (termo.Length == 0 || _biblioteca.Musicas.Count == 0) {
                ResultadosMusica = new();
                ResultadosAlbuns = new();
                ResultadosArtistas = new();
                ResultadosPlaylists = new();
                return;
            }

            var grupos = App.ServiceProvider.GetRequiredService<GruposService>();
            var albuns = await grupos.ObterAlbunsAsync();
            var artistas = await grupos.ObterArtistasAsync();

            if (termo != TextoPesquisa.Trim())
                return;

            var musicasEncontradas = _biblioteca.Musicas.ToList().Where(m =>
                ( m.Titulo?.Contains(termo, StringComparison.OrdinalIgnoreCase) ?? false ) ||
                ( m.Artista?.Contains(termo, StringComparison.OrdinalIgnoreCase) ?? false ) ||
                ( m.Album?.Contains(termo, StringComparison.OrdinalIgnoreCase) ?? false ))
                .Take(MaxResultados);

            var albunsEncontrados = albuns.Where(g => g.Nome?.Contains(termo, StringComparison.OrdinalIgnoreCase) ?? false)
                .Take(MaxResultados);

            var artistasEncontrados = artistas.Where(g => g.Nome?.Contains(termo, StringComparison.OrdinalIgnoreCase) ?? false)
                .Take(MaxResultados);

            var playlistsEncontradas = _databaseService.ListarPlaylists().Where(p => p.Name?.Contains(termo, StringComparison.OrdinalIgnoreCase) ?? false)
                .Take(MaxResultados);

            ResultadosMusica = new ObservableCollection<Music>(musicasEncontradas);
            ResultadosAlbuns = new ObservableCollection<GrupoMusicas>(albunsEncontrados);
            ResultadosArtistas = new ObservableCollection<GrupoMusicas>(artistasEncontrados);
            ResultadosPlaylists = new ObservableCollection<Playlist>(playlistsEncontradas);
        }

        public void FecharPesquisa()
        {
            PesquisaAberta = false;
            TextoPesquisa = string.Empty;
        }

        [RelayCommand]
        private void TocarResultado(Music musica)
        {
            Player.TocarMusica(musica, _biblioteca.Musicas.ToList());
            TextoPesquisa = string.Empty;
        }

        [RelayCommand]
        private void AbrirAlbum(GrupoMusicas grupo)
        {
            GrupoDetailPageViewModel detalhe = new(this, () => new AlbunsPageViewModel(this), false);
            detalhe.Carregar(grupo);
            CurrentPage = detalhe;
            TextoPesquisa = string.Empty;
        }

        [RelayCommand]
        private void AbrirArtista(GrupoMusicas grupo)
        {
            GrupoDetailPageViewModel detalhe = new(this, () => new ArtistasPageViewModel(this), true);
            detalhe.Carregar(grupo);
            CurrentPage = detalhe;
            TextoPesquisa = string.Empty;
        }

        [RelayCommand]
        private void AbrirPlaylist(Playlist playlist)
        {
            PlaylistDetailPageViewModel detalhe = new(this, () => new PlaylistsPageViewModel(this));
            detalhe.Carregar(playlist);
            CurrentPage = detalhe;
            TextoPesquisa = string.Empty;
        }

        [RelayCommand]
        public void AbrirPesquisa()
        {
            PesquisaAberta = true;
        }

        [RelayCommand]
        private void ResultadosEncontrados()
        {
            string termo = TextoPesquisa;
            CurrentPage = new SearchResultPageViewModel(this, termo);
            Player.MostrarLetra = false;
            TextoPesquisa = string.Empty;
            PesquisaAberta = false;
        }

        [RelayCommand]
        private void AlternarAlinhamento()
        {
            Align = Align switch
            {
                TextAlignment.Left => TextAlignment.Center,
                TextAlignment.Center => TextAlignment.Right,
                _ => TextAlignment.Left
            };
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}