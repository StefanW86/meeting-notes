using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Data;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.Navigation;
using MeetingAssist.Core.Processing;

namespace MeetingAssist.Core.Meetings;

/// <summary>The meetings in the sidebar, grouped by age; the running recording is not listed.</summary>
public sealed partial class MeetingListViewModel : ObservableObject
{
    private readonly IMeetingRepository _meetings;
    private readonly IStrings _strings;
    private readonly TimeProvider _time;
    private readonly INavigationService _navigation;
    private long? _selectedId;

    [ObservableProperty]
    public partial bool IsEmpty { get; private set; }

    [ObservableProperty]
    public partial MeetingListItem? Selected { get; private set; }

    public MeetingListViewModel(
        IMeetingRepository meetings, IProcessingQueue queue, IStrings strings, TimeProvider time, IDispatcher dispatcher, INavigationService navigation)
    {
        _meetings = meetings;
        _strings = strings;
        _time = time;
        _navigation = navigation;
        queue.MeetingChanged += (_, _) => dispatcher.Post(Refresh);
        Refresh();
    }

    public ObservableCollection<MeetingListGroup> Groups { get; } = [];

    public void Refresh()
    {
        var visible = _meetings.List().Where(meeting => meeting.Status != MeetingStatus.Recording);
        var groups = MeetingGrouping.Group(visible, _time).Select(group => (Title: _strings.Get($"Group_{group.Age}"), group.Meetings)).ToList();
        if (HasSameShape(groups))
        {
            // Only rows changed: update them in place so that selection and scroll position stay.
            foreach (var (existing, fresh) in Groups.Zip(groups))
            {
                foreach (var (item, meeting) in existing.Zip(fresh.Meetings))
                {
                    item.Update(meeting);
                }
            }
        }
        else
        {
            Groups.Clear();
            foreach (var (title, meetings) in groups)
            {
                Groups.Add(new MeetingListGroup(title, meetings.Select(meeting => MeetingListItem.Create(meeting, _strings, _time))));
            }
        }

        IsEmpty = Groups.Count == 0;
        Selected = Find(_selectedId);
    }

    private bool HasSameShape(List<(string Title, IReadOnlyList<Meeting> Meetings)> groups) =>
        Groups.Count == groups.Count
        && Groups.Zip(groups).All(pair =>
            pair.First.Title == pair.Second.Title && pair.First.Select(item => item.Id).SequenceEqual(pair.Second.Meetings.Select(meeting => meeting.Id)));

    /// <summary>Marks the meeting as shown; null when the content area shows something else.</summary>
    public void Select(long? id)
    {
        if (id is not null && Find(id) is null)
        {
            Refresh();
        }

        _selectedId = id;
        Selected = Find(id);
    }

    /// <summary>Shows the newest meeting, or the empty page.</summary>
    public void ShowFirst()
    {
        if (Groups.FirstOrDefault()?.FirstOrDefault() is { } first)
        {
            Open(first);
        }
        else
        {
            _navigation.NavigateTo(NavigationTarget.Empty);
        }
    }

    /// <summary>Refreshes the list; if the removed meeting is still the one shown, shows the one after it (else the one before it), or the empty page.</summary>
    public void ShowAfterRemoval(long removedId)
    {
        if (_selectedId != removedId)
        {
            Refresh();
            return;
        }

        var before = Groups.SelectMany(group => group).ToList();
        var index = before.FindIndex(item => item.Id == removedId);
        var neighbour = before.Skip(index + 1).FirstOrDefault() ?? before.Take(index).LastOrDefault();
        _selectedId = null;
        Refresh();
        if (neighbour is not null && Find(neighbour.Id) is { } fresh)
        {
            Open(fresh);
        }
        else
        {
            _navigation.NavigateTo(NavigationTarget.Empty);
        }
    }

    [RelayCommand]
    private void Open(MeetingListItem item)
    {
        _selectedId = item.Id;
        Selected = Find(item.Id);
        _navigation.NavigateTo(NavigationTarget.Meeting, item.Meeting);
    }

    private MeetingListItem? Find(long? id) => Groups.SelectMany(group => group).FirstOrDefault(item => item.Id == id);
}
