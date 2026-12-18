using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Stores;

namespace AssetManagement.Domain.Entities.Inventories;

/// <summary>
/// An inventory (leltár) of the assets of one responsible store.
/// </summary>
/// <remarks>
/// When the inventory starts, the active assets (In_Store, Used_In_Store) of the
/// selected categories become the expected items. The counting marks them as
/// found or missing, and assets found but not expected are recorded as unexpected.
/// The inventory never changes an asset: missing and unexpected assets are only listed.
/// </remarks>
public sealed class Inventory
{
    public const int CodeMaxLength = 50;
    public const int NoteMaxLength = 1000;
    private const int UserNameMaxLength = 250;

    private readonly List<InventoryItem> _items = [];

    public Guid Id { get; private set; }

    /// <summary>
    /// The business identifier, such as LT-2026-000001.
    /// </summary>
    public string Code { get; private set; } = null!;

    public InventoryType Type { get; private set; }

    public InventoryStatus Status { get; private set; }

    /// <summary>
    /// The responsible store whose assets are counted.
    /// </summary>
    public Guid StoreId { get; private set; }

    public Store Store { get; private set; } = null!;

    /// <summary>
    /// The asset categories counted.
    /// </summary>
    public IReadOnlyList<AssetType> AssetTypes { get; private set; } = [];

    public DateOnly DueDate { get; private set; }

    public string? Note { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public string CreatedByUserName { get; private set; } = null!;

    public DateTime CreatedAtUtc { get; private set; }

    public Guid? SubmittedByUserId { get; private set; }

    public string? SubmittedByUserName { get; private set; }

    public DateTime? SubmittedAtUtc { get; private set; }

    /// <summary>
    /// The user who approved or cancelled the inventory.
    /// </summary>
    public Guid? ClosedByUserId { get; private set; }

    public string? ClosedByUserName { get; private set; }

    public DateTime? ClosedAtUtc { get; private set; }

    /// <summary>
    /// When the reminder e-mail before the due date was sent.
    /// </summary>
    public DateTime? ReminderSentAtUtc { get; private set; }

    /// <summary>
    /// Changes on every status change, so that two concurrent status changes cannot both succeed.
    /// </summary>
    public Guid ConcurrencyStamp { get; private set; }

    public IReadOnlyCollection<InventoryItem> Items => _items.AsReadOnly();

    public bool IsOpen => Status is InventoryStatus.InProgress or InventoryStatus.Submitted;

    private Inventory()
    {
    }

    /// <summary>
    /// The asset types that can be counted: every type except Unknown.
    /// </summary>
    public static IReadOnlyList<AssetType> CountableAssetTypes { get; } =
        Enum.GetValues<AssetType>().Where(type => type != AssetType.Unknown).ToArray();

    /// <summary>
    /// The statuses in which an asset is expected to be physically at its store.
    /// </summary>
    public static bool IsExpectedStatus(AssetStatus status) =>
        status is AssetStatus.In_Store or AssetStatus.Used_In_Store;

    /// <summary>
    /// Starts an inventory and takes the snapshot of the expected assets.
    /// </summary>
    /// <param name="code">The business identifier.</param>
    /// <param name="type">The inventory type.</param>
    /// <param name="storeId">The responsible store.</param>
    /// <param name="assetTypes">The categories to count. Required for a store inventory; an IT inventory without a selection covers every category.</param>
    /// <param name="dueDate">The due date, today or later.</param>
    /// <param name="today">Today's date in the local time zone.</param>
    /// <param name="note">An optional note.</param>
    /// <param name="storeAssets">The assets of the store. Only active assets of the selected categories become items.</param>
    public static Inventory Start(
        string code,
        InventoryType type,
        Guid storeId,
        IReadOnlyCollection<AssetType> assetTypes,
        DateOnly dueDate,
        DateOnly today,
        string? note,
        IEnumerable<Asset> storeAssets,
        Guid userId,
        string userName,
        DateTime nowUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentNullException.ThrowIfNull(assetTypes);
        ArgumentNullException.ThrowIfNull(storeAssets);
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);

        if (code.Trim().Length > CodeMaxLength)
        {
            throw new ArgumentException($"The code cannot be longer than {CodeMaxLength} characters.", nameof(code));
        }

        if (type is not (InventoryType.It or InventoryType.Store))
        {
            throw new ArgumentException("The inventory type must be IT or Store.", nameof(type));
        }

        if (storeId == Guid.Empty)
        {
            throw new ArgumentException("The store identifier cannot be empty.", nameof(storeId));
        }

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("The user identifier cannot be empty.", nameof(userId));
        }

