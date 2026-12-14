using CommunityToolkit.Mvvm.ComponentModel;

namespace PicPicker.App.ViewModels;

/// <summary>Base of all view models.</summary>
internal abstract class ViewModelBase : ObservableObject
{
    /// <summary>Makes the view read every property again, for example after the language changed.</summary>
    public virtual void RefreshTexts() => OnPropertyChanged(string.Empty);
}
