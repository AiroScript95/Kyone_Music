using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using KyoneMusic.Helpers;
using KyoneMusic.Models;
using KyoneMusic.Services;
using KyoneMusic.Views;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Threading;
using Windows.Devices.Radios;

namespace KyoneMusic.ViewModels
{
    public record GostoAlteradoMessage(Music Musica);

    public class BibliotecaAlteradaMessage;

    public partial class PlayerViewModel : INotifyPropertyChanged, IDisposable
    {
        /* ESTADOS - (Campos/Propriedades) */
        public ObservableCollection<Music> Musicas => BibliotecaService.Musicas;
        public ObservableCollection<BandaEqualizador> Bandas { get; set; } = new();
        public DatabaseService DatabaseService {
            get; set;
        }
        public M3uService m3UService {
            get; set;
        }
        public BibliotecaService BibliotecaService {
            get; set;
        }
        protected ConfiguracaoService configuracaoService;
        protected AudioPlayerService audioPlayerService;
        private Configuracao config = new();
        private DispatcherTimer _timer;
        private List<Music>? _listaEmbaralhada = null;
        public ObservableCollection<PresetEqualizador> Presets { get; set; } = new();
        public ObservableCollection<Playlist> PlaylistsDisponiveis { get; } = new();
        public ObservableCollection<Music> Fila { get; } = new();
        public List<Music> ListaAtual { get; set; } = new List<Music>();
        private static readonly double[] _opcoesTimerSono = { 0, 5, 10, 15, 30, 45, 60 };

        private TimeSpan _duracaoTimerSono;
        private Stopwatch? _cronometroSono;
        private bool _timerSonoAtivo;
        private string _tempoSonoRestante = "00:00";

        public bool TimerSonoAtivo {
            get => _timerSonoAtivo;
            private set {
                if (_timerSonoAtivo == value) {
                    return;
                }
                _timerSonoAtivo = value;
                OnPropertyChanged();
            }
        }

        public string TempoSonoRestante {
            get => _tempoSonoRestante;
            private set {
                if (_tempoSonoRestante == value) {
                    return;
                }
                _tempoSonoRestante = value;
                OnPropertyChanged();
            }
        }

        private int _timerSonoIndice;

        public int TimerSonoIndice {
            get => _timerSonoIndice;
            set {
                if (value < 0 || value >= _opcoesTimerSono.Length) {
                    return;
                }
                if (_timerSonoIndice == value) {
                    return;
                }
                _timerSonoIndice = value;
                OnPropertyChanged(nameof(TimerSonoIndice));
                AplicarTimer(_opcoesTimerSono[value]);
            }
        }

        private int _quantidadeMusicaAtualNaBiblioteca;

        private uint _presetSelecionadoIndice;

        public uint PresetSelecionadoIndice {
            get => _presetSelecionadoIndice;
            set {
                _presetSelecionadoIndice = value;
                OnPropertyChanged();

                if (value == uint.MaxValue) {
                    return;
                }

                audioPlayerService.DefinirEqualizador((int)value);
                AtualizarBandasComPresetAtual();

                configuracaoService.AtualizarConfiguracao(config =>
                {
                    config.EqualizadorPreset = (int)value;
                    config.EqualizadorGanhosCustom = null;
                });
            }
        }

        private int _indiceEmbaralhado = -1;

        private double _progressoPercentual;

        public double ProgressoPercentual {
            get => _progressoPercentual;
            set {
                _progressoPercentual = value;
                OnPropertyChanged();
            }
        }

        private double _posicaoAtualMs;

        public double PosicaoAtualMs {
            get => _posicaoAtualMs;
            set {
                _posicaoAtualMs = value;
                OnPropertyChanged();
            }
        }

        private bool _estaArrastando;

        public bool EstaArrastando {
            get => _estaArrastando;
            set {
                _estaArrastando = value;
                OnPropertyChanged();
            }
        }

        private double _duracaoTotalMs = 100;

        public double DuracaoTotalMs {
            get => _duracaoTotalMs;
            set {
                _duracaoTotalMs = value;
                OnPropertyChanged();
            }
        }

        private long _posicaoRestaurar = 0;
        private long _duracaoRestaurar = 0;
        private bool _temPosicaoRestaurada = false;

        private string _tempoAtualFormatado = "00:00";

        public string TempoAtualFormatado {
            get => _tempoAtualFormatado;
            set {
                _tempoAtualFormatado = value;
                OnPropertyChanged();
            }
        }

        private string _tempoTotalFormatado = "00:00";

        public string TempoTotalFormatado {
            get => _tempoTotalFormatado;
            set {
                _tempoTotalFormatado = value;
                OnPropertyChanged();
            }
        }

        private Music? _musicaAtual;

        public Music? MusicaAtual {
            get => _musicaAtual;
            set {
                _musicaAtual = value;
                _quantidadeMusicaAtualNaBiblioteca = value == null ? 0 : Musicas.Count(m => string.Equals(m.Caminho, value.Caminho, StringComparison.OrdinalIgnoreCase));
                OnPropertyChanged();
            }
        }

        private bool _estaTocando;

        public bool EstaTocando {
            get => _estaTocando;
            set {
                _estaTocando = value;
                OnPropertyChanged();
            }
        }

        private bool _gostoAtual;

        public bool GostoAtual {
            get => _gostoAtual;
            set {
                _gostoAtual = value;
                OnPropertyChanged();
            }
        }

        public enum ModoRepeticao
        {
            Nenhum,
            Aleatorio,
            RepetirUma,
            RepetirLista
        }

        private ModoRepeticao _repeticao = ModoRepeticao.Nenhum;

        public ModoRepeticao Repeticao {
            get => _repeticao;
            set {
                _repeticao = value;
                OnPropertyChanged();
            }
        }