        if (dueDate < today)
        {
            throw new ArgumentException("The due date cannot be in the past.", nameof(dueDate));
        }

        // An IT inventory without a selection covers every category (for older API clients).
        var selectedTypes = type == InventoryType.It && assetTypes.Count == 0
            ? CountableAssetTypes
            : ValidateAssetTypes(assetTypes);

        var inventory = new Inventory
        {
            Id = Guid.NewGuid(),
            Code = code.Trim(),
            Type = type,
            Status = InventoryStatus.InProgress,
            StoreId = storeId,
            AssetTypes = selectedTypes,
            DueDate = dueDate,
            Note = NormalizeText(note, NoteMaxLength, nameof(note)),
            CreatedByUserId = userId,
            CreatedByUserName = Truncate(userName.Trim(), UserNameMaxLength),
            CreatedAtUtc = nowUtc,
            ConcurrencyStamp = Guid.NewGuid()
        };

        var expectedAssets = storeAssets
            .Where(asset => asset.AssignedStoreId == storeId)
            .Where(asset => IsExpectedStatus(asset.AssetStatus))
            .Where(asset => selectedTypes.Contains(asset.AssetType))
            .DistinctBy(asset => asset.Id)
            .OrderBy(asset => asset.AssetType)
            .ThenBy(asset => asset.InventoryNumber);

        foreach (var asset in expectedAssets)
        {
            inventory._items.Add(InventoryItem.CreateExpected(inventory.Id, asset));
        }

