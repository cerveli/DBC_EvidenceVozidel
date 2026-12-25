using System.Windows;

namespace Parkoviste;

public partial class HlavniView : Window
{
    public HlavniView()
    {
        InitializeComponent();
        DataContext = new HlavniVM();
    }
}
