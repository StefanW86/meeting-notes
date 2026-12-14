using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Data;

namespace MeetingNotes.Core.People;

/// <summary>The persons page; the list is read when the page opens and after every action.</summary>
public sealed partial class PeopleViewModel(IPersonRepository persons, IStrings strings, IDialogService dialogs)
{
    public ObservableCollection<PersonItem> Items { get; } = [.. Read(persons, strings)];

    private void Load()
    {
        Items.Clear();
        foreach (var item in Read(persons, strings))
        {
            Items.Add(item);
        }
    }

    [RelayCommand]
    private async Task RenameAsync(PersonItem item)
    {
        var name = await dialogs.AskPersonNameAsync(item.Name, candidate => Validate(item.Id, candidate));
        if (name is not null)
        {
            persons.Rename(item.Id, name);
            Load();
        }
    }

    [RelayCommand]
    private async Task MergeAsync(PersonItem item)
    {
        var others = persons.GetAll().Where(person => person.Id != item.Id).ToList();
        if (await dialogs.ChooseMergeTargetAsync(item.Name, others) is { } targetId)
        {
            persons.Merge(item.Id, targetId);
            Load();
        }
    }

    [RelayCommand]
    private async Task DeleteAsync(PersonItem item)
    {
        if (await dialogs.ConfirmDeletePersonAsync(item.Name))
        {
            persons.Delete(item.Id);
            Load();
        }
    }

    private string? Validate(long id, string name)
    {
        name = name.Trim();
        if (name.Length == 0)
        {
            return strings.Get("PersonName_Required");
        }

        return persons.FindByName(name) is { } other && other.Id != id ? strings.Get("PersonName_Taken") : null;
    }

    private static List<PersonItem> Read(IPersonRepository persons, IStrings strings)
    {
        var all = persons.GetAll();
        return [.. all.Select(person => new PersonItem(person.Id, person.Name, MeetingsText(strings, persons.MeetingCount(person.Id)), all.Count > 1))];
    }

    private static string MeetingsText(IStrings strings, int count) => count switch
    {
        0 => strings.Get("Person_NoMeeting"),
        1 => strings.Get("Person_OneMeeting"),
        _ => strings.Format("Person_Meetings", count),
    };
}