        protected Random _random = new Random();

        public bool TemLetra => LetraAtual?.Linhas.Count > 0;

        private bool _mostrarletra;

        public bool MostrarLetra {
            get => _mostrarletra;
            set {
                _mostrarletra = value;
                OnPropertyChanged();
            }
        }

        private Letra? _letraAtual;

        public Letra? LetraAtual {
            get => _letraAtual;
            set {
                if (_letraAtual == value)
                    return;

                _letraAtual = value;

                OnPropertyChanged();
                OnPropertyChanged(nameof(TemLetra));
                OnPropertyChanged(nameof(FonteTexto));
                OnPropertyChanged(nameof(FonteUrl));
                OnPropertyChanged(nameof(LetraEditada));
            }
        }

        private bool _scrollAutomaticoAtivo;

        public bool ScrollAutomaticoAtivo {
            get => _scrollAutomaticoAtivo;
            set {
                _scrollAutomaticoAtivo = value;
                OnPropertyChanged();
            }
        }

        private LinhaLetra? _linhaAtual;

        public LinhaLetra? LinhaAtual {
            get => _linhaAtual ?? ( LetraAtual?.Sincronizada == false ? LetraAtual.Linhas?.FirstOrDefault() : null );
            set {
                _linhaAtual = value;
                OnPropertyChanged();
            }
        }

        private bool _mostrarEqualizador;

        public bool MostrarEqualizador {
            get => _mostrarEqualizador;
            set {
                _mostrarEqualizador = value;
                OnPropertyChanged();
            }
        }

        private bool _carregando = false;
        private CancellationTokenSource? _letraCts;

        private bool mostrarConfirmacaoExclusao;

        public bool MostrarConfirmacaoExclusao {
            get => mostrarConfirmacaoExclusao;
            set {
                mostrarConfirmacaoExclusao = value;
                OnPropertyChanged();
            }
        }

        private bool mostrarFila = false;

        public bool MostrarFila {
            get => mostrarFila;
            set {
                mostrarFila = value;
                OnPropertyChanged();
            }
        }

        private Music MusicaParaExcluir = null!;
        public bool AbertoPorFicheiro {
            get; set;
        }

        private string? FonteNome => LetraAtual == null ? null : FontesLetraInfo.Obter(LetraAtual.Fonte).Nome;
        public string? FonteTexto => FonteNome == null ? null : TextoHelper.Texto("Str_LetraFonte", FonteNome);
        public string? FonteUrl => LetraAtual == null ? null : FontesLetraInfo.Obter(LetraAtual.Fonte).Url;
        public bool LetraEditada => LetraAtual?.Editada ?? false;

        private bool _aCarregar;
        private DispositivoAudio? _dispositivoSelecionado;
        public List<DispositivoAudio> DispositivoAudios { get; private set; } = new();

        public DispositivoAudio? DispositivoSelecionado {
            get => _dispositivoSelecionado;
            set {
                if (_dispositivoSelecionado == value) {
                    return;
                }
                var anterior = _dispositivoSelecionado;
                _dispositivoSelecionado = value;
                OnPropertyChanged();

                if (_aCarregar || value == null) {
                    return;
                }

                if (audioPlayerService.DefinirDispositivo(value)) {
                    configuracaoService.AtualizarConfiguracao(config =>
                    {
                        config.DispositivoNome = value.Nome;
                        config.DispositivoDriver = value.Driver;
                    });
                }
                else {
                    _aCarregar = true;
                    _dispositivoSelecionado = anterior;
                    OnPropertyChanged();
                    _aCarregar = false;
                }
            }
        }

        private bool _aleatorio;

        public bool Aleatorio {
            get => _aleatorio;
            set {
                _aleatorio = value;
                OnPropertyChanged();
            }
        }

        public PlayerViewModel(AudioPlayerService _audioPlayerService)
        {
            audioPlayerService = _audioPlayerService;
            configuracaoService = App.ServiceProvider.GetRequiredService<ConfiguracaoService>();
            DatabaseService = App.ServiceProvider.GetRequiredService<DatabaseService>();
            BibliotecaService = App.ServiceProvider.GetRequiredService<BibliotecaService>();
            m3UService = App.ServiceProvider.GetRequiredService<M3uService>();
            BibliotecaService.Musicas.CollectionChanged += BibliotecaMusicas_CollectionChanged;

            config = configuracaoService.CarregarConfiguracao();

            Repeticao = config.ModoRepeticao switch
            {
                "RepetirUma" => ModoRepeticao.RepetirUma,
                "RepetirLista" or "Aleatorio" => ModoRepeticao.RepetirLista,
                _ => ModoRepeticao.Nenhum
            };
            Aleatorio = config.Aleatorio || config.ModoRepeticao == "Aleatorio";

            ScrollAutomaticoAtivo = config.ScrollAutomatico;
            foreach (var preset in audioPlayerService.CarregarPresets()) {
                Presets.Add(preset);
            }

            for (int i = 0; i < 10; i++) {
                var banda = new BandaEqualizador
                {
                    Indice = (uint)i,
                    Frequencia = (float)audioPlayerService._frequenciasBanda[i], // precisa existir/expor isto
                    Ganho = 0f
                };
                banda.OnGanhoAlterado += (idx, valor) =>
                  {
                      audioPlayerService.DefinirGanhoBanda(idx, valor);
                      configuracaoService.AtualizarConfiguracao(config =>
                      {
                          config.EqualizadorGanhosCustom ??= new float[10];
                          config.EqualizadorGanhosCustom[idx] = valor;
                          config.EqualizadorPreset = -1;
                      });
                  };
                Bandas.Add(banda);
            }

            if (config.EqualizadorGanhosCustom != null) {
                for (int i = 0; i < config.EqualizadorGanhosCustom.Length && i < Bandas.Count; i++) {
                    Bandas[i].AtualizarGanhoSemNotificar(config.EqualizadorGanhosCustom[i]);
                }
            }
            else if (config.EqualizadorPreset >= 0 && config.EqualizadorPreset < Presets.Count) {
                _presetSelecionadoIndice = (uint)config.EqualizadorPreset; // sem passar pelo setter, para não regravar config nem chamar DefinirEqualizador de novo (AudioPlayerService já aplicou isso no construtor dele)
                AtualizarBandasComPresetAtual();
            }

            audioPlayerService.MusicaTerminou += AudioPlayer_MusicaTerminou;
            audioPlayerService.ErroReproducao += AudioPlayer_ErroReproducao;
            audioPlayerService.PlaybackStarted += AudioPlayer_PlaybackStarted;

            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(500)
            };

