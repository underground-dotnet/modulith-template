using ModulithTemplate.Features.Orders.Domain;
using ModulithTemplate.Features.Orders.Domain.Entities;
using ModulithTemplate.SharedKernel.Infrastructure;

namespace ModulithTemplate.Features.Orders.Infrastructure.Data;

/// <inheritdoc cref="ISomeEntityRepository" />
internal sealed class SomeEntityRepository(OrdersContext dbContext)
    : FeatureRepository<OrdersContext, SomeEntity, Guid>(dbContext), ISomeEntityRepository;
