using ModulithTemplate.Features.Payments.Domain.Entities;
using ModulithTemplate.SharedKernel.Domain;

namespace ModulithTemplate.Features.Payments.Domain;

/// <summary>Where the Payments commands find, add and remove <see cref="Payment"/> aggregates.</summary>
public interface IPaymentRepository : IRepository<Payment, Guid>;
