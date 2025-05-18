using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.Common;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.ViewModel;

public class MultithreadingViewModel : ViewModelBase
{
    private ObservableCollection<ProgressBarViewModel> _progressBars = new();
    private readonly DispatcherTimer _timer;
    private readonly Random _random = new Random();
    private bool _isRunning;

    public ObservableCollection<ProgressBarViewModel> ProgressBars
    {
        get => _progressBars;
        set
        {
            _progressBars = value;
            OnPropertyChanged();
        }
    }

    public ICommand StartCommand { get; private set; }
    public ICommand ResetCommand { get; private set; }

    public bool IsRunning
    {
        get => _isRunning;
        set
        {
            _isRunning = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanStart));
            OnPropertyChanged(nameof(CanReset));
            (StartCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (ResetCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }
    }

    public bool CanStart => !IsRunning;
    public bool CanReset => !IsRunning;

    public MultithreadingViewModel()
    {
        for (int i = 0; i < 4; i++)
        {
            ProgressBars.Add(
                new ProgressBarViewModel
                {
                    Minimum = 0,
                    Maximum = 100,
                    Value = 0,
                }
            );
        }

        _timer = new DispatcherTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(50);
        _timer.Tick += Timer_Tick!;

        StartCommand = new RelayCommand(param => StartSimulation(param!), param => !IsRunning);
        ResetCommand = new RelayCommand(param => ResetSimulation(), param => !IsRunning);
    }

    private void Timer_Tick(object sender, EventArgs e)
    {
        bool allCompleted = true;

        for (int i = 0; i < ProgressBars.Count; i++)
        {
            if (ProgressBars[i].IsActive)
            {
                double increment = _random.Next(1, 5);
                ProgressBars[i].Value = Math.Min(
                    ProgressBars[i].Value + increment,
                    ProgressBars[i].Maximum
                );

                if (ProgressBars[i].Value < ProgressBars[i].Maximum)
                {
                    allCompleted = false;
                }
            }
        }

        if (allCompleted)
        {
            _timer.Stop();
            IsRunning = false;
            MessageBox.Show("All active tasks completed!");
        }
    }

    public void StartSimulation(object param)
    {
        string parameter = (param as string)!;

        IsRunning = true;

        if (parameter == "All")
        {
            foreach (var progressBar in ProgressBars)
            {
                progressBar.Value = 0;
                progressBar.IsActive = true;
            }
        }
        else if (int.TryParse(parameter, out int index) && index >= 0 && index < ProgressBars.Count)
        {
            ProgressBars[index].Value = 0;
            ProgressBars[index].IsActive = true;
        }

        _timer.Start();
    }

    public void ResetSimulation()
    {
        _timer.Stop();
        IsRunning = false;

        foreach (var progressBar in ProgressBars)
        {
            progressBar.Value = 0;
            progressBar.IsActive = false;
        }
    }
}

public class ProgressBarViewModel : ViewModelBase
{
    private double _value;
    private double _maximum;
    private double _minimum;
    private bool _isActive;

    public double Value
    {
        get => _value;
        set
        {
            _value = value;
            OnPropertyChanged();
        }
    }

    public double Maximum
    {
        get => _maximum;
        set
        {
            _maximum = value;
            OnPropertyChanged();
        }
    }

    public double Minimum
    {
        get => _minimum;
        set
        {
            _minimum = value;
            OnPropertyChanged();
        }
    }

    public bool IsActive
    {
        get => _isActive;
        set
        {
            _isActive = value;
            OnPropertyChanged();
        }
    }
}
