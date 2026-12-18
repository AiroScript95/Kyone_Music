using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using KyoneMusic.Models;
using KyoneMusic.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Windows;

namespace KyoneMusic.ViewModels.ShellPages
{
    public partial class AlbunsPageViewModel : ObservableObject
    {
        [ObservableProperty] private List<GrupoMusicas> _albuns = new();

        public PlayerViewModel PlayerViewModel { get; set; }

        private readonly BibliotecaService biblioteca;

        private GrupoMusicas? _GrupoParaScroll;

        public GrupoMusicas? GrupoParaScroll {
            get => _GrupoParaScroll;
            set {
                _GrupoParaScroll = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<string> Alfabeto { get; } = new();

        public ShellViewModel Shell { get; set; }

        public AlbunsPageViewModel(ShellViewModel shell)
        {
            Shell = shell;
            biblioteca = App.ServiceProvider.GetRequiredService<BibliotecaService>();
            PlayerViewModel = App.ServiceProvider.GetRequiredService<PlayerViewModel>();

            if (Shell.EstaCarregandoMusicas)
                Shell.PropertyChanged += Shell_PropertyChanged;
            else
                _ = CarregarAsync();

            WeakReferenceMessenger.Default.Register<BibliotecaAlteradaMessage>(this, (recipient, message) =>
            {
                Application.Current.Dispatcher.BeginInvoke(() =>
                {
                    _ = CarregarAsync();
                });
            });
        }

        private void Shell_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(ShellViewModel.EstaCarregandoMusicas) ||
                Shell.EstaCarregandoMusicas)
                return;

            Shell.PropertyChanged -= Shell_PropertyChanged;
            _ = CarregarAsync();
        }

        private async Task CarregarAsync()
        {
            if (biblioteca.Musicas.Count == 0) {
                AtualizarAlfabeto();
                return;
            }
            var grupos = App.ServiceProvider.GetRequiredService<GruposService>();
            Albuns = await grupos.ObterAlbunsAsync();

            AtualizarAlfabeto();
        }

        private char NormalizarPrimeiraLetra(string? titulo)
        {
            if (string.IsNullOrEmpty(titulo)) return '\0';

            string primeiroElemento = StringInfo.GetNextTextElement(titulo);

            string decomposto;
            try {
                decomposto = primeiroElemento.Normalize(NormalizationForm.FormD);
            }
            catch (ArgumentException) {
                return char.ToUpperInvariant(titulo[0]);
            }

            foreach (char c in decomposto) {
                var categoria = CharUnicodeInfo.GetUnicodeCategory(c);
                if (categoria != UnicodeCategory.NonSpacingMark)
                    return char.ToUpperInvariant(c);
            }

            return char.ToUpperInvariant(titulo[0]);
        }

        private void AtualizarAlfabeto()
        {
            Alfabeto.Clear();
            foreach (var letra in SelecionarLetras())
                Alfabeto.Add(letra);
        }

        private List<string> SelecionarLetras()
        {
            var primeiras = Albuns
                .Select(m => NormalizarPrimeiraLetra(m.Nome))
                .ToList();

            bool temNumeros = primeiras.Any(c => c >= '0' && c <= '9');
            bool temSimbolos = primeiras.Any(c => c == '&');

            var letras = Enumerable.Range('A', 26)
                .Select(c => (char)c)
                .Where(letra => primeiras.Contains(letra));

            var extras = primeiras
                .Where(c => c != '\0' && c != '&' && c != '#'
                            && !( c >= '0' && c <= '9' )
                            && !( c >= 'A' && c <= 'Z' ))
                .GroupBy(c => c)
                .OrderByDescending(g => g.Count())
                .Take(2)
                .Select(g => g.Key)
                .OrderBy(c => c);

            var resultado = new List<string>();
            if (temSimbolos) resultado.Add("&");
            if (temNumeros) resultado.Add("#");
            resultado.AddRange(letras.Select(l => l.ToString()));
            resultado.AddRange(extras.Select(e => e.ToString()));

            return resultado;
        }

        [RelayCommand]
        private void SaltarParaLetra(string letra)
        {
            GrupoMusicas? alvo;

            if (letra == "#") {
                alvo = Albuns.FirstOrDefault(m =>
                    !string.IsNullOrEmpty(m.Nome) && char.IsAsciiDigit(NormalizarPrimeiraLetra(m.Nome)));
            }
            else if (letra == "&") {
                alvo = Albuns.FirstOrDefault(m =>
                    string.IsNullOrEmpty(m.Nome) || ( !char.IsAsciiLetter(NormalizarPrimeiraLetra(m.Nome))
                    && !char.IsAsciiDigit(NormalizarPrimeiraLetra(m.Nome)) ));
            }
            else {
                char letraAlvo = char.ToUpperInvariant(letra[0]);
                alvo = Albuns.FirstOrDefault(m =>
                    !string.IsNullOrEmpty(m.Nome) && NormalizarPrimeiraLetra(m.Nome) == letraAlvo);
            }
            if (alvo != null) GrupoParaScroll = alvo;
        }

        [RelayCommand]
        private void AbrirAlbum(GrupoMusicas grupo)
        {
            GrupoDetailPageViewModel detalhe = new(Shell, () => new AlbunsPageViewModel(Shell), false);
            detalhe.Carregar(grupo);
            Shell.CurrentPage = detalhe;
        }
    }
}