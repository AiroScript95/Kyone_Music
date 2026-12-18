using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace KyoneMusic.Helpers
{
    public static class SliderHelper
    {
        public static readonly DependencyProperty AlturaBarraProperty =
            DependencyProperty.RegisterAttached(
                "AlturaBarra", typeof(double), typeof(SliderHelper),
                new FrameworkPropertyMetadata(6.0));

        public static double GetAlturaBarra(DependencyObject o) => (double)o.GetValue(AlturaBarraProperty);
        public static void SetAlturaBarra(DependencyObject o, double v) => o.SetValue(AlturaBarraProperty, v);
    }
}
