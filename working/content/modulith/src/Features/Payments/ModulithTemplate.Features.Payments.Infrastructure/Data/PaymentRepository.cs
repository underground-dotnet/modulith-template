using ModulithTemplate.Features.Payments.Domain;
using ModulithTemplate.Features.Payments.Domain.Entities;
using ModulithTemplate.SharedKernel.Infrastructure;

namespace ModulithTemplate.Features.Payments.Infrastructure.Data;

/// <inheritdoc cref="IPaymentRepository" />
internal sealed class PaymentRepository(PaymentsContext dbContext)
    : FeatureRepository<PaymentsContext, Payment, Guid>(dbContext), IPaymentRepository;
