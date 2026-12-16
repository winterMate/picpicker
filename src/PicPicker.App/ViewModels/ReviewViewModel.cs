using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PicPicker.App.Input;
using PicPicker.App.Localization;
using PicPicker.App.Services;
using PicPicker.Core.Copying;
using PicPicker.Core.IO;
using PicPicker.Core.Model;
using PicPicker.Core.Projects;
using PicPicker.Core.Scanning;

namespace PicPicker.App.ViewModels;

/// <summary>
/// The page on which the user goes through the images of a project: decides, refines the
/// selection, assigns recipients and starts copying.
/// </summary>
internal sealed partial class ReviewViewModel : ViewModelBase, IDisposable
{
    private const int HighestNumberShortcut = 9;
    private const string AssignmentSeparator = "  ·  ";

    /// <summary>Stands in for a recipient ID when the images without any name are looked through.</summary>
    private const string UnassignedId = "unassigned";
    private const int ImagesPreloadedAhead = 2;
    private const int ImagesKeptBehind = 1;

    private static readonly TimeSpan FeedbackDuration = TimeSpan.FromMilliseconds(350);

    private readonly OpenProject _project;
    private readonly Localizer _texts;
    private readonly IShell _shell;
    private readonly IFileManager _fileManager;
    private readonly ImageDisplay _display;
    private readonly CopyWorkflow _copying;
    private readonly HintMemory _hints;
    private readonly Stack<ImageState> _undoStack = new();
    private ReviewTally _tally = ReviewTally.Empty;
    private string? _viewedRecipientId;
    private bool _isOverviewRequested;

    private IReadOnlyList<CatalogImage> _sequence = [];
    private int _index;
    private int _feedbackVersion;

    /// <summary>Creates the page for an open project. Call <see cref="LoadImagesAsync"/> to fill it.</summary>
    public ReviewViewModel(OpenProject project, Localizer texts, IShell shell, IImageLoader imageLoader, IFileManager fileManager, HintMemory hints)
    {
        _hints = hints;
        _project = project;
        _texts = texts;
        _shell = shell;
        _fileManager = fileManager;
        _copying = new CopyWorkflow(project, texts, shell);
        _display = new ImageDisplay(imageLoader, shell.ReportUnexpected);
        _display.PropertyChanged += (_, change) => OnPropertyChanged(change.PropertyName switch
        {
            nameof(ImageDisplay.Image) => nameof(CurrentImage),
            nameof(ImageDisplay.IsLoading) => nameof(IsImageLoading),
            _ => nameof(IsImageBroken),
        });
    }

    /// <summary>Raised when the user wants to change the source folders of the project.</summary>
    public event EventHandler? EditSourceFoldersRequested;

    /// <summary>
    /// Raised in the preview when the user does something that needs a project:
    /// a decision, or any step towards saving or assigning.
    /// </summary>
    public event EventHandler<ProjectRequiredEventArgs>? ProjectRequired;

    /// <summary>The project shown.</summary>
    public OpenProject OpenProject => _project;

    /// <summary>True if only the images of a folder are shown and no project exists yet.</summary>
    public bool IsPreview => _project.IsPreview;

    /// <summary>Name of the project.</summary>
    public string ProjectName => _project.Project.Snapshot.Name;

    /// <summary>The folder copies go to.</summary>
    public string TargetFolder => _project.TargetFolder;

    /// <summary>Which images are walked through at the moment.</summary>
    [ObservableProperty]
    public partial ReviewMode Mode { get; private set; }

    /// <summary>The image shown; null while loading, if it is broken, or on the summary.</summary>
    public IImage? CurrentImage => _display.Image;

    /// <summary>True while the image shown is still being loaded.</summary>
    public bool IsImageLoading => _display.IsLoading;

    /// <summary>True if the current file cannot be shown as an image.</summary>
    public bool IsImageBroken => _display.IsBroken;

    /// <summary>The decision just made, shown as a short flash; null otherwise.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsKeepFeedbackVisible), nameof(IsRejectFeedbackVisible))]
    public partial Decision? Feedback { get; private set; }

