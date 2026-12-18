using Microsoft.Extensions.DependencyInjection;
using KyoneMusic.Models;
using KyoneMusic.ViewModels;
using KyoneMusic.ViewModels.ShellPages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace KyoneMusic.Views.ShellPages
{
    /// <summary>
    /// Interação lógica para SearchPage.xam
    /// </summary>
    public partial class SearchResultPage : UserControl
    {
        public SearchResultPage()
        {
            InitializeComponent();
        }

        private void Music_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement elemento && elemento.DataContext is Music musica) {
                if (DataContext is SearchResultPageViewModel viewModel) {
                    viewModel.TocarMusica(musica);
                }
            }
        }

        private void ContextMenu_Opening(object sender, ContextMenuEventArgs e)
        {
            try {
                var playerViewModel = App.ServiceProvider.GetRequiredService<PlayerViewModel>();

                if (sender is FrameworkElement { DataContext: Music musica }
                    && musica.Caminho == playerViewModel.MusicaAtual?.Caminho) {
                    e.Handled = true; // música a tocar: não abre menu
                    return;
                }

                playerViewModel.CarregarPlaylistsDisponiveis();
            }
            catch (Exception ex) {
                MessageBox.Show(ex.Message);
            }
        }

        private void AbrirMenuPlaylist_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button)
                return;

            DependencyObject? elemento = button;

            while (elemento is not null && elemento is not Border)
                elemento = VisualTreeHelper.GetParent(elemento);

            if (elemento is Border { ContextMenu: not null } card) {
                ContextMenu menu = card.ContextMenu;
                menu.DataContext = card.DataContext;
                menu.PlacementTarget = button;
                menu.IsOpen = true;
            }
        }

        private void Playlist_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (EstaDentroDeBotao(e.OriginalSource as DependencyObject))
                return;

            if (sender is FrameworkElement elemento && elemento.DataContext is PlaylistComCapa item) {
                if (DataContext is SearchResultPageViewModel viewModel)
                    viewModel.AbrirPlaylist(item.Playlist);
            }
        }

        private static bool EstaDentroDeBotao(DependencyObject? elemento)
        {
            while (elemento is not null) {
                if (elemento is Button)
                    return true;

                elemento = VisualTreeHelper.GetParent(elemento);
            }

            return false;
        }
    }
}