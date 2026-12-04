using AssetManagement.Domain.Entities.Assets;

namespace AssetManagement.Domain.Entities.Inventories;

/// <summary>
/// One asset on an inventory sheet.
/// </summary>
/// <remarks>
/// The asset data is copied when the item is created, so that later changes
/// of the asset do not change what was expected or counted.
/// </remarks>
public sealed class InventoryItem
{
    public const int NoteMaxLength = 500;
    private const int UserNameMaxLength = 250;

    public Guid Id { get; private set; }

    public Guid InventoryId { get; private set; }

    public Guid AssetId { get; private set; }

    public int InventoryNumber { get; private set; }

    public string AssetName { get; private set; } = null!;

    public AssetType AssetType { get; private set; }

    public string Manufacturer { get; private set; } = null!;

    public string Model { get; private set; } = null!;

    public string SerialNumber { get; private set; } = null!;

    public string? RfidTagId { get; private set; }

    /// <summary>
    /// The status of the asset when the item was created.
    /// </summary>
    public AssetStatus AssetStatusAtStart { get; private set; }

    /// <summary>
    /// The responsible store of the asset when the item was created.
    /// </summary>
    public Guid AssignedStoreIdAtStart { get; private set; }

    /// <summary>
    /// True when the item comes from the snapshot taken when the inventory started.
    /// </summary>
    public bool IsExpected { get; private set; }

    public InventoryItemResult Result { get; private set; }

    /// <summary>
    /// The user who set the result. Null while pending, and when a pending
    /// item became missing because the counting was submitted.
    /// </summary>
    public Guid? CheckedByUserId { get; private set; }

    public string? CheckedByUserName { get; private set; }

    public DateTime? CheckedAtUtc { get; private set; }

    public string? Note { get; private set; }

    private InventoryItem()
    {
    }

    private InventoryItem(Guid inventoryId, Asset asset, bool isExpected, InventoryItemResult result)
    {
        Id = Guid.NewGuid();
        InventoryId = inventoryId;
        AssetId = asset.Id;
        InventoryNumber = asset.InventoryNumber;
        AssetName = asset.AssetName;
        AssetType = asset.AssetType;
        Manufacturer = asset.Manufacturer;
        Model = asset.Model;
        SerialNumber = asset.SerialNumber;
        RfidTagId = asset.RfidTagId;
        AssetStatusAtStart = asset.AssetStatus;
        AssignedStoreIdAtStart = asset.AssignedStoreId;
        IsExpected = isExpected;
        Result = result;
    }

    internal static InventoryItem CreateExpected(Guid inventoryId, Asset asset)
    {
        ArgumentNullException.ThrowIfNull(asset);

        return new InventoryItem(inventoryId, asset, isExpected: true, InventoryItemResult.Pending);
    }

    internal static InventoryItem CreateUnexpected(Guid inventoryId, Asset asset, Guid userId, string userName, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(asset);

        var item = new InventoryItem(inventoryId, asset, isExpected: false, InventoryItemResult.Unexpected);
        item.SetChecked(userId, userName, nowUtc);

        return item;
    }

    /// <summary>
    /// True when the item is missing because it was still pending when the counting was submitted.
    /// </summary>
    public bool IsMissingBySubmission => Result == InventoryItemResult.Missing && CheckedByUserId is null;

    internal void Mark(InventoryItemResult result, string? note, Guid userId, string userName, DateTime nowUtc)
    {
        if (!IsExpected)
        {
            throw new InventoryStateConflictException("An unexpected item cannot be marked; it can only be removed.");
        }

        if (result is not (InventoryItemResult.Pending or InventoryItemResult.Found or InventoryItemResult.Missing))
        {
            throw new ArgumentException("An expected item can only be pending, found or missing.", nameof(result));
        }

        Result = result;
        Note = NormalizeNote(note);

        if (result == InventoryItemResult.Pending)
        {
            CheckedByUserId = null;
            CheckedByUserName = null;
            CheckedAtUtc = null;
            return;
        }

        SetChecked(userId, userName, nowUtc);
    }

    internal void MarkFoundByScan(Guid userId, string userName, DateTime nowUtc)
    {
        Result = InventoryItemResult.Found;
        SetChecked(userId, userName, nowUtc);
    }

    internal void MarkMissingBySubmission()
    {
        Result = InventoryItemResult.Missing;
        CheckedByUserId = null;
        CheckedByUserName = null;
        CheckedAtUtc = null;
    }

    internal void ResetToPending()
    {
        Result = InventoryItemResult.Pending;
    }

    private void SetChecked(Guid userId, string userName, DateTime nowUtc)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("The user identifier cannot be empty.", nameof(userId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(userName);

        CheckedByUserId = userId;
        CheckedByUserName = Truncate(userName.Trim(), UserNameMaxLength);
        CheckedAtUtc = nowUtc;
    }

    private static string? NormalizeNote(string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            return null;
        }

        var trimmed = note.Trim();

        if (trimmed.Length > NoteMaxLength)
        {
            throw new ArgumentException($"The note cannot be longer than {NoteMaxLength} characters.", nameof(note));
        }

        return trimmed;
    }

    private static string Truncate(string value, int maxLength) => value.Length <= maxLength ? value : value[..maxLength];
}
