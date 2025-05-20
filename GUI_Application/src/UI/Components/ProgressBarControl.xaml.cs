using System.Windows;
using System.Windows.Controls;

namespace GUI_Application.UI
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