        return inventory;
    }

    /// <summary>
    /// Sets the result of an expected item: found, missing, or back to pending.
    /// </summary>
    public InventoryItem MarkItem(Guid itemId, InventoryItemResult result, string? note, Guid userId, string userName, DateTime nowUtc)
    {
        EnsureStatus(InventoryStatus.InProgress, "Items can only be marked while the inventory is in progress.");

        var item = GetItem(itemId);
        item.Mark(result, note, userId, userName, nowUtc);

        return item;
    }

    /// <summary>
    /// Records a scanned asset: marks an expected item as found, or adds an unexpected item.
    /// </summary>
    public (InventoryItem Item, InventoryScanOutcome Outcome) RegisterScan(Asset asset, Guid userId, string userName, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(asset);
        EnsureStatus(InventoryStatus.InProgress, "Assets can only be scanned while the inventory is in progress.");

        var existing = _items.FirstOrDefault(item => item.AssetId == asset.Id);

        if (existing is not null)
        {
            if (!existing.IsExpected)
            {
                return (existing, InventoryScanOutcome.AlreadyUnexpected);
            }

            if (existing.Result == InventoryItemResult.Found)
            {
                return (existing, InventoryScanOutcome.AlreadyFound);
            }

            existing.MarkFoundByScan(userId, userName, nowUtc);
            return (existing, InventoryScanOutcome.Found);
        }

        var unexpected = InventoryItem.CreateUnexpected(Id, asset, userId, userName, nowUtc);
        _items.Add(unexpected);

        return (unexpected, InventoryScanOutcome.Unexpected);
    }

    /// <summary>
    /// Removes an unexpected item that was recorded by mistake.
    /// </summary>
    public InventoryItem RemoveUnexpectedItem(Guid itemId)
    {
        EnsureStatus(InventoryStatus.InProgress, "Items can only be removed while the inventory is in progress.");

        var item = GetItem(itemId);

        if (item.IsExpected)
        {
            throw new InventoryStateConflictException("Only unexpected items can be removed.");
        }

        _items.Remove(item);

        return item;
    }

    /// <summary>
    /// Finishes the counting. Items still pending become missing.
    /// </summary>
    public void Submit(Guid userId, string userName, DateTime nowUtc)
    {
        EnsureStatus(InventoryStatus.InProgress, "Only an inventory in progress can be submitted.");
        ValidateUser(userId, userName);

        foreach (var item in _items.Where(item => item.Result == InventoryItemResult.Pending))
        {
            item.MarkMissingBySubmission();
        }

        Status = InventoryStatus.Submitted;
        SubmittedByUserId = userId;
        SubmittedByUserName = Truncate(userName.Trim(), UserNameMaxLength);
        SubmittedAtUtc = nowUtc;
        ConcurrencyStamp = Guid.NewGuid();
    }

    /// <summary>
    /// Sends a submitted inventory back for counting. Items that became missing only
    /// because of the submission become pending again.
    /// </summary>
    public void Reopen()
    {
        EnsureStatus(InventoryStatus.Submitted, "Only a submitted inventory can be sent back for counting.");

        foreach (var item in _items.Where(item => item.IsMissingBySubmission))
        {
            item.ResetToPending();
        }

        Status = InventoryStatus.InProgress;
        SubmittedByUserId = null;
        SubmittedByUserName = null;
        SubmittedAtUtc = null;
        ConcurrencyStamp = Guid.NewGuid();
    }

    /// <summary>
    /// Approves the result and closes the inventory.
    /// </summary>
    public void Approve(Guid userId, string userName, DateTime nowUtc)
    {
        EnsureStatus(InventoryStatus.Submitted, "Only a submitted inventory can be approved.");
        Close(InventoryStatus.Approved, userId, userName, nowUtc);
    }

    /// <summary>
    /// Cancels an open inventory.
    /// </summary>
    public void Cancel(Guid userId, string userName, DateTime nowUtc)
    {
        if (!IsOpen)
        {
            throw new InventoryStateConflictException("Only an open inventory can be cancelled.");
        }

        Close(InventoryStatus.Cancelled, userId, userName, nowUtc);
    }

    public void MarkReminderSent(DateTime nowUtc)
    {
        ReminderSentAtUtc = nowUtc;
    }

    private void Close(InventoryStatus status, Guid userId, string userName, DateTime nowUtc)
    {
        ValidateUser(userId, userName);

        Status = status;
        ClosedByUserId = userId;
        ClosedByUserName = Truncate(userName.Trim(), UserNameMaxLength);
        ClosedAtUtc = nowUtc;
        ConcurrencyStamp = Guid.NewGuid();
    }

    private InventoryItem GetItem(Guid itemId)
    {
        return _items.FirstOrDefault(item => item.Id == itemId)
            ?? throw new InventoryItemNotFoundException(Id, itemId);
    }

    private void EnsureStatus(InventoryStatus expected, string message)
    {
        if (Status != expected)
        {
            throw new InventoryStateConflictException(message);
        }
    }

    private static void ValidateUser(Guid userId, string userName)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("The user identifier cannot be empty.", nameof(userId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(userName);
    }

    private static AssetType[] ValidateAssetTypes(IReadOnlyCollection<AssetType> assetTypes)
    {
        if (assetTypes.Count == 0)
        {
            throw new ArgumentException("At least one asset category must be selected.", nameof(assetTypes));
        }

        if (assetTypes.Any(type => !Enum.IsDefined(type) || type == AssetType.Unknown))
        {
            throw new ArgumentException("Only known asset categories can be counted.", nameof(assetTypes));
        }

        return assetTypes.Distinct().Order().ToArray();
    }

    private static string? NormalizeText(string? value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();

        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"The value cannot be longer than {maxLength} characters.", parameterName);
        }

        return trimmed;
    }

    private static string Truncate(string value, int maxLength) => value.Length <= maxLength ? value : value[..maxLength];
}
