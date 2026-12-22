using Filin;

using OptInToken.ReadModels;

namespace OptInToken.UseCases;

/// <summary>
/// Query to retrieve all opt-in registrations in the system.
/// </summary>
public sealed partial record GetAllOptIns : IQuery<OptInsView>;
