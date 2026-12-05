namespace BikeRental.ReadModels;

/// <summary>
/// Represents the operational status of a bike.
/// </summary>
public enum BikeStatus
{
    /// <summary>Status is uninitialized or unknown.</summary>
    Unknown = 0,

    /// <summary>Bike is available for rental or repair.</summary>
    Available = 1,

    /// <summary>Bike is currently rented by a member.</summary>
    Rented = 2,

    /// <summary>Bike is currently under repair.</summary>
    InRepair = 3
}
