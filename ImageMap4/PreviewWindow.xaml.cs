using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ImageMap4;
/// <summary>
/// Interaction logic for PreviewWindow.xaml
/// </summary>
public partial class PreviewWindow : Window
{
    public PreviewWindow(Map map) : this(new[] { map })
    {
    }

    public PreviewWindow(IReadOnlyList<Map> maps, int startIndex = 0)
    {
        if (maps.Count == 0)
            throw new ArgumentException("At least one map is required.", nameof(maps));
        var model = new PreviewViewModel(maps, startIndex);
        DataContext = model;
        InitializeComponent();
        if (maps.Count > 1)
        {
            Height = 720;
            MinHeight = 420;
        }
        model.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PreviewViewModel.Current))
                BringCurrentIntoView();
        };
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not PreviewViewModel model || !model.HasMultiple)
            return;
        if (e.Key == Key.Left)
        {
            model.PreviousCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Right)
        {
            model.NextCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        BringCurrentIntoView();
    }

    private void BringCurrentIntoView()
    {
        if (DataContext is not PreviewViewModel model)
            return;
        if (Thumbs.ItemContainerGenerator.ContainerFromItem(model.Current) is FrameworkElement element)
            element.BringIntoView();
    }
}

public class PreviewViewModel : ObservableObject
{
    public IReadOnlyList<Map> Maps { get; }
    public bool HasMultiple => Maps.Count > 1;
    public ICommand PreviousCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand SwitchCommand { get; }

    private int _index;
    public int Index
    {
        get => _index;
        private set
        {
            int count = Maps.Count;
            _index = ((value % count) + count) % count;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Current));
            OnPropertyChanged(nameof(Title));
        }
    }

    public Map Current => Maps[Index];
    public string Title => HasMultiple
        ? $"map_{Current.ID}  ({Index + 1}/{Maps.Count})"
        : $"map_{Current.ID}";

    public PreviewViewModel(IReadOnlyList<Map> maps, int startIndex)
    {
        Maps = maps;
        _index = Math.Max(0, Math.Min(startIndex, maps.Count - 1));
        PreviousCommand = new RelayCommand(() => Index--);
        NextCommand = new RelayCommand(() => Index++);
        SwitchCommand = new RelayCommand<Map>(map =>
        {
            for (int i = 0; i < Maps.Count; i++)
            {
                if (ReferenceEquals(Maps[i], map))
                {
                    Index = i;
                    return;
                }
            }
        });
    }
}
