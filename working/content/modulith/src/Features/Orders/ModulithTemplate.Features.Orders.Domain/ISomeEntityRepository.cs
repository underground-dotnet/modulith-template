using ModulithTemplate.Features.Orders.Domain.Entities;
using ModulithTemplate.SharedKernel.Domain;

namespace ModulithTemplate.Features.Orders.Domain;

/// <summary>Where the Orders commands find, add and remove <see cref="SomeEntity"/> aggregates.</summary>
/// <remarks>A lookup a command needs beyond the id, such as <c>IsNameTakenAsync</c>, is declared here.</remarks>
public interface ISomeEntityRepository : IRepository<SomeEntity, Guid>;
