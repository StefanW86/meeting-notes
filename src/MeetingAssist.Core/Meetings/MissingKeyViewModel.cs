using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Navigation;

namespace MeetingAssist.Core.Meetings;

/// <summary>Whether the OpenAI key is missing, and the way to the settings.</summary>
public sealed partial class MissingKeyViewModel : ObservableObject
{
    private readonly INavigationService _navigation;

    [ObservableProperty]
    public partial bool IsMissing { get; private set; }

    public MissingKeyViewModel(IApiKeyStore keys, INavigationService navigation, IDispatcher dispatcher)
    {
        _navigation = navigation;
        IsMissing = string.IsNullOrEmpty(keys.Get());
        keys.Changed += (_, _) => dispatcher.Post(() => IsMissing = string.IsNullOrEmpty(keys.Get()));
    }

    [RelayCommand]
    private void OpenSettings() => _navigation.NavigateTo(NavigationTarget.Settings);
}