    /// <summary>The recipient editor while it is open; null otherwise.</summary>
    [ObservableProperty]
    public partial RecipientsViewModel? RecipientsEditor { get; private set; }

    /// <summary>A short note about what just happened, such as the result of saving.</summary>
    [ObservableProperty]
    public partial string StatusText { get; private set; } = string.Empty;

    /// <summary>True while a hint for the first steps is shown below the picture.</summary>
    public bool IsHintVisible => CurrentHint is not null;

    /// <summary>The hint that fits what is shown right now; empty if there is none.</summary>
    public string HintText => CurrentHint switch
    {
        Hint.Decide => _texts.Text("Hint_Decide"),
        Hint.Refine => _texts.Text("Hint_Refine"),
        Hint.Undo => _texts.Format("Hint_Undo", ("undo", ShortcutHelp.WithCommandKey(_texts, "Z"))),
        Hint.Save => _texts.Text("Hint_Save"),
        Hint.Finalize => _texts.Text("Hint_Finalize"),
        _ => string.Empty,
    };

    /// <summary>True while all images are walked through.</summary>
    public bool IsAllMode => Mode == ReviewMode.All;

    /// <summary>True while the selection is being refined.</summary>
    public bool IsRefineMode => Mode == ReviewMode.Refine;

    /// <summary>True while recipients are being assigned.</summary>
    public bool IsAssignMode => Mode == ReviewMode.Assign;

    /// <summary>
    /// True while only the images of one name (or the ones without a name) are looked through,
    /// as opposed to all kept images.
    /// </summary>
    public bool IsViewingRecipient => IsAssignMode && _viewedRecipientId is not null;

    /// <summary>Name of the current mode; while the images of one name are looked through, says whose.</summary>
    public string ModeText => ViewedRecipientText() ?? _texts.Text(Mode switch
    {
        ReviewMode.Refine => "Review_Mode_Refine",
        ReviewMode.Assign => "Review_Mode_Assign",
        _ => IsPreview ? "Review_Mode_Preview" : "Review_Mode_All",
    });

    /// <summary>True if an image is shown, as opposed to the overview or an empty project.</summary>
    public bool IsImageShown => Current is not null && !_isOverviewRequested;

    /// <summary>
    /// True while the overview takes the place of the picture: because the user asked for it,
    /// or because the pass has reached its end.
    /// </summary>
    public bool IsOverviewVisible => !IsEmptyProject && !IsImageShown;

    /// <summary>True if thumbs up and thumbs down apply right now.</summary>
    public bool CanDecide => IsImageShown && !IsAssignMode;

    /// <summary>True if a recipient can be chosen right now.</summary>
    public bool CanAssign => IsImageShown && IsAssignMode;

    /// <summary>True if there is an earlier image, or the image left for the overview, to go back to.</summary>
    public bool CanGoBack => _isOverviewRequested || _index > 0;

    /// <summary>True if there is a next image, the image left for the overview, or the end of the pass to go on to.</summary>
    public bool CanGoForward => _isOverviewRequested || _index < _sequence.Count;

    /// <summary>True while the overview is the step shown.</summary>
    public bool IsOverviewStepActive => IsOverviewVisible;

    /// <summary>True while pictures are shown to select from all of them.</summary>
    public bool IsSelectStepActive => !IsOverviewVisible && IsAllMode;

    /// <summary>True while pictures are shown to refine the selection.</summary>
    public bool IsRefineStepActive => !IsOverviewVisible && IsRefineMode;

    /// <summary>True while pictures are shown to assign names.</summary>
    public bool IsAssignStepActive => !IsOverviewVisible && IsAssignMode;

    /// <summary>
    /// True if refining and assigning have something to work on. In the preview they are offered
    /// as well, because choosing them leads to creating the project.
    /// </summary>
    public bool CanStartLaterSteps => IsPreview || KeptCount > 0;

    /// <summary>True if the badge with the mode says something the steps do not: the preview, or whose pictures are shown.</summary>
    public bool IsModeBadgeVisible => IsPreview || (IsViewingRecipient && IsImageShown);

    /// <summary>File name of the image shown.</summary>
    public string FileName => Current?.FileName ?? string.Empty;

    /// <summary>Full path of the original of the image shown.</summary>
    public string SourcePath => Current?.FullPath ?? string.Empty;

    /// <summary>Position within the images walked through, such as "37 / 412".</summary>
    public string PositionText => $"{Math.Min(_index + 1, _sequence.Count)} / {_sequence.Count}";

    /// <summary>True if the image shown is kept.</summary>
    public bool IsKept => CurrentState?.Decision == Decision.Keep;

    /// <summary>True if the image shown is rejected.</summary>
    public bool IsRejected => CurrentState?.Decision == Decision.Reject;

    /// <summary>The decision of the image shown, in words.</summary>
    public string DecisionText => _texts.Text(CurrentState?.Decision switch
    {
        Decision.Keep => "Decision_Keep",
        Decision.Reject => "Decision_Reject",
        _ => "Decision_Open",
    });

    /// <summary>True if the image shown is assigned to a recipient.</summary>
    public bool HasAssignment => RecipientChoices.Any(choice => choice.IsAssigned);

    /// <summary>The recipient of the image shown, with its picture; empty without assignment.</summary>
    public string AssignmentText => string.Join(
        AssignmentSeparator,
        RecipientChoices.Where(choice => choice.IsAssigned).Select(choice => $"{choice.Glyph} {choice.Name}"));

    /// <summary>True while the flash for "keep" is shown.</summary>
    public bool IsKeepFeedbackVisible => Feedback == Decision.Keep;

    /// <summary>True while the flash for "reject" is shown.</summary>
    public bool IsRejectFeedbackVisible => Feedback == Decision.Reject;

    /// <summary>Number of images in the project.</summary>
    public int TotalCount => _tally.Total;

    /// <summary>Number of kept images.</summary>
    public int KeptCount => _tally.Kept;

    /// <summary>Number of rejected images.</summary>
    public int RejectedCount => _tally.Rejected;

    /// <summary>Number of images without a decision.</summary>
    public int OpenCount => _tally.Open;

    /// <summary>Number of images that are kept or rejected.</summary>
    public int DecidedCount => TotalCount - OpenCount;

    /// <summary>Number of kept images that are assigned to at least one name or to "All".</summary>
    public int AssignedCount => KeptCount - UnassignedCount;

    /// <summary>How far the selecting is, such as "348 / 480".</summary>
    public string SelectStepText => $"{DecidedCount} / {TotalCount}";

    /// <summary>What refining works on, such as "96 kept".</summary>
    public string RefineStepText => _texts.Format("Step_KeptCount", ("count", KeptCount));

    /// <summary>How far the assigning is, such as "60 / 96".</summary>
    public string AssignStepText => $"{AssignedCount} / {KeptCount}";

    /// <summary>Share of the images that are decided, from 0 to 1.</summary>
    public double SelectProgress => Share(DecidedCount, TotalCount);

    /// <summary>Share of the running refining pass that is done, from 0 to 1; 0 outside of refining.</summary>
    public double RefineProgress => IsRefineMode ? Share(_index, _sequence.Count) : 0;

    /// <summary>Share of the kept images that are assigned, from 0 to 1.</summary>
    public double AssignProgress => Share(AssignedCount, KeptCount);

    /// <summary>How far the selecting is, in a sentence.</summary>
    public string DecidedText => _texts.Format("Overview_Decided", ("decided", DecidedCount), ("total", TotalCount));

    /// <summary>How far the assigning is, in a sentence.</summary>
    public string AssignedText => _texts.Format("Overview_Assigned", ("assigned", AssignedCount), ("kept", KeptCount));

    /// <summary>Number of changes "save selection" would still carry out.</summary>
    public int PendingChanges => _tally.PendingChanges;

    /// <summary>Number of kept images that are not assigned to anyone.</summary>
    public int UnassignedCount => _tally.Unassigned;

    /// <summary>True if there are kept images without a name to look through.</summary>
    public bool HasUnassignedImages => UnassignedCount > 0;

    /// <summary>
    /// Number of kept images that finalizing would put into no folder: the unassigned ones and,
    /// as long as there are neither names nor a folder for "All", the ones assigned to "All".
    /// </summary>
    public int WithoutFolderCount => _tally.WithoutFolder;

    /// <summary>True if the selection differs from what is in the target folder.</summary>
    public bool HasPendingChanges => PendingChanges > 0;

    /// <summary>The number of unsaved changes, in words.</summary>
    public string PendingText => PendingChanges == 0
        ? _texts.Text("Review_Pending_None")
        : _texts.Plural("Review_Pending", PendingChanges);

    /// <summary>The recipients to choose from while assigning, "All" last.</summary>
    public IReadOnlyList<RecipientChoice> RecipientChoices { get; private set; } = [];

    /// <summary>True if the source folders contain no images at all.</summary>
    public bool IsEmptyProject => _project.Catalog.Images.Count == 0;

    /// <summary>True after the last image of a pass, when the overview sums it up.</summary>
    public bool IsSummaryVisible => !IsEmptyProject && Current is null;

    /// <summary>Heading of the overview: what has just been finished, or simply its name.</summary>
    public string OverviewTitle => _texts.Text((IsSummaryVisible, Mode) switch
    {
        (false, _) => "Step_Overview",
        (true, ReviewMode.Refine) => "Summary_Title_Refine",
        (true, ReviewMode.Assign) => "Summary_Title_Assign",
        _ => "Summary_Title_All",
    });

    /// <summary>What the user should do next, in one sentence.</summary>
    public string SummaryHint => _texts.Text(NextStepKey());

    /// <summary>Label of the button that starts a refining pass, or goes back to the one that is running.</summary>
    public string RefineLabel => _texts.Text(IsRefineMode && IsSummaryVisible ? "Summary_RefineAgain" : "Review_Refine");

    /// <summary>True if there are images without a decision to jump to.</summary>
    public bool HasOpenImages => OpenCount > 0;

    /// <summary>True if jumping to the open images is the one step the overview recommends.</summary>
    public bool CanJumpToOpen => IsAllMode && HasOpenImages;

    /// <summary>True if saving the selection is the one step the summary recommends.</summary>
    public bool IsSavingNextStep => !IsAssignMode && !CanJumpToOpen && HasPendingChanges;

    /// <summary>True if assigning names is the one step the summary recommends.</summary>
    public bool IsAssigningNextStep => !IsAssignMode && !CanJumpToOpen && !HasPendingChanges && KeptCount > 0;

    /// <summary>
    /// Scans the source folders and shows the first image that has no decision yet. Returns false
    /// if the user stopped the scan; the page then still shows what it showed before.
    /// </summary>
    public async Task<bool> LoadImagesAsync()
    {
        using (var busy = _shell.ShowBusy(_texts.Text("Busy_Scanning"), canCancel: true, isReadOnly: true))
        {
            var progress = new Progress<int>(count => busy.Status = _texts.Plural("Busy_ImagesFound", count));
            try
            {
                await _project.ScanAsync(progress, busy.CancellationToken);
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }

        _undoStack.Clear();
        var images = _project.Catalog.Images;
        EnterMode(ReviewMode.All, images, FirstIndexWhere(images, state => state.Decision == Decision.Open));

        if (_project.Catalog.UnreadableSources.Count > 0)
        {
            await _shell.InformAsync(
                _texts.Text("Review_UnreadableSources_Title"),
                _texts.Text("Review_UnreadableSources_Message"),
                _project.Catalog.UnreadableSources.Select(source => source.Path).ToList());
        }

        return true;
    }

    /// <summary>Shows the image with the given full path, if it is among the images of the project.</summary>
    public void ShowImage(string fullPath)
    {
        var images = _project.Catalog.Images;
        for (var index = 0; index < images.Count; index++)
        {
            if (PathRules.AreSame(images[index].FullPath, fullPath))
            {
                EnterMode(ReviewMode.All, images, index);
                return;
            }
        }
    }

    /// <summary>Adds the image shown to a recipient, or takes it away again, by number key: 1–9 for the recipients in order, 0 for "All".</summary>
    public void AssignByNumber(int number)
    {
        if (RequiresProject())
        {
            return;
        }

        var recipients = _project.Project.Snapshot.Recipients;
        if (number == 0)
        {
            ToggleAssignment(Recipient.AllId);
        }
        else if (number <= Math.Min(recipients.Count, HighestNumberShortcut))
        {
            ToggleAssignment(recipients[number - 1].Id);
        }
    }

    /// <inheritdoc />
    public override void RefreshTexts() => RaiseStateChanged();

    /// <inheritdoc />
    public void Dispose() => _display.Dispose();

    /// <summary>Puts the hint shown away for good.</summary>
    [RelayCommand]
    private void AcknowledgeHint()
    {
        if (CurrentHint is { } hint)
        {
            MarkHintSeen(hint);
        }
    }

    /// <summary>Puts all hints away for good.</summary>
    [RelayCommand]
    private void SwitchHintsOff()
    {
        _hints.SwitchOff();
        RaiseHintChanged();
    }

    [RelayCommand]
    private void Keep() => Decide(Decision.Keep);

    [RelayCommand]
    private void Reject() => Decide(Decision.Reject);

    /// <summary>Goes on to the next image; from the overview, back to the image it was opened on.</summary>
    [RelayCommand]
    private void Next() => MoveTo(_isOverviewRequested ? _index : _index + 1);

    /// <summary>Goes back to the previous image; from the overview, back to the image it was opened on.</summary>
    [RelayCommand]
    private void Previous()
    {
        if (CurrentHint == Hint.Undo)
        {
            // Going back is one of the two ways the hint names, so it has done its job.
            MarkHintSeen(Hint.Undo);
        }

        MoveTo(_isOverviewRequested ? _index : _index - 1);
    }

    /// <summary>Shows the overview in place of the picture. The pass stays where it is, to be continued later.</summary>
    [RelayCommand]
    private void ShowOverview()
    {
        if (RequiresProject() || IsEmptyProject)
        {
            return;
        }

        _isOverviewRequested = true;
        RaiseStateChanged();
    }

    /// <summary>
    /// Shows the pictures to select from: the one last looked at, or after a finished pass
    /// the first open one. If none is open, the first picture.
    /// </summary>
    [RelayCommand]
    private void ShowSelection()
    {
        var images = _project.Catalog.Images;
        if (Current is { } shown)
        {
            EnterMode(ReviewMode.All, images, IndexOf(images, shown.Key));
            return;
        }

        var firstOpen = FirstIndexWhere(images, state => state.Decision == Decision.Open);
        EnterMode(ReviewMode.All, images, firstOpen < images.Count ? firstOpen : 0);
    }

    /// <summary>Switches refining on or off by key.</summary>
    [RelayCommand]
    private void ToggleRefine()
    {
        if (IsRefineStepActive)
        {
            ShowSelection();
        }
        else
        {
            ShowRefining();
        }
    }

    /// <summary>
    /// Shows the pictures to refine the selection: goes back into the pass that is running,
    /// or starts a new one over the images that are kept right now.
    /// </summary>
    [RelayCommand]
    private void ShowRefining()
    {
        if (RequiresProject())
        {
            return;
        }

        if (IsRefineMode && Current is not null)
        {
            MoveTo(_index);
        }
        else
        {
            EnterMode(ReviewMode.Refine, KeptImages(), index: 0);
        }
    }

    /// <summary>
    /// Shows the pictures to assign names: goes back into the pass that is running, or starts
    /// a new one at the first kept image without a name. If all have one, at the first kept image.
    /// </summary>
    [RelayCommand]
    private async Task ShowAssigningAsync()
    {
        if (RequiresProject())
        {
            return;
        }

        if (IsAssignMode && Current is not null)
        {
            MoveTo(_index);
            return;
        }

        if (_project.Project.Snapshot.Recipients.Count == 0)
        {
            await ManageRecipientsAsync();
        }

        var kept = KeptImages();
        var firstUnassigned = FirstIndexWhere(kept, state => state.AssignedTo.IsEmpty);
        EnterMode(ReviewMode.Assign, kept, firstUnassigned < kept.Count ? firstUnassigned : 0);
    }

    /// <summary>Looks through the kept images assigned to one name, to check them before finalizing.</summary>
    [RelayCommand]
    private void ViewRecipientImages(RecipientChoice choice)
    {
        ViewAssignedImages(choice.Id, state => state.AssignedTo.Contains(choice.Id));
    }

    /// <summary>Looks through the kept images that have no name yet.</summary>
    [RelayCommand]
    private void ViewUnassignedImages()
    {
        ViewAssignedImages(UnassignedId, state => state.AssignedTo.IsEmpty);
    }

    /// <summary>Goes back from the images of one name to all kept images.</summary>
    [RelayCommand]
    private void ViewAllKeptImages() => EnterMode(ReviewMode.Assign, KeptImages(), index: 0);

    [RelayCommand]
    private void JumpToFirstOpen()
    {
        var images = _project.Catalog.Images;
        EnterMode(ReviewMode.All, images, FirstIndexWhere(images, state => state.Decision == Decision.Open));
    }

    [RelayCommand]
    private void AssignTo(RecipientChoice choice) => ToggleAssignment(choice.Id);

    [RelayCommand]
    private void AssignToAll() => ToggleAssignment(Recipient.AllId);

    [RelayCommand]
    private void ClearAssignment() => ChangeAssignment(key => _project.Project.ClearAssignments(key));

    [RelayCommand]
    private void Undo()
    {
        if (!_undoStack.TryPop(out var earlier))
        {
            return;
        }

        _project.Project.RestoreState(earlier);
        MarkHintSeen(Hint.Undo);

        var index = IndexOf(_sequence, earlier.Key);
        MoveTo(index < _sequence.Count ? index : _index);
    }

    [RelayCommand]
    private async Task SaveSelectionAsync()
    {
        if (RequiresProject())
        {
            return;
        }

        if (!HasPendingChanges)
        {
            StatusText = _texts.Text("Status_NothingToSave");
            return;
        }

        MarkHintSeen(Hint.Save);
        await ShowReportAsync(await _copying.SaveSelectionAsync(), "Status_SelectionSaved");
    }

    [RelayCommand]
    private async Task FinalizeAsync()
    {
        if (RequiresProject())
        {
            return;
        }

        MarkHintSeen(Hint.Finalize);
        if (await _copying.FinalizeAsync() is { } report)
        {
            await ShowReportAsync(report, "Status_Finalized");
        }
    }

    [RelayCommand]
    private async Task ManageRecipientsAsync()
    {
        if (RequiresProject())
        {
            return;
        }

        var editor = new RecipientsViewModel(_project.Project, _texts, _shell);
        RecipientsEditor = editor;
        await editor.Closed;
        RecipientsEditor = null;
        RaiseStateChanged();
    }

    [RelayCommand]
    private void OpenTargetFolder()
    {
        if (!RequiresProject() && !_fileManager.ShowFolder(TargetFolder))
        {
            StatusText = _texts.Text("Status_CannotOpenFolder");
        }
    }

    [RelayCommand]
    private void EditSourceFolders()
    {
        if (!RequiresProject())
        {
            EditSourceFoldersRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private CatalogImage? Current => _index < _sequence.Count ? _sequence[_index] : null;

    private ImageState? CurrentState => Current is { } current ? _project.Project.Snapshot.StateOf(current.Key) : null;

    /// <summary>
    /// The first hint that fits what is shown and that the user has not dealt with; null if there
    /// is none. The preview has no hints: its first decision leads to creating a project.
    /// </summary>
    private Hint? CurrentHint
    {
        get
        {
            if (IsPreview)
            {
                return null;
            }

            foreach (var hint in Enum.GetValues<Hint>())
            {
                if (_hints.IsWanted(hint) && IsFitting(hint))
                {
                    return hint;
                }
            }

            return null;
        }
    }

    /// <summary>True if the hint says something about what is on screen right now.</summary>
    private bool IsFitting(Hint hint)
    {
        return hint switch
        {
            Hint.Decide => IsSelectStepActive && IsImageShown,
            Hint.Refine => IsRefineStepActive && IsImageShown,
            Hint.Undo => CanDecide && _undoStack.Count > 0,
            Hint.Save => IsOverviewVisible && HasPendingChanges,
            Hint.Finalize => IsOverviewVisible && IsAssignMode && AssignedCount > 0,
            _ => false,
        };
    }

    /// <summary>The user has acknowledged the hint or done what it describes; it is not shown again.</summary>
    private void MarkHintSeen(Hint hint)
    {
        _hints.MarkSeen(hint);
        RaiseHintChanged();
    }

    private void RaiseHintChanged()
    {
        OnPropertyChanged(nameof(IsHintVisible));
        OnPropertyChanged(nameof(HintText));
    }

    /// <summary>
    /// In the preview nothing can be decided, saved or assigned: there is no project to hold it.
    /// Asks for one instead and returns true, so that the caller leaves the action to be repeated
    /// once the project exists. Returns false if a project is open.
    /// </summary>
    private bool RequiresProject(Decision? decision = null)
    {
        if (!IsPreview)
        {
            return false;
        }

        ProjectRequired?.Invoke(this, new ProjectRequiredEventArgs(Current?.FullPath, decision));
        return true;
    }

    private void Decide(Decision decision)
    {
        if (!CanDecide || CurrentState is not { } state || RequiresProject(decision))
        {
            return;
        }

        _undoStack.Push(state);
        _project.Project.SetDecision(state.Key, decision);
        MarkHintSeen(IsRefineMode ? Hint.Refine : Hint.Decide);
        FlashFeedbackAsync(decision).Forget(_shell.ReportUnexpected);
        MoveTo(_index + 1);
    }

    /// <summary>
    /// Adds the image shown to a recipient or takes it away again. The image stays on screen,
    /// because it may belong to several recipients; moving on is a separate step.
    /// </summary>
    private void ToggleAssignment(string recipientId)
    {
        ChangeAssignment(key => _project.Project.ToggleAssignment(key, recipientId));
    }

    private void ChangeAssignment(Action<ImageKey> change)
    {
        if (RequiresProject() || !CanAssign || CurrentState is not { } state)
        {
            return;
        }

        _undoStack.Push(state);
        change(state.Key);
        MoveTo(_index);
    }

    private void ViewAssignedImages(string recipientId, Func<ImageState, bool> isIncluded)
    {
        var snapshot = _project.Project.Snapshot;
        var images = KeptImages().Where(image => isIncluded(snapshot.StateOf(image.Key))).ToList();
        if (images.Count > 0)
        {
            EnterMode(ReviewMode.Assign, images, index: 0, recipientId);
        }
    }

    /// <summary>Returns whose images are looked through, in words, or null if it is not a single name's.</summary>
    private string? ViewedRecipientText()
    {
        if (!IsViewingRecipient)
        {
            return null;
        }

        if (_viewedRecipientId == UnassignedId)
        {
            return _texts.Text("Review_Viewing_Unassigned");
        }

        // A name deleted in the meantime is no longer among the choices.
        var viewed = RecipientChoices.FirstOrDefault(choice => choice.Id == _viewedRecipientId);
        return viewed is null ? null : _texts.Format("Review_Viewing_Recipient", ("name", viewed.Name));
    }

    private void EnterMode(ReviewMode mode, IReadOnlyList<CatalogImage> sequence, int index, string? viewedRecipientId = null)
    {
        Mode = mode;
        _viewedRecipientId = viewedRecipientId;
        _sequence = sequence;
        StatusText = string.Empty;
        MoveTo(index);
    }

    private void MoveTo(int index)
    {
        _isOverviewRequested = false;
        _index = Math.Clamp(index, 0, _sequence.Count);

        if (IsAllMode && Current is { } current)
        {
            _project.Project.SetLastPosition(current.Key);
        }

        _display.Show(Current?.FullPath, PathsAroundCurrent());
        RaiseStateChanged();
    }

    private List<string> PathsAroundCurrent()
    {
        var first = Math.Max(0, _index - ImagesKeptBehind);
        var last = Math.Min(_sequence.Count - 1, _index + ImagesPreloadedAhead);
        var paths = new List<string>();
        for (var index = first; index <= last; index++)
        {
            paths.Add(_sequence[index].FullPath);
        }

        return paths;
    }

    private async Task FlashFeedbackAsync(Decision decision)
    {
        var version = ++_feedbackVersion;
        Feedback = decision;
        await Task.Delay(FeedbackDuration);

        if (version == _feedbackVersion)
        {
            Feedback = null;
        }
    }

    private async Task ShowReportAsync(CopyReport report, string successKey)
    {
        RaiseStateChanged();
        StatusText = _copying.Describe(report, successKey);
        await _copying.ShowFailuresAsync(report);
    }

    private List<CatalogImage> KeptImages()
    {
        var snapshot = _project.Project.Snapshot;
        return _project.Catalog.Images.Where(image => snapshot.StateOf(image.Key).Decision == Decision.Keep).ToList();
    }

    /// <summary>Returns the index of the first image whose state matches, or the count if none does.</summary>
    private int FirstIndexWhere(IReadOnlyList<CatalogImage> images, Func<ImageState, bool> predicate)
    {
        var snapshot = _project.Project.Snapshot;
        for (var index = 0; index < images.Count; index++)
        {
            if (predicate(snapshot.StateOf(images[index].Key)))
            {
                return index;
            }
        }

        return images.Count;
    }

    /// <summary>Returns the index of the image with the key, or the count if it is not in the list.</summary>
    private static int IndexOf(IReadOnlyList<CatalogImage> images, ImageKey key)
    {
        for (var index = 0; index < images.Count; index++)
        {
            if (images[index].Key == key)
            {
                return index;
            }
        }

        return images.Count;
    }

    private static double Share(int part, int whole) => whole == 0 ? 0 : (double)part / whole;

    private string NextStepKey()
    {
        if (IsAssignMode)
        {
            return WithoutFolderCount > 0 ? "Summary_Hint_Unassigned"
                : _project.PendingFinalizeChanges > 0 ? "Summary_Hint_Finalize"
                : "Summary_Hint_Done";
        }

        return CanJumpToOpen ? "Summary_Hint_OpenLeft"
            : HasPendingChanges ? "Summary_Hint_Save"
            : KeptCount > 0 ? "Summary_Hint_Assign"
            : "Summary_Hint_NothingKept";
    }

    private void RaiseStateChanged()
    {
        _tally = ReviewTally.Of(_project);
        RecipientChoices = BuildRecipientChoices();

        OnPropertyChanged(string.Empty);
    }

    private List<RecipientChoice> BuildRecipientChoices()
    {
        var snapshot = _project.Project.Snapshot;
        var assignedTo = CurrentState?.AssignedTo ?? StringSet.Empty;
        var choices = snapshot.Recipients
            .Select((recipient, index) => new RecipientChoice(
                recipient.Id,
                recipient.Name,
                RecipientIconGlyphs.GlyphOf(recipient.Icon),
                index < HighestNumberShortcut ? (index + 1).ToString(_texts.Language) : string.Empty,
                _tally.AssignedTo(recipient.Id),
                assignedTo.Contains(recipient.Id)))
            .ToList();

        choices.Add(new RecipientChoice(
            Recipient.AllId,
            _texts.Text("Recipient_All"),
            RecipientIconGlyphs.All,
            "0",
            _tally.AssignedTo(Recipient.AllId),
            assignedTo.Contains(Recipient.AllId)));

        return choices;
    }
}
