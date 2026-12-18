using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using KyoneMusic.Models;
using KyoneMusic.Services;
using KyoneMusic.ViewModels.ShellPages;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Threading;

namespace KyoneMusic.ViewModels
{
    public partial class MainViewModel : INotifyPropertyChanged
    {
        /* ESTADOS - (Campos/Propriedades) */
        public PlayerViewModel Player { get; set; }
        protected ConfiguracaoService configuracaoService;
        public ShellViewModel Shell { get; set; }

        public string Border => Shell.Border;

        private object? _currentView;

        public object? CurrentView {
            get => _currentView;
            set {
                _currentView = value;
                OnPropertyChanged();
            }
        }

        public MainViewModel()
        {
            Player = App.ServiceProvider.GetRequiredService<PlayerViewModel>();
            Shell = App.ServiceProvider.GetRequiredService<ShellViewModel>();

            Shell.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(ShellViewModel.Border))
                    OnPropertyChanged(nameof(Border));
            };
            configuracaoService = App.ServiceProvider.GetRequiredService<ConfiguracaoService>(); ;
            InicializarAplicacao();
        }

        /* METODOS */

        private void InicializarAplicacao()
        {
            LoadingViewModel loading = new LoadingViewModel();
            loading.Terminado += () => CurrentView = App.ServiceProvider.GetRequiredService<ShellViewModel>();
            CurrentView = loading;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}