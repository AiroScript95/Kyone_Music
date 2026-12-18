using KyoneMusic.Models;
using KyoneMusic.ViewModels.ShellPages.SearchPages;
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

namespace KyoneMusic.Views.ShellPages.SearchPages
{
    /// <summary>
    /// Interação lógica para SearchPlaylistPage.xam
    /// </summary>
    public partial class SearchPlaylistPage : UserControl
    {
        public SearchPlaylistPage()
        {
            InitializeComponent();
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
                if (DataContext is SearchPlaylistViewPageModel viewModel)
                    viewModel.AbrirPlaylistCommand.Execute(item.Playlist);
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