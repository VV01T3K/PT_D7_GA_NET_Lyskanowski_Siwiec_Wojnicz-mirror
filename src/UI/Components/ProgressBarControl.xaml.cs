using System.Windows;
using System.Windows.Controls;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI
{
    public partial class ProgressBarControl : UserControl
    {
        public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
            "Label",
            typeof(string),
            typeof(ProgressBarControl),
            new PropertyMetadata(string.Empty)
        );

        public string Label
        {
            get { return (string)GetValue(LabelProperty); }
            set { SetValue(LabelProperty, value); }
        }

        public ProgressBarControl()
        {
            InitializeComponent();
        }
    }
}
