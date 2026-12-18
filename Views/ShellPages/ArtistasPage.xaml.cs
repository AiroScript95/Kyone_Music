using KyoneMusic.Models;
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
    /// Interação lógica para ArtistasPage.xam
    /// </summary>
    public partial class ArtistasPage : UserControl
    {
        public ArtistasPage()
        {
            InitializeComponent();
        }

        private void AbrirArtista_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement elemento && elemento.DataContext is GrupoMusicas item) {
                if (DataContext is ArtistasPageViewModel viewModel)
                    viewModel.AbrirArtistaCommand.Execute(item);
            }
        }
    }
}