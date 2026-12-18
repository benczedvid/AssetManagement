using AssetManagement.Domain.Entities.Assets.Exceptions;
using AssetManagement.Domain.Entities.Catalog;
using AssetManagement.Domain.Entities.Stores;
using AssetManagement.Domain.Entities.Users;
using AssetManagement.Domain.Entities.Vendors;

namespace AssetManagement.Domain.Entities.Assets;

public sealed class Asset
{
    public Guid Id { get; private set; }

    /// <summary>
    /// Gets the inventory number of the asset.
    /// </summary>
    /// <remarks>
    /// The value is assigned by the database when the asset is first saved,
    /// starting from 1 and increasing by one for each new asset.
    /// It is never changed afterwards. Before the first save its value is 0.
    /// </remarks>
    public int InventoryNumber { get; private set; }
    public string AssetName { get; private set; } = null!;
    public AssetType AssetType { get; private set; }
    public AssetStatus AssetStatus { get; private set; }
    public string Manufacturer { get; private set; } = null!;
    public string Model { get; private set; } = null!;

    /// <summary>
    /// Gets the catalog model of the asset.
    /// </summary>
    /// <remarks>
    /// <see cref="Manufacturer"/> and <see cref="Model"/> keep the names copied from the catalog,
    /// so lists, reports and documents can read them without a join. The value is null only for
    /// assets created before the catalog that could not be matched to a catalog model.
    /// </remarks>
    public Guid? AssetModelId { get; private set; }
    public AssetModel? AssetModel { get; private set; }
    public string SerialNumber { get; private set; } = null!;
    public string? RfidTagId { get; private set; }
    public string? AssignedEmployeeNumber { get; private set; }
    public string? MacAddress { get; private set; }
    public string? WiFiMacAddress { get; private set; }
    public string? Imei { get; private set; }
    public string? OperatingSystem { get; private set; }
    public string? OperatingSystemVersion { get; private set; }

