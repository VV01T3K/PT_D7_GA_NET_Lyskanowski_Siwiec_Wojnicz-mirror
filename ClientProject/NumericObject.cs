using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ClientProject.ExampleObjects;

public class NumericObject : INotifyPropertyChanged
{
    private int _value0;
    private int _value1;
    private int _value2;

    public int Value0
    {
        get => _value0;
        set
        {
            if (_value0 != value)
            {
                _value0 = value;
                OnPropertyChanged();
            }
        }
    }

    public int Value1
    {
        get => _value1;
        set
        {
            if (_value1 != value)
            {
                _value1 = value;
                OnPropertyChanged();
            }
        }
    }

    public int Value2
    {
        get => _value2;
        set
        {
            if (_value2 != value)
            {
                _value2 = value;
                OnPropertyChanged();
            }
        }
    }

    public NumericObject(int value0, int value1 = 0, int value2 = 0)
    {
        Value0 = value0;
        Value1 = value1;
        Value2 = value2;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string propertyName = null!)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public string GetDiff(NumericObject other)
    {
        var diffs = new List<string>();
        if (Value0 != other.Value0)
            diffs.Add($"Value0: {Value0} -> {other.Value0}");
        if (Value1 != other.Value1)
            diffs.Add($"Value1: {Value1} -> {other.Value1}");
        if (Value2 != other.Value2)
            diffs.Add($"Value2: {Value2} -> {other.Value2}");
        return diffs.Count > 0 ? string.Join(", ", diffs) : "No changes";
    }
}

public class IncDecPayload
{
    public string propertyName;
    public NumericObject obj;

    public IncDecPayload(string propertyName, NumericObject obj)
    {
        this.propertyName = propertyName;
        this.obj = obj;
    }
}
