using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using KyoneMusic.Models;
using KyoneMusic.Services;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;

namespace KyoneMusic.ViewModels.ShellPages
{
    public partial class ConfigThemePageViewModel : INotifyPropertyChanged
    {
        protected ShellViewModel _shell;
        private PlayerViewModel playerViewModel;
        private Configuracao config;
        private readonly Func<object> _voltarPara;
        private bool _temImage;

        public bool TemImage {
            get => _temImage;
            set {
                _temImage = value;
                OnPropertyChanged();
            }
        }

        private string _caminhoBackground = string.Empty;

        public string ImagemBackground {
            get => _caminhoBackground;
            set {
                _caminhoBackground = value;
                OnPropertyChanged();
            }
        }

        public string Border {
            get => _shell.Border;
            set { _shell.Border = value; OnPropertyChanged(); }
        }

        public string FormatoLista {
            get => _shell.FormatoLista;
            set {
                _shell.FormatoLista = value;
                OnPropertyChanged();
            }
        }


        public bool MostrarImage {
            get => _shell.MostrarImage;
            set {
                _shell.MostrarImage = value;
                OnPropertyChanged();
            }
        }

        protected ConfiguracaoService configuracaoService;
        private string _temaSelecionado = string.Empty;

        public string TemaSelecionado {
            get => _temaSelecionado;
            set {
                _temaSelecionado = value;
                OnPropertyChanged();

                if (!string.IsNullOrEmpty(value)) {
                    configuracaoService.AtualizarTema(value);
                    ( (App)Application.Current ).AplicarTema(value);
                    _shell.AplicarMascote(value);
                }
            }
        }

        public bool ModoControloHorizontal {
            get => _shell.ModoControleHorizontal;
            set {
                _shell.ModoControleHorizontal = value;
                OnPropertyChanged();
            }
        }



        public ConfigThemePageViewModel(ShellViewModel shell, Func<object> voltarPara)
        {
            _shell = shell;
            configuracaoService = App.ServiceProvider.GetRequiredService<ConfiguracaoService>();
            playerViewModel = App.ServiceProvider.GetRequiredService<PlayerViewModel>();
            config = configuracaoService.CarregarConfiguracao();
            _temaSelecionado = string.IsNullOrEmpty(config.Theme) ? "Asa" : config.Theme;

            ImagemBackground = config.Background;
            MostrarImage = config.MostarImage;
            TemImage = !string.IsNullOrEmpty(config.Background);
            _voltarPara = voltarPara;
        }

        public void MudarBorder(string SelectBorder)
        {
            _shell.Border = SelectBorder;
            config.BorderColor = _shell.Border;
            OnPropertyChanged(nameof(Border));
            configuracaoService.AtualizarConfiguracao(c => c.BorderColor = SelectBorder);
        }

        public void MudarFormato(string formato)
        {
            _shell.FormatoLista = formato;
            config.FormatoLista = formato;
            configuracaoService.AtualizarConfiguracao(c => c.FormatoLista = formato); OnPropertyChanged(nameof(FormatoLista));
        }

        public void MudarControle(string controle)
        {
            _shell.ModoControleHorizontal = controle == "Horizontal";
            if (_shell.ModoControleHorizontal) {
                _shell.OcultarControles = true;
            }
            else {
                _shell.OcultarControles = false;
            }
                OnPropertyChanged(nameof(ModoControloHorizontal));
            configuracaoService.AtualizarConfiguracao(config =>
            {
               config.ModoControle = controle;
            });
        }

        [RelayCommand]
        private void AdicionarBackground()
        {
            OpenFileDialog dialog = new OpenFileDialog()
            {
                Filter = "Imagens|*.png;*.jpg;*.jpeg;"
            };
            bool? resultado = dialog.ShowDialog();
            if (resultado == true) {
                string caminho = dialog.FileName;
                configuracaoService.GuardarBackground(caminho);
                config = configuracaoService.CarregarConfiguracao();
                _shell.CaminhoBackground = config.Background;
                ImagemBackground = config.Background;
                TemImage = true;
            }
        }

        [RelayCommand]
        private void RemoverBackground()
        {
            configuracaoService.RemoverBackground();
            _shell.CaminhoBackground = string.Empty;
            ImagemBackground = string.Empty;
            TemImage = false; 
            config = configuracaoService.CarregarConfiguracao();
        }

        [RelayCommand]
        private void MostrarBackground()
        {
            if (!TemImage) return;
            bool novo = !MostrarImage;
            MostrarImage = novo;
            configuracaoService.AtualizarConfiguracao(c => c.MostarImage = novo);
        }


        [RelayCommand]
        private void Voltar() => _shell.CurrentPage = _voltarPara();

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}