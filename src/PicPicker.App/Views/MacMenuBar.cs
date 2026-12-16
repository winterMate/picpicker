using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Threading;
using PicPicker.App.Localization;
using PicPicker.App.ViewModels;

namespace PicPicker.App.Views;

/// <summary>
/// The menus for the menu bar at the top of the screen on macOS, where a menu inside the window
/// is out of place. The application menu, the one that carries the application's name, gets the
/// language; macOS adds its own entries (Services, Hide, Quit) below. "Project" and "Help" follow
/// next to it. The entries do the same as those of the menu inside the window on other systems.
/// </summary>
internal sealed class MacMenuBar
{
    private readonly MainWindowViewModel _viewModel;
    private readonly List<Action> _updates = [];
    private readonly NativeMenu _languages = [];
    private readonly NativeMenu _recentProjects = [];

    private IReadOnlyList<LanguageItem> _shownLanguages = [];
    private IReadOnlyList<RecentProjectItem> _shownRecentProjects = [];
    private bool _isUpdateQueued;

    /// <summary>Creates the menus for a window's view model and keeps them up to date with it.</summary>
    /// <param name="viewModel">The window's view model.</param>
    /// <param name="applicationMenu">
    /// The application menu as the application already has it. The language is put in front of
    /// what is there: Avalonia shows the menu it found at startup and takes no other one later.
    /// </param>
    public MacMenuBar(MainWindowViewModel viewModel, NativeMenu applicationMenu)
    {
        _viewModel = viewModel;

        ApplicationMenu = applicationMenu;
        ApplicationMenu.Items.Insert(0, Submenu("Menu_Language", _languages, () => _shownLanguages.Count > 0));
        WindowMenu =
        [
            Submenu("Menu_Project", CreateProjectMenu()),
            Submenu("Menu_Help", CreateHelpMenu()),
        ];

        viewModel.PropertyChanged += (_, _) => QueueUpdate();
        Update();
    }

    /// <summary>The application menu: the language first, then the standard entries of macOS.</summary>
    public NativeMenu ApplicationMenu { get; }

    /// <summary>The menus next to the application menu.</summary>
    public NativeMenu WindowMenu { get; }

    /// <summary>Brings texts, availability and the lists of languages and recent projects up to date.</summary>
    internal void Update()
    {
        _isUpdateQueued = false;

        var languages = _viewModel.Languages;
        if (!languages.SequenceEqual(_shownLanguages))
        {
            _shownLanguages = languages;
            Fill(_languages, languages.Select(CreateLanguageItem));
        }

        var recentProjects = _viewModel.RecentProjects;
        if (!recentProjects.SequenceEqual(_shownRecentProjects))
        {
            _shownRecentProjects = recentProjects;
            Fill(_recentProjects, recentProjects.Select(CreateRecentProjectItem));
        }

        foreach (var update in _updates)
        {
            update();
        }

        foreach (var item in _languages.OfType<NativeMenuItem>().Concat(_recentProjects.OfType<NativeMenuItem>()))
        {
            item.IsEnabled = _viewModel.IsMenuAvailable && item.CommandParameter is not RecentProjectItem { IsAvailable: false };
        }
    }

    private static string Text(string key) => LocalizedTexts.Instance[key];

    private static void Fill(NativeMenu menu, IEnumerable<NativeMenuItem> items)
    {
        menu.Items.Clear();
        foreach (var item in items)
        {
            menu.Add(item);
        }
    }

    /// <summary>
    /// Updates once after everything that changed in one go. Not at once, because an entry
    /// that is just being clicked must not be removed from its menu.
    /// </summary>
    private void QueueUpdate()
    {
        if (_isUpdateQueued)
        {
            return;
        }

        _isUpdateQueued = true;
        Dispatcher.UIThread.Post(Update);
    }

    private NativeMenu CreateProjectMenu()
    {
        return
        [
            Item("Menu_NewProject", _viewModel.NewProjectCommand),
            Item("Menu_OpenProject", _viewModel.OpenProjectCommand),
            Submenu("Menu_RecentProjects", _recentProjects, () => _shownRecentProjects.Count > 0),
            new NativeMenuItemSeparator(),
            Item("Menu_EditSourceFolders", _viewModel.EditSourceFoldersCommand, () => _viewModel.IsReviewing),
            Item("Menu_ManageRecipients", _viewModel.ManageRecipientsCommand, () => _viewModel.IsReviewing),
            Item("Menu_OpenTargetFolder", _viewModel.OpenTargetFolderCommand, () => _viewModel.HasProject),
            Item("Menu_CloseProject", _viewModel.CloseProjectCommand, () => _viewModel.HasProject),
        ];
    }

    private NativeMenu CreateHelpMenu()
    {
        // The last entry only shows the version; there is nothing to do with it.
        var version = new NativeMenuItem { IsEnabled = false };
        _updates.Add(() => version.Header = _viewModel.VersionText);

        return
        [
            Item("Menu_Introduction", _viewModel.ShowIntroductionCommand),
            Item("Menu_Shortcuts", _viewModel.ShowShortcutsCommand),
            new NativeMenuItemSeparator(),
            version,
        ];
    }

    private NativeMenuItem CreateLanguageItem(LanguageItem language)
    {
        var item = Item(_viewModel.SetLanguageCommand, language);
        item.Header = language.Name;
        item.ToggleType = MenuItemToggleType.Radio;
        item.IsChecked = language.IsCurrent;
        return item;
    }

    private NativeMenuItem CreateRecentProjectItem(RecentProjectItem project)
    {
        var item = Item(_viewModel.OpenRecentProjectCommand, project);
        item.Header = project.Name;
        return item;
    }

    private NativeMenuItem Submenu(string textKey, NativeMenu menu, Func<bool>? hasEntries = null)
    {
        var item = new NativeMenuItem { Menu = menu };
        _updates.Add(() =>
        {
            item.Header = Text(textKey);
            item.IsEnabled = hasEntries?.Invoke() ?? true;
        });
        return item;
    }

    private NativeMenuItem Item(string textKey, ICommand command, Func<bool>? isAvailable = null)
    {
        var item = Item(command, parameter: null);
        _updates.Add(() =>
        {
            item.Header = Text(textKey);
            item.IsEnabled = _viewModel.IsMenuAvailable && (isAvailable?.Invoke() ?? true);
        });
        return item;
    }

    /// <summary>
    /// An entry that runs a command. The command is not handed to the entry itself: the entry
    /// would then take its availability from the command alone and ignore everything else.
    /// </summary>
    private NativeMenuItem Item(ICommand command, object? parameter)
    {
        var item = new NativeMenuItem { CommandParameter = parameter };
        item.Click += (_, _) =>
        {
            if (_viewModel.IsMenuAvailable && command.CanExecute(parameter))
            {
                command.Execute(parameter);
            }
        };
        return item;
    }
}