            _timer.Tick += Timer_Tick;
            _timer.Start();

            CarregarDispositivos();
        }

        /* METODOS */

        public void Dispose()
        {
            if (_timer != null) {
                _timer.Tick -= Timer_Tick;
                _timer.Stop();
                _timer = null!;
            }

            if (audioPlayerService != null) {
                audioPlayerService.MusicaTerminou -= AudioPlayer_MusicaTerminou;
                audioPlayerService.ErroReproducao -= AudioPlayer_ErroReproducao;
                audioPlayerService.PlaybackStarted -= AudioPlayer_PlaybackStarted;
            }

            BibliotecaService.Musicas.CollectionChanged -= BibliotecaMusicas_CollectionChanged;
        }

        private void CarregarDispositivos()
        {
            _aCarregar = true;
            DispositivoAudios = audioPlayerService.ListarDispositivos();
            DispositivoSelecionado =
                DispositivoAudios.FirstOrDefault(d => d.Nome == config.DispositivoNome && d.Driver == ( config.DispositivoDriver ?? "" ))
                ?? DispositivoAudios.FirstOrDefault(d => d.Indice == 1);
            _aCarregar = false;
        }

        private void BibliotecaMusicas_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action is NotifyCollectionChangedAction.Remove or NotifyCollectionChangedAction.Reset) {
                WeakReferenceMessenger.Default.Send(new BibliotecaAlteradaMessage());
            }

            if (e.Action == NotifyCollectionChangedAction.Reset) {
                _quantidadeMusicaAtualNaBiblioteca = MusicaAtual == null
                ? 0
                : Musicas.Count(m => string.Equals(
                      m.Caminho,
                      MusicaAtual.Caminho,
                      StringComparison.OrdinalIgnoreCase));
                return;
            }

            if (MusicaAtual == null) {
                return;
            }

            if (e.OldItems != null) {
                foreach (Music musica in e.OldItems) {
                    if (string.Equals(musica.Caminho, MusicaAtual.Caminho, StringComparison.OrdinalIgnoreCase)) {
                        _quantidadeMusicaAtualNaBiblioteca = Math.Max(0, _quantidadeMusicaAtualNaBiblioteca - 1);
                    }
                }
            }

            if (e.NewItems != null) {
                foreach (Music musica in e.NewItems) {
                    if (string.Equals(musica.Caminho, MusicaAtual.Caminho, StringComparison.OrdinalIgnoreCase)) {
                        _quantidadeMusicaAtualNaBiblioteca++;
                    }
                }
            }
        }

        private void AudioPlayer_MusicaTerminou()
        {
            Music? musicaQueTerminou = MusicaAtual;
            if (musicaQueTerminou == null) {
                return;
            }

            InvokeOnUI(() =>
            {
                try {
                    bool aindaEhFaixaAtual = string.Equals(MusicaAtual?.Caminho, musicaQueTerminou.Caminho, StringComparison.OrdinalIgnoreCase);

                    if (aindaEhFaixaAtual) {
                        TocarProxima();
                    }

                    DatabaseService.IncrementarReproducoes(musicaQueTerminou.Caminho);
                    musicaQueTerminou.VezesTocada++;

                    if (config.OrdemMusicList == "MaisTocada") {
                        BibliotecaService.ReordenarMusicas();
                    }
                }
                catch (Exception ex) {
                    Debug.WriteLine(ex);
                }
            });
        }

        private void AudioPlayer_ErroReproducao()
        {
            InvokeOnUI(() =>
            {
                EstaTocando = false;
                MusicaAtual = null;
                DefinirCarregando(false);
            });
        }

        private void AudioPlayer_PlaybackStarted()
        {
            InvokeOnUI(() =>
            {
                EstaTocando = true;
                DefinirCarregando(false);
            });
            _ = CarregarLetraAtual();
            _ = AplicarPosicaoRestauradaQuandoProntoAsync();
        }

        private async Task AplicarPosicaoRestauradaQuandoProntoAsync()
        {
            try {
                const int intervaloMs = 100;
                const int timeoutMs = 3000;
                int waited = 0;

                while (waited < timeoutMs) {
                    long dur = 0;
                    try {
                        dur = audioPlayerService.ObterDuracaoTotal();
                    }
                    catch { dur = 0; }

                    if (dur > 0) {
                        break;
                    }

                    await Task.Delay(intervaloMs).ConfigureAwait(false);
                    waited += intervaloMs;
                }

                if (_temPosicaoRestaurada && _posicaoRestaurar > 0) {
                    // limita a posição para não exceder a duração conhecida
                    long duracao = 0;
                    try {
                        duracao = audioPlayerService.ObterDuracaoTotal();
                    }
                    catch { duracao = 0; }

                    long posParaAplicar = _posicaoRestaurar;
                    if (duracao > 0 && posParaAplicar >= duracao) {
                        posParaAplicar = Math.Max(0, duracao - 1000); // ajusta 1s antes do fim
                    }

                    // aplicar no thread da UI
                    InvokeOnUI(() =>
                    {
                        try {
                            audioPlayerService.RetomarAudio();
                            DefinirPosicaoManual(posParaAplicar);

                            long pos = Math.Max(0, audioPlayerService.ObterPosicaoAtual());
                            long dur = Math.Max(0, audioPlayerService.ObterDuracaoTotal());

                            PosicaoAtualMs = pos;
                            DuracaoTotalMs = dur;
                            TempoAtualFormatado = FormatarTempo(pos);
                            TempoTotalFormatado = dur > 0 ? FormatarTempo(dur) : "00:00";
                            ProgressoPercentual = ( dur > 0 ) ? (double)pos / dur * 100 : 0;
                        }
                        catch { }
                    });

                    // limpa flags
                    _posicaoRestaurar = 0;
                    _temPosicaoRestaurada = false;
                }

                InvokeOnUI(() =>
                {
                    if (MusicaAtual != null) {
                        try {
                            var cfg = configuracaoService.CarregarConfiguracao();
                            cfg.UltimaMusica = new UltimaMusicaInfo
                            {
                                Caminho = MusicaAtual?.Caminho,
                                PosicaoMs = audioPlayerService.ObterPosicaoAtual(),
                                DuracaoMS = audioPlayerService.ObterDuracaoTotal(),
                                EstavaTocando = true,
                                SalvoEm = DateTime.UtcNow
                            };
                            configuracaoService.GuardarConfiguracao(cfg);
                        }
                        catch { }
                    }
                });
            }
            catch { }
        }

        public void TocarForaDaLista(string caminho)
        {
            if (!File.Exists(caminho))
                return;

            var musica = Musicas.FirstOrDefault(m => string.Equals(m.Caminho, caminho, StringComparison.OrdinalIgnoreCase))
                                              ?? BibliotecaService.LerMusicaPorCaminho(caminho);
            if (musica == null) {
                return;
            }
            AbertoPorFicheiro = true;
            MusicaAtual = musica;
            ListaAtual = [musica];
            TocarMusica(musica, ListaAtual);
        }

        public void RestaurarUltimaMusica()
        {
            if (AbertoPorFicheiro) {
                return;
            }
            if (MusicaAtual != null) {
                return;
            }

            var porCaminho = new Dictionary<string, Music>(StringComparer.OrdinalIgnoreCase);
            foreach (Music musica in BibliotecaService.Musicas) {
                porCaminho[musica.Caminho] = musica;
            }

            List<Music> filaMusicas = [];
            foreach (string caminho in m3UService.Carregar()) {
                if (porCaminho.TryGetValue(caminho, out Music? musica)) {
                    filaMusicas.Add(musica);
                }
            }

            bool aleatorio = Aleatorio;
            _listaEmbaralhada = null;

            if (filaMusicas.Count == 0) {
                ListaAtual = Musicas.ToList();
                if (aleatorio && ListaAtual.Count > 0) {
                    _listaEmbaralhada = ListaAtual.ToList();
                    Shuffle(_listaEmbaralhada, _random);
                }
            }
            else if (aleatorio) {
                _listaEmbaralhada = filaMusicas;
                HashSet<string> caminhos = new(filaMusicas.Select(m => m.Caminho), StringComparer.OrdinalIgnoreCase);
                ListaAtual = Musicas.Where(m => caminhos.Contains(m.Caminho)).ToList();
            }
            else {
                ListaAtual = filaMusicas;
            }

            CarregarFila(_listaEmbaralhada ?? ListaAtual);

            try {
                Configuracao cfg = configuracaoService.CarregarConfiguracao();
                UltimaMusicaInfo? ultimaMusica = cfg.UltimaMusica;

                if (ultimaMusica?.Caminho != null && File.Exists(ultimaMusica.Caminho)) {
                    Music? encontrada = Musicas.FirstOrDefault(m => string.Equals(m.Caminho, ultimaMusica.Caminho, StringComparison.OrdinalIgnoreCase));

                    if (encontrada != null) {
                        MusicaAtual = encontrada;

                        if (_listaEmbaralhada != null) {
                            _indiceEmbaralhado = _listaEmbaralhada.FindIndex(m => string.Equals(m.Caminho, encontrada.Caminho, StringComparison.OrdinalIgnoreCase));
                        }

                        if (ultimaMusica.PosicaoMs > 0) {
                            _posicaoRestaurar = ultimaMusica.PosicaoMs;
                            _duracaoRestaurar = (long)encontrada.Duracao.TotalMilliseconds;
                            _temPosicaoRestaurada = true;
                            PosicaoAtualMs = _posicaoRestaurar;
                            TempoAtualFormatado = FormatarTempo(_posicaoRestaurar);
                            TempoTotalFormatado = FormatarTempo(_duracaoRestaurar);
                            DuracaoTotalMs = _duracaoRestaurar;
                            GostoAtual = ultimaMusica.Gosto;

                            if (_duracaoRestaurar > 0) {
                                ProgressoPercentual = (double)_posicaoRestaurar / _duracaoRestaurar * 100;
                            }
                        }

                        EstaTocando = false;
                    }
                }
            }
            catch (Exception ex) {
                Debug.WriteLine($"Erro ao restaurar última música: {ex.Message}");
            }
        }

        private void InvokeOnUI(Action action)
        {
            var dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
            if (dispatcher.CheckAccess()) {
                action();
            }
            else {
                dispatcher.BeginInvoke(action);
            }
        }

        public void TocarMusica(Music musica, List<Music>? lista = null, bool manterIndiceEmbaralhado = false, bool force = false)
        {
            if (_carregando) {
                return;
            }

            if (string.Equals(MusicaAtual?.Caminho, musica.Caminho, StringComparison.OrdinalIgnoreCase) && !force) {
                return;
            }

            AbertoPorFicheiro = !Musicas.Any(m => string.Equals(m.Caminho, musica.Caminho, StringComparison.OrdinalIgnoreCase));
            if (lista != null) {
                ListaAtual = lista;
                CarregarFila(ListaAtual);
            }

            while (!File.Exists(musica.Caminho)) {
                int indiceRemovido = ListaAtual.FindIndex(m => string.Equals(m.Caminho, musica.Caminho, StringComparison.OrdinalIgnoreCase));
                Musicas.Remove(musica);
                ListaAtual.RemoveAll(m => string.Equals(m.Caminho, musica.Caminho, StringComparison.OrdinalIgnoreCase));
                CarregarFila(ListaAtual);
                if (ListaAtual.Count == 0) {
                    _letraCts?.Cancel();
                    MostrarLetra = false;
                    LetraAtual = null;
                    EstaTocando = false;
                    MusicaAtual = null;
                    return;
                }

                int proximoIndice = ( indiceRemovido >= 0 && indiceRemovido < ListaAtual.Count ) ? indiceRemovido : 0;
                musica = ListaAtual[proximoIndice];
            }
            if (!string.Equals(MusicaAtual?.Caminho, musica.Caminho, StringComparison.OrdinalIgnoreCase)) {
                _posicaoRestaurar = 0;
                _temPosicaoRestaurada = false;
            }
            try {
                DefinirCarregando(true);

                if (lista != null) {
                    if (Aleatorio) {
                        _listaEmbaralhada = ListaAtual.ToList();
                        Shuffle(_listaEmbaralhada, _random, musica);
                        CarregarFila(_listaEmbaralhada);
                    }
                }

                MusicaAtual = musica;
                GostoAtual = musica.Gosto;

                if (_listaEmbaralhada != null && !manterIndiceEmbaralhado) {
                    _indiceEmbaralhado = _listaEmbaralhada.FindIndex(m => !string.IsNullOrEmpty(m?.Caminho) && string.Equals(m.Caminho, musica.Caminho, StringComparison.OrdinalIgnoreCase));
                    if (_indiceEmbaralhado < 0) {
                        _indiceEmbaralhado = 0;
                    }
                }

                DuracaoTotalMs = musica.Duracao.TotalMilliseconds;
                PosicaoAtualMs = 0;
                ProgressoPercentual = 0;
                TempoTotalFormatado = FormatarTempo((long)DuracaoTotalMs);
                TempoAtualFormatado = "0:00";

                try {
                    audioPlayerService.TocarAudio(MusicaAtual.Caminho);
                }
                catch (Exception ex) {
                    Console.WriteLine(ex.Message);
                    EstaTocando = false;
                    DefinirCarregando(false);
                }
            }
            catch (Exception ex) {
                Console.WriteLine(ex.Message);
                DefinirCarregando(false);
            }
        }

        public void TocarProxima()
        {
            try {
                if (MusicaAtual == null || ListaAtual.Count == 0) {
                    return;
                }

                if (Repeticao == ModoRepeticao.RepetirUma && audioPlayerService.Terminou) {
                    TocarMusica(MusicaAtual, force: true);
                    return;
                }
                if (Aleatorio && _listaEmbaralhada != null) {
                    _indiceEmbaralhado++;
                    if (_indiceEmbaralhado >= _listaEmbaralhada.Count) {
                        if (Repeticao == ModoRepeticao.RepetirLista || Repeticao == ModoRepeticao.RepetirUma) {
                            _indiceEmbaralhado = 0;
                            TocarMusica(_listaEmbaralhada[0], manterIndiceEmbaralhado: true);
                        }
                        else {
                            _indiceEmbaralhado = _listaEmbaralhada.Count - 1;
                            if (audioPlayerService.Terminou)
                                EstaTocando = false;
                        }
                        return;
                    }
                    TocarMusica(_listaEmbaralhada[_indiceEmbaralhado], manterIndiceEmbaralhado: true);
                    return;
                }

                int indiceAtual = ObterIndiceAtual();
                if (indiceAtual == -1) {
                    TocarMusica(ListaAtual[0], manterIndiceEmbaralhado: true);
                    return;
                }
                int proximoIndice = indiceAtual + 1;

                if (proximoIndice < ListaAtual.Count) {
                    TocarMusica(ListaAtual[proximoIndice], manterIndiceEmbaralhado: true);
                }
                else if (Repeticao == ModoRepeticao.RepetirLista || Repeticao == ModoRepeticao.RepetirUma) {
                    TocarMusica(ListaAtual[0]);
                }
                else if (audioPlayerService.Terminou) {
                    EstaTocando = false;
                }
            }
            catch (Exception ex) {
                Debug.WriteLine(ex.Message);
                EstaTocando = false;
                DefinirCarregando(false);
            }
        }

        public void TocarAnterior()
        {
            try {
                if (MusicaAtual == null || ListaAtual.Count == 0) {
                    return;
                }

                if (Repeticao == ModoRepeticao.RepetirUma && audioPlayerService.Terminou == true) {
                    TocarMusica(MusicaAtual,force:true);
                    return;
                }

                if (Aleatorio && _listaEmbaralhada != null) {
                    _indiceEmbaralhado--;

                    if (_indiceEmbaralhado < 0) {
                        if (Repeticao == ModoRepeticao.RepetirLista || Repeticao == ModoRepeticao.RepetirUma) {
                            _indiceEmbaralhado = _listaEmbaralhada.Count - 1;
                        }
                        else {
                            _indiceEmbaralhado = 0;
                        }
                    }

                    TocarMusica(_listaEmbaralhada[_indiceEmbaralhado], manterIndiceEmbaralhado: true);
                    return;
                }

                int indiceAtual = ObterIndiceAtual();

                if (indiceAtual < 0) {
                    TocarMusica(ListaAtual[0]);
                    return;
                }

                if (indiceAtual == 0) {
                    if (Repeticao == ModoRepeticao.RepetirLista || Repeticao == ModoRepeticao.RepetirUma) {
                        TocarMusica(ListaAtual[ListaAtual.Count - 1]);
                    }
                    else {
                        TocarMusica(ListaAtual[0]);
                    }
                    return;
                }

                TocarMusica(ListaAtual[indiceAtual - 1]);
            }
            catch (Exception ex) {
                Debug.WriteLine(ex.Message);
                EstaTocando = false;
                DefinirCarregando(false);
            }
        }

        public void Pausar()
        {
            try {
                audioPlayerService.PausarAudio();
                EstaTocando = false;
            }
            catch (Exception ex) {
                EstaTocando = false;
                Console.WriteLine(ex.Message);
            }
        }

        public void Retomar()
        {
            try {
                if (MusicaAtual == null || _carregando) {
                    return;
                }

                if (audioPlayerService.ObterPosicaoAtual() <= 0 && audioPlayerService.ObterDuracaoTotal() <= 0) {
                    TocarMusica(MusicaAtual, ListaAtual,force:true);
                    return;
                }

                audioPlayerService.RetomarAudio();
                EstaTocando = true;
            }
            catch (Exception ex) {
                EstaTocando = false;
                Console.WriteLine(ex.Message);
            }
        }

        public void AplicarTimer(double timer)
        {
            _cronometroSono?.Stop();
            _cronometroSono = null;

            if (timer <= 0) {
                _duracaoTimerSono = TimeSpan.Zero;
                TimerSonoAtivo = false;
                TempoSonoRestante = "00:00";
                return;
            }

            _duracaoTimerSono = TimeSpan.FromMinutes(timer);
            _cronometroSono = Stopwatch.StartNew();
            TimerSonoAtivo = true;

            AtualizarExibicaoTimerSono();
        }

        private void AtualizarExibicaoTimerSono()
        {
            if (_cronometroSono == null) {
                return;
            }

            TimeSpan restante = _duracaoTimerSono - _cronometroSono.Elapsed;
            if (restante < TimeSpan.Zero) {
                restante = TimeSpan.Zero;
            }

            TempoSonoRestante =
            $"{(int)restante.TotalMinutes:00}:{restante.Seconds:00}";
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            try {
                if (_cronometroSono != null) {
                    TimeSpan restante = _duracaoTimerSono - _cronometroSono.Elapsed;

                    if (restante <= TimeSpan.Zero) {
                        _cronometroSono.Stop();
                        TimerSonoIndice = 0;

                        if (EstaTocando) {
                            Pausar();
                        }
                    }
                    else {
                        AtualizarExibicaoTimerSono();
                    }
                }
                if (!AbertoPorFicheiro && MusicaAtual != null && _quantidadeMusicaAtualNaBiblioteca == 0) {
                    audioPlayerService.PararAudio();
                    _letraCts?.Cancel();
                    MostrarLetra = false;
                    MusicaAtual = null;
                    LetraAtual = null;
                    EstaTocando = false;
                    return;
                }
                if (!EstaTocando || EstaArrastando) {
                    return;
                }

                long posicao = Math.Max(0, audioPlayerService.ObterPosicaoAtual());
                long duracao = Math.Max(0, audioPlayerService.ObterDuracaoTotal());

                PosicaoAtualMs = posicao;
                DuracaoTotalMs = duracao;

                TempoAtualFormatado = FormatarTempo(posicao);
                TempoTotalFormatado = FormatarTempo(duracao);

                if (duracao > 0) {
                    ProgressoPercentual = (double)posicao / duracao * 100;
                }
                else {
                    ProgressoPercentual = 0;
                }

                AtualizarLinhaAtual(posicao);
            }
            catch (Exception ex) {
                Debug.WriteLine(ex.Message);
                EstaTocando = false;
                EstaArrastando = false;
            }
        }

        private string FormatarTempo(long milissegundos)
        {
            TimeSpan tempo = TimeSpan.FromMilliseconds(milissegundos);
            if (tempo.TotalHours >= 1) {
                return string.Format("{0}:{1:D2}:{2:D2}", (int)tempo.TotalHours, tempo.Minutes, tempo.Seconds);
            }
            return string.Format("{0}:{1:D2}", (int)tempo.TotalMinutes, tempo.Seconds);
        }

        private int ObterIndiceAtual()
        {
            if (MusicaAtual == null) {
                return -1;
            }
            return ListaAtual.FindIndex(m =>
                     !string.IsNullOrEmpty(m?.Caminho)
                     && !string.IsNullOrEmpty(MusicaAtual.Caminho)
                     && string.Equals(m.Caminho, MusicaAtual.Caminho, StringComparison.OrdinalIgnoreCase));
        }

        public async Task CarregarLetraAtual()
        {
            Music? musica = MusicaAtual;

            if (musica == null) {
                return;
            }

            _letraCts?.Cancel();

            using CancellationTokenSource cts = new();
            _letraCts = cts;

            try {
                Letra? letra = await BibliotecaService.ObterLetra(
                musica,
                cts.Token);

                cts.Token.ThrowIfCancellationRequested();

                InvokeOnUI(() =>
                {
                    if (cts.IsCancellationRequested || MusicaAtual == null || !string.Equals(MusicaAtual.Caminho, musica.Caminho, StringComparison.OrdinalIgnoreCase)) {
                        return;
                    }

                    LetraAtual = letra;
                    LinhaAtual = null;
                    OnPropertyChanged(nameof(TemLetra));
                });
            }
            catch (OperationCanceledException) when (cts.IsCancellationRequested) {
            }
            catch (Exception ex) {
                Debug.WriteLine($"Erro ao carregar letra: {ex}");

                if (!cts.IsCancellationRequested) {
                    InvokeOnUI(() =>
                    {
                        if (MusicaAtual == null || !string.Equals(MusicaAtual.Caminho, musica.Caminho, StringComparison.OrdinalIgnoreCase)) {
                            return;
                        }

                        LetraAtual = null;
                        LinhaAtual = null;
                        OnPropertyChanged(nameof(TemLetra));
                    });
                }
            }
            finally {
                if (ReferenceEquals(_letraCts, cts)) {
                    _letraCts = null;
                }
            }
        }

        public void DefinirPosicaoManual(long milissegundos)
        {
            try {
                audioPlayerService.DefinirPosicao(milissegundos);
            }
            catch (Exception ex) {
                Console.WriteLine(ex.Message);
            }
        }

        private void AtualizarLinhaAtual(long posicaoMs)
        {
            if (LetraAtual == null || !LetraAtual.Sincronizada) {
                LinhaAtual = null;
                return;
            }

            TimeSpan posicaoAtual = TimeSpan.FromMilliseconds(posicaoMs);
            List<LinhaLetra> linhas = LetraAtual.Linhas;

            int inicio = 0;
            int fim = linhas.Count - 1;
            int indiceEncontrado = -1;

            while (inicio <= fim) {
                int meio = inicio + ( fim - inicio ) / 2;

                if (linhas[meio].Tempo <= posicaoAtual) {
                    indiceEncontrado = meio;
                    inicio = meio + 1;
                }
                else {
                    fim = meio - 1;
                }
            }

            LinhaLetra? linha = indiceEncontrado >= 0 ? linhas[indiceEncontrado] : null;

            if (linha != LinhaAtual) {
                LinhaAtual = linha;
            }
        }

        private void Shuffle(List<Music> list, Random rng, Music? primeira = null)
        {
            int n = list.Count;
            while (n > 1) {
                n--;
                int k = rng.Next(n + 1);
                (list[k], list[n]) = (list[n], list[k]);
            }

            if (primeira == null) {
                return;
            }

            int i = list.FindIndex(m => string.Equals(m.Caminho, primeira.Caminho, StringComparison.OrdinalIgnoreCase));
            if (i <= 0) {
                return;
            }

            Music item = list[i];
            list.RemoveAt(i);
            list.Insert(0, item);
        }

        private bool PodeNavegar() => !_carregando;

        private void DefinirCarregando(bool valor)
        {
            _carregando = valor;
            ProximaCommand.NotifyCanExecuteChanged();
            AnteriorCommand.NotifyCanExecuteChanged();
            AlternarPlayPauseCommand.NotifyCanExecuteChanged();
        }

        private void AtualizarBandasComPresetAtual()
        {
            if (PresetSelecionadoIndice >= Presets.Count) {
                return;
            }

            var preset = Presets[(int)PresetSelecionadoIndice];

            for (int i = 0; i < preset.Bandas.Count && i < Bandas.Count; i++) {
                Bandas[i].AtualizarGanhoSemNotificar((float)preset.Bandas[i].GanhoDb);
            }
        }

        public void CarregarPlaylistsDisponiveis()
        {
            PlaylistsDisponiveis.Clear();
            foreach (var playlist in DatabaseService.ListarPlaylists()) {
                PlaylistsDisponiveis.Add(playlist);
            }
        }

        private void EliminarMusica(Music musica)
        {
            if (MusicaAtual?.Caminho == musica.Caminho) {
                audioPlayerService.PararAudio();
                EstaTocando = false;
                MusicaAtual = null;
            }
            BibliotecaService.EliminarMusica(musica); // manda pra lixeira; FileSystemWatcher cuida do resto
        }

        private void CarregarFila(List<Music> Lista)
        {
            Fila.Clear();

            foreach (Music musica in Lista) {
                Fila.Add(musica);
            }
        }

        public void MoverNaFila(int de, int para)
        {
            if (de == para) {
                return;
            }
            if (de < 0 || para < 0 || de >= Fila.Count || para >= Fila.Count) {
                return;
            }

            Fila.Move(de, para);

            if (_listaEmbaralhada != null) {
                _listaEmbaralhada = Fila.ToList();

                string? caminho = MusicaAtual?.Caminho;
                _indiceEmbaralhado = caminho == null
                ? -1
  : _listaEmbaralhada.FindIndex(m =>
                    string.Equals(m.Caminho, caminho, StringComparison.OrdinalIgnoreCase));
            }
            else {
                ListaAtual = Fila.ToList();
            }
        }
        private void AplicarAleatorio()
        {
            if (Aleatorio) {
                _listaEmbaralhada = ListaAtual.ToList();
                Shuffle(_listaEmbaralhada, _random, MusicaAtual);
                CarregarFila(_listaEmbaralhada);

                _indiceEmbaralhado = MusicaAtual == null
                    ? -1
                    : _listaEmbaralhada.FindIndex(m =>
                        !string.IsNullOrEmpty(m?.Caminho)
                        && string.Equals(m.Caminho, MusicaAtual.Caminho, StringComparison.OrdinalIgnoreCase));
            }
            else {
                if (_listaEmbaralhada != null)
                    CarregarFila(ListaAtual);
                _listaEmbaralhada = null;
                _indiceEmbaralhado = -1;
            }
        }

        private void GuardarModo()
        {
            configuracaoService.AtualizarConfiguracao(config =>
            {
                config.ModoRepeticao = Repeticao.ToString();
                config.Aleatorio = Aleatorio;
            });
        }

        /* RELAYCOMMANDS */

        [RelayCommand(CanExecute = nameof(PodeNavegar))]
        private void AlternarPlayPause()
        {
            if (EstaTocando) {
                Pausar();
            }
            else {
                Retomar();
            }
        }

        [RelayCommand(CanExecute = nameof(PodeNavegar))]
        private void Proxima() => TocarProxima();

        [RelayCommand(CanExecute = nameof(PodeNavegar))]
        private void Anterior() => TocarAnterior();

        [RelayCommand]
        private void AlternarModoRepeticao()
        {
            if (Aleatorio) {
                Aleatorio = false;
                Repeticao = ModoRepeticao.Nenhum;
            }
            else if (Repeticao == ModoRepeticao.RepetirUma) {
                Aleatorio = true;
                Repeticao = ModoRepeticao.RepetirLista;
            }
            else {
                Repeticao = Repeticao == ModoRepeticao.Nenhum
                    ? ModoRepeticao.RepetirLista
                    : ModoRepeticao.RepetirUma;
            }
            AplicarAleatorio();
            GuardarModo();
        }

        [RelayCommand]
        private void AlternarAleatorio()
        {
            Aleatorio = !Aleatorio;
            AplicarAleatorio();
            GuardarModo();
        }

        [RelayCommand]
        private void AlternarLoop()
        {
            Repeticao = Repeticao switch
            {
                ModoRepeticao.Nenhum => ModoRepeticao.RepetirLista,
                ModoRepeticao.RepetirLista => ModoRepeticao.RepetirUma,
                _ => ModoRepeticao.Nenhum
            };
            GuardarModo();
        }

        [RelayCommand]
        public void AlternarLetras()
        {
            MostrarLetra = !MostrarLetra;
        }

        [RelayCommand]
        public void FecharLetra()
        {
            MostrarLetra = false;
        }

        [RelayCommand]
        public void AlternarEqualizador()
        {
            MostrarEqualizador = !MostrarEqualizador;
        }

        [RelayCommand]
        public void FecharEqualizador()
        {
            MostrarEqualizador = false;
        }

        [RelayCommand]
        private void AlternarGosto(Music? musica)
        {
            musica ??= MusicaAtual;
            if (musica == null)
                return;

            musica.Gosto = !musica.Gosto;
            DatabaseService.AlternarGosto(musica.Caminho, musica.Gosto);

            if (musica.Caminho == MusicaAtual?.Caminho)
                GostoAtual = musica.Gosto;

            WeakReferenceMessenger.Default.Send(new GostoAlteradoMessage(musica));
        }

        [RelayCommand]
        private void SaltarParaLinha(LinhaLetra linha)
        {
            if (linha == null || LetraAtual == null || !LetraAtual.Sincronizada)
                return;

            long milissegundos = (long)linha.Tempo.TotalMilliseconds;
            DefinirPosicaoManual(milissegundos);
            LinhaAtual = linha;
        }

        [RelayCommand]
        private void EditarMusica(Music musica)
        {
            var window = new EditarMusicaWindow(musica, BibliotecaService)
            {
                Owner = Application.Current.MainWindow
            };
            window.ShowDialog();
        }

        [RelayCommand]
        private void PedirEliminarMusica(Music music)
        {
            MusicaParaExcluir = music;
            MostrarConfirmacaoExclusao = true;
        }

        [RelayCommand]
        private void InfoMusica(Music music)
        {
            var window = new InfoWindow(music.Caminho, BibliotecaService)
            {
                Owner = Application.Current.MainWindow
            };
            window.ShowDialog();
        }

        [RelayCommand]
        private void ConfirmarExclusao()
        {
            if (MusicaParaExcluir != null)
                EliminarMusica(MusicaParaExcluir);
            MostrarConfirmacaoExclusao = false;
            MusicaParaExcluir = null!;
        }

        [RelayCommand]
        private void CancelarExclusao()
        {
            MostrarConfirmacaoExclusao = false;
            MusicaParaExcluir = null!;
        }

        [RelayCommand]
        private void AdicionarAPlaylist(object parametro)
        {
            if (parametro is not (Music musica, Playlist playlist))
                return;

            if (playlist.Name == "Favoritos") {
                DatabaseService.AlternarGosto(musica.Caminho, true);
                musica.Gosto = true;
                if (MusicaAtual?.Caminho == musica.Caminho) {
                    MusicaAtual.Gosto = true;
                    GostoAtual = true;
                }
                return;
            }

            int musicaId = DatabaseService.ObterIdMusicaPorCaminho(musica.Caminho);
            if (musicaId != -1) {
                DatabaseService.AdicionarMusicaAPlaylist(playlist.Id, musicaId);
            }
        }

        [RelayCommand]
        private void AlternarScrollAutomatico()
        {
            ScrollAutomaticoAtivo = !ScrollAutomaticoAtivo;

            configuracaoService.AtualizarConfiguracao(config =>
                  {
                      config.ScrollAutomatico = ScrollAutomaticoAtivo;
                  });
        }

        [RelayCommand]
        private void MostrarFilaReproducao()
        {
            MostrarFila = !MostrarFila;
        }

        [RelayCommand]
        private void FecharFilaReproducao()
        {
            MostrarFila = false;
        }

        [RelayCommand]
        private void Tocar(Music music)
        {
            if (music != null) {
                TocarMusica(music, Musicas.ToList());
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}