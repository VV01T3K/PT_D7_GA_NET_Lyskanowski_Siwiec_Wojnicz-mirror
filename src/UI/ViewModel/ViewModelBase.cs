using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.ViewModel
{
    internal class ViewModelBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null!)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