    /// <summary>
    /// Gets when the device last checked in with the MDM system (Intune <c>lastSyncDateTime</c>), in UTC.
    /// </summary>
    /// <remarks>
    /// Set only by the MDM synchronization; null when the device has never been seen in the MDM system.
    /// </remarks>
    public DateTime? LastCheckInTime { get; private set; }
    public Store AssignedStore { get; private set; } = null!;
    public Guid AssignedStoreId { get; private set; }
    public Guid? AssignedUserId { get; private set; }
    public ApplicationUser? AssignedUser { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public Guid? AssignedVendorId { get; private set; }
    public Vendor? AssignedVendor { get; private set; }
    public DateOnly? WarrantyEndDate { get; private set; }
    private Asset()
    {
    }

    private Asset(
        Guid id,
        string assetName,
        AssetType assetType,
        AssetStatus assetStatus,
        string manufacturer,
        string model,
        string serialNumber,
        Guid assignedStoreId,
        string? rfidTagId,
        string? assignedEmployeeNumber,
        Guid? assignedUserId,
        string? macAddress,
        string? wifiMacAddress,
        string? imei,
        string? operatingSystem,
        string? operatingSystemVersion,
        Guid? assignedVendorId,
        DateOnly? warrantyEndDate
        )
    {
        Id = id;
        AssetName = assetName;
        AssetType = assetType;
        AssetStatus = assetStatus;
        Manufacturer = manufacturer;
        Model = model;
        SerialNumber = serialNumber;
        AssignedStoreId = assignedStoreId;
        RfidTagId = rfidTagId;
        AssignedEmployeeNumber = assignedEmployeeNumber;
        AssignedUserId = assignedUserId;
        MacAddress = macAddress;
        WiFiMacAddress = wifiMacAddress;
        Imei = imei;
        OperatingSystem = operatingSystem;
        OperatingSystemVersion = operatingSystemVersion;
        CreatedAtUtc = DateTime.UtcNow;
        AssignedVendorId = assignedVendorId;
        WarrantyEndDate = warrantyEndDate;
    }

    public static Asset Create(
    string assetName,
    AssetType assetType,
    AssetStatus assetStatus,
    string manufacturer,
    string model,
    string serialNumber,
    Guid assignedStoreId,
    string? rfidTagId = null,
    Guid? assignedVendorId = null,
    string? assignedEmployeeNumber = null,
    Guid? assignedUserId = null,
    string? macAddress = null,
    string? wifiMacAddress = null,
    string? imei = null,
    string? operatingSystem = null,
    string? operatingSystemVersion = null,
    DateOnly? warrantyEndDate = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(assetName);
        ArgumentException.ThrowIfNullOrWhiteSpace(manufacturer);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);
        ArgumentException.ThrowIfNullOrWhiteSpace(serialNumber);

        ValidateAssetType(assetType);
        ValidateAssetStatus(assetStatus);

        ValidateOptionalValue(rfidTagId, nameof(rfidTagId));
        ValidateOptionalValue(assignedEmployeeNumber, nameof(assignedEmployeeNumber));
        ValidateOptionalValue(macAddress, nameof(macAddress));
        ValidateOptionalValue(wifiMacAddress, nameof(wifiMacAddress));
        ValidateOptionalValue(imei, nameof(imei));
        ValidateOptionalValue(operatingSystem, nameof(operatingSystem));
        ValidateOptionalValue(operatingSystemVersion, nameof(operatingSystemVersion));

        if (assignedStoreId == Guid.Empty)
        {
            throw new ArgumentException("Store identifier cannot be empty.", nameof(assignedStoreId));
        }

        if (assignedUserId == Guid.Empty)
        {
            throw new ArgumentException("User identifier cannot be empty.", nameof(assignedUserId));
        }

        if (assignedVendorId == Guid.Empty)
        {
            throw new ArgumentException("Vendor identifier cannot be empty.",  nameof(assignedVendorId));
        }


        return new Asset(
            id: Guid.NewGuid(),
            assetName: assetName.Trim(),
            assetType: assetType,
            assetStatus: assetStatus,
            manufacturer: manufacturer.Trim(),
            model: model.Trim(),
            serialNumber: serialNumber.Trim(),
            assignedStoreId: assignedStoreId,
            rfidTagId: rfidTagId?.Trim(),
            assignedEmployeeNumber: assignedEmployeeNumber?.Trim(),
            assignedUserId: assignedUserId,
            macAddress: AssetIdentifierFormat.NormalizeMacAddress(macAddress, nameof(macAddress), "MAC-cím"),
            wifiMacAddress: AssetIdentifierFormat.NormalizeMacAddress(wifiMacAddress, nameof(wifiMacAddress), "Wi-Fi MAC-cím"),
            imei: AssetIdentifierFormat.NormalizeImei(imei, nameof(imei)),
            operatingSystem: operatingSystem?.Trim(),
            operatingSystemVersion: operatingSystemVersion?.Trim(),
            assignedVendorId: assignedVendorId,
            warrantyEndDate: warrantyEndDate);
    }
    /// <summary>
    /// Assigns the asset to an application user and sets its status from the user's store.
    /// </summary>
    /// <remarks>
    /// An asset can belong to at most one user at a time; assigning it to
    /// another user replaces the previous assignment. A user can have any
    /// number of assets. This assignment is independent of the employee
    /// checkout (<see cref="AssignedEmployeeNumber"/>).
    ///
    /// The status becomes <see cref="AssetStatus.Used_In_HQ"/> when the user belongs
    /// to headquarters (999 - Központ), otherwise <see cref="AssetStatus.Used_In_Store"/>.
    /// Only an asset that is at headquarters or in a store (in use or not) can be assigned;
    /// an asset in service, on the way or disposed cannot.
    /// </remarks>
    /// <param name="userId">The application user.</param>
    /// <param name="userIsInHeadquarters">Whether the user's store is headquarters.</param>
    /// <exception cref="ArgumentException">The user identifier is empty.</exception>
    /// <exception cref="AssetStateConflictException">The asset's status does not allow a user assignment.</exception>
    public void AssignToUser(Guid userId, bool userIsInHeadquarters)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User identifier cannot be empty.", nameof(userId));
        }

        EnsureCanBeAssignedToUser();

        AssignedUserId = userId;
        AssetStatus = userIsInHeadquarters ? AssetStatus.Used_In_HQ : AssetStatus.Used_In_Store;
    }

    /// <summary>
    /// Removes the user assignment. The status does not change.
    /// </summary>
    public void UnassignFromUser()
    {
        AssignedUserId = null;
    }

    /// <summary>
    /// Takes the asset back from its user (the recapture document was printed).
    /// </summary>
    /// <remarks>
    /// The user assignment is removed, and an asset in central or store use
    /// goes back to headquarters (<see cref="AssetStatus.In_HQ"/>).
    /// Any other status does not change.
    /// </remarks>
    public void RecaptureFromUser()
    {
        AssignedUserId = null;

        if (AssetStatus is AssetStatus.Used_In_HQ or AssetStatus.Used_In_Store)
        {
            AssetStatus = AssetStatus.In_HQ;
        }
    }

    private void EnsureCanBeAssignedToUser()
    {
        if (AssetStatus == AssetStatus.Disposed)
        {
            throw new AssetStateConflictException("A disposed asset cannot be assigned to a user.");
        }

        if (AssetStatus is not (
            AssetStatus.In_HQ or
            AssetStatus.Used_In_HQ or
            AssetStatus.In_Store or
            AssetStatus.Used_In_Store))
        {
            throw new AssetStateConflictException(
                $"An asset with status '{AssetStatus}' cannot be assigned to a user. " +
                "Only assets at headquarters or in a store can be assigned.");
        }
    }

    public void Checkout(string employeeNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(employeeNumber);

        if (AssetType != AssetType.PDT)
        {
            throw new AssetStateConflictException("Only PDT assets can be checked out.");
        }

        if (AssetStatus != AssetStatus.In_Store)
        {
            throw new AssetStateConflictException("Only an asset located in a store can be checked out.");
        }

        AssetStatus = AssetStatus.Used_In_Store;
        AssignedEmployeeNumber = employeeNumber.Trim();
    }

    public void Return(string employeeNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(employeeNumber);

        if (AssetType != AssetType.PDT)
        {
            throw new AssetStateConflictException("Only PDT assets can be returned.");
        }

        if (AssetStatus != AssetStatus.Used_In_Store)
        {
            throw new AssetStateConflictException("Only an asset currently in use can be returned.");
        }

        if (!string.Equals(AssignedEmployeeNumber, employeeNumber.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new AssetStateConflictException("The asset can only be returned by the employee who checked it out.");
        }

        AssetStatus = AssetStatus.In_Store;
        AssignedEmployeeNumber = null;
    }

    public void SendToHeadquartersForServiceInspection()
    {
        if (AssignedEmployeeNumber is not null)
        {
            throw new InvalidOperationException("The asset must be returned by the store employee before a service case can be opened.");
        }

        if (AssetStatus != AssetStatus.In_Store)
        {
            throw new InvalidOperationException("Only an asset located in a store can be sent to headquarters for service inspection.");
        }

        AssetStatus = AssetStatus.Route_To_HQ;
    }
    public void ReceiveAtHeadquartersForServiceInspection()
    {
    if (AssetStatus != AssetStatus.Route_To_HQ)
    {
        throw new InvalidOperationException("Only an asset being routed to headquarters can be received for service inspection.");
    }

    AssetStatus = AssetStatus.In_HQ;
    }
    public void DispatchToExternalService()
    {
        if (AssetStatus != AssetStatus.In_HQ)
        {
            throw new InvalidOperationException("Only an asset located at headquarters can be sent to external service.");
        }

        AssetStatus = AssetStatus.Route_To_Service;
    }
    public void HandOverToExternalService()
    {
        if (AssetStatus != AssetStatus.In_HQ)
        {
            throw new InvalidOperationException("Only an asset being routed to external service can be handed over to the external service.");
        }

        AssetStatus = AssetStatus.In_Service;
    }
    public void ConfirmReceivedByExternalService()
    {
        if (AssetStatus != AssetStatus.Route_To_Service)
        {
            throw new InvalidOperationException("Only an asset being routed to external service can be marked as received by the external service.");
        }

        AssetStatus = AssetStatus.In_Service;
    }
    public void ReceiveFromExternalService()
    {
        if (AssetStatus != AssetStatus.In_Service)
        {
            throw new InvalidOperationException("Only an asset currently in external service can be received from external service.");
        }

        AssetStatus = AssetStatus.In_HQ;
    }
    public void ReturnFromExternalService()
    {
        if (AssetStatus != AssetStatus.In_Service)
        {
            throw new InvalidOperationException("Only an asset currently in service can be returned from external service.");
        }

        AssetStatus = AssetStatus.In_HQ;
    }

    public void DispatchToStoreAfterService()
    {
        if (AssetStatus != AssetStatus.In_HQ)
        {
            throw new InvalidOperationException("Only an asset located at headquarters can be dispatched to a store after service.");
        }

        AssetStatus = AssetStatus.Route_To_Store;
    }
    public void ReceiveAtStoreAfterService()
{
    if (AssetStatus != AssetStatus.Route_To_Store)
    {
        throw new InvalidOperationException("Only an asset being routed to a store can be received after service.");
    }

    AssetStatus = AssetStatus.In_Store;
}
    private static void ValidateAssetType(AssetType assetType)
    {
        if (assetType == AssetType.Unknown || !Enum.IsDefined(assetType))
        {
            throw new ArgumentOutOfRangeException(nameof(assetType), assetType, "A valid asset type must be specified.");
        }
    }
    private static void ValidateAssetStatus(AssetStatus assetStatus)
    {
        if (assetStatus == AssetStatus.Unknown || !Enum.IsDefined(assetStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(assetStatus), assetStatus, "A valid asset status must be specified.");
        }
    }

    /// <summary>
    /// Updates the operating system data reported by the MDM system.
    /// </summary>
    /// <remarks>
    /// Empty values are ignored, so data missing from the MDM system never clears the stored values.
    /// </remarks>
    /// <returns>True when a value changed.</returns>
    public bool UpdateOperatingSystem(string? operatingSystem, string? operatingSystemVersion)
    {
        var changed = false;

        if (!string.IsNullOrWhiteSpace(operatingSystem)
            && !string.Equals(OperatingSystem, operatingSystem.Trim(), StringComparison.Ordinal))
        {
            OperatingSystem = operatingSystem.Trim();
            changed = true;
        }

        if (!string.IsNullOrWhiteSpace(operatingSystemVersion)
            && !string.Equals(OperatingSystemVersion, operatingSystemVersion.Trim(), StringComparison.Ordinal))
        {
            OperatingSystemVersion = operatingSystemVersion.Trim();
            changed = true;
        }

        return changed;
    }

    /// <summary>
    /// Updates when the device last checked in with the MDM system.
    /// </summary>
    /// <remarks>
    /// An empty value is ignored, so a time missing from the MDM system never clears the stored one.
    /// </remarks>
    /// <param name="lastCheckInTimeUtc">The last check-in time, in UTC.</param>
    /// <returns>True when the value changed.</returns>
    public bool UpdateLastCheckInTime(DateTime? lastCheckInTimeUtc)
    {
        if (lastCheckInTimeUtc is not { } value)
        {
            return false;
        }

        var utc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

        if (LastCheckInTime == utc)
        {
            return false;
        }

        LastCheckInTime = utc;
        return true;
    }

    private static void ValidateOptionalValue(string? value, string parameterName)
    {
        if (value is not null && string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Optional value cannot be empty or whitespace.", parameterName);
        }
    }

    /// <summary>
    /// Updates the editable details of the asset.
    /// </summary>
    /// <remarks>
    /// The user assignment is not changed here: use <see cref="AssignToUser"/> or
    /// <see cref="UnassignFromUser"/>, which also apply the status rules.
    /// </remarks>
    public void UpdateDetails(
            string assetName,
            AssetType assetType,
            AssetStatus assetStatus,
            string manufacturer,
            string model,
            Guid assignedStoreId,
            string? rfidTagId,
            string? macAddress,
            string? wifiMacAddress,
            string? imei,
            string? operatingSystem,
            string? operatingSystemVersion,
            DateOnly? warrantyEndDate
            )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(assetName);
        ArgumentException.ThrowIfNullOrWhiteSpace(manufacturer);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);
        ValidateOptionalValue(macAddress, nameof(macAddress));
        ValidateOptionalValue(rfidTagId, nameof(rfidTagId));
        ValidateOptionalValue(wifiMacAddress, nameof(wifiMacAddress));
        ValidateOptionalValue(imei, nameof(imei));
        ValidateOptionalValue(operatingSystem, nameof(operatingSystem));
        ValidateOptionalValue(operatingSystemVersion, nameof(operatingSystemVersion));
        ValidateAssetStatus(assetStatus);
        ValidateAssetType(assetType);
        if (assignedStoreId == Guid.Empty)
        {
            throw new ArgumentException("Store identifier cannot be empty.", nameof(assignedStoreId));
        }

        var normalizedMacAddress = AssetIdentifierFormat.NormalizeMacAddress(macAddress, nameof(macAddress), "MAC-cím");
        var normalizedWifiMacAddress = AssetIdentifierFormat.NormalizeMacAddress(wifiMacAddress, nameof(wifiMacAddress), "Wi-Fi MAC-cím");
        var normalizedImei = AssetIdentifierFormat.NormalizeImei(imei, nameof(imei));

        AssetName = assetName.Trim();
        AssetType = assetType;
        AssetStatus = assetStatus;
        Manufacturer = manufacturer.Trim();
        Model = model.Trim();

        RfidTagId = rfidTagId?.Trim();
        MacAddress = normalizedMacAddress;
        WiFiMacAddress = normalizedWifiMacAddress;
        Imei = normalizedImei;
        OperatingSystem = operatingSystem?.Trim();
        OperatingSystemVersion = operatingSystemVersion?.Trim();
        AssignedStoreId = assignedStoreId;
        WarrantyEndDate = warrantyEndDate;
    }
    /// <summary>
    /// Sets the catalog model of the asset and copies the manufacturer and model names from it.
    /// </summary>
    /// <remarks>The <see cref="AssetModel.Manufacturer"/> navigation must be loaded.</remarks>
    /// <exception cref="ArgumentException">The model belongs to another asset category.</exception>
    public void ApplyModel(AssetModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(model.Manufacturer, nameof(model));

        if (model.AssetType != AssetType)
        {
            throw new ArgumentException(
                $"The model belongs to the {model.AssetType} category, but the asset is a {AssetType}.",
                nameof(model));
        }

        AssetModelId = model.Id;
        Manufacturer = model.Manufacturer.Name;
        Model = model.Name;
    }

    public void AssignVendor(Guid vendorId)
    {
        if (vendorId == Guid.Empty)
        {
            throw new ArgumentException("Vendor identifier cannot be empty.", nameof(vendorId));
        }

        AssignedVendorId = vendorId;
    }

    public void RemoveVendor()
    {
        AssignedVendorId = null;
    }
    /// <summary>
    /// Marks the asset as disposed.
    /// </summary>
    /// <remarks>
    /// Assets located in a store, at headquarters, or at an external
    /// service provider can be disposed.
    /// An asset may remain at the external service provider for donor parts.
    /// The asset must be returned from employee use and unassigned
    /// from its application user before disposal.
    /// Store and vendor assignments are preserved.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// The asset is already disposed, is still assigned to a user,
    /// or its current status does not allow disposal.
    /// </exception>
    public void Dispose()
    {
        if (AssetStatus == AssetStatus.Disposed)
        {
            throw new InvalidOperationException("The asset has already been disposed.");
        }

        if (AssignedEmployeeNumber is not null)
        {
            throw new InvalidOperationException("The asset must be returned by the employee before it can be disposed.");
        }

        if (AssignedUserId.HasValue)
        {
            throw new InvalidOperationException("The asset must be unassigned from its user before it can be disposed.");
        }

        if (AssetStatus is not (
            AssetStatus.In_Store or
            AssetStatus.In_HQ or
            AssetStatus.In_Service))
        {
            throw new InvalidOperationException("Only an asset located in a store, at headquarters, or at an external service provider can be disposed.");
        }

        AssetStatus = AssetStatus.Disposed;
    }
}
