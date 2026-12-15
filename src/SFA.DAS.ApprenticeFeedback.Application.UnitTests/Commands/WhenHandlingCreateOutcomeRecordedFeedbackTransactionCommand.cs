using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using SFA.DAS.ApprenticeFeedback.Application.Commands.CreateOutcomeRecordedFeedbackTransaction;
using SFA.DAS.ApprenticeFeedback.Domain.Configuration;
using SFA.DAS.ApprenticeFeedback.Domain.Entities;
using SFA.DAS.ApprenticeFeedback.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SFA.DAS.ApprenticeFeedback.Application.UnitTests.Commands
{
    public class WhenHandlingCreateOutcomeRecordedFeedbackTransactionCommand
    {
        private const string TemplateName = "Outcome";
        private const long ApprenticeshipId = 123;

        private Mock<IApprenticeFeedbackTargetContext> _targetContext;
        private Mock<IFeedbackTransactionContext> _transactionContext;
        private Mock<IDateTimeHelper> _dateTimeHelper;
        private DateTime _now;
        private Guid _targetId;

        private CreateOutcomeRecordedFeedbackTransactionCommandHandler CreateSut(string outcomeTemplate, params NotificationTemplate[] templates)
        {
            _targetContext = new Mock<IApprenticeFeedbackTargetContext>();
            _transactionContext = new Mock<IFeedbackTransactionContext>();
            _dateTimeHelper = new Mock<IDateTimeHelper>();
            _now = DateTime.UtcNow;
            _targetId = Guid.NewGuid();
            _dateTimeHelper.Setup(x => x.Now).Returns(_now);

            var settings = new ApplicationSettings
            {
                ApprenticeshipOutcomeTemplateName = outcomeTemplate,
                NotificationTemplates = new List<NotificationTemplate>(templates)
            };
            return new CreateOutcomeRecordedFeedbackTransactionCommandHandler(
                _targetContext.Object, _transactionContext.Object, _dateTimeHelper.Object, settings,
                Mock.Of<ILogger<CreateOutcomeRecordedFeedbackTransactionCommandHandler>>());
        }

        private CreateOutcomeRecordedFeedbackTransactionCommandHandler CreateValidSut() =>
            CreateSut(TemplateName, new NotificationTemplate { TemplateName = TemplateName, TemplateId = Guid.NewGuid() });

        private static CreateOutcomeRecordedFeedbackTransactionCommand Command() =>
            new CreateOutcomeRecordedFeedbackTransactionCommand { ApprenticeshipId = ApprenticeshipId };

        [Test]
        public async Task And_TargetNotFound_Then_DoesNotCreateTransaction()
        {
            var sut = CreateValidSut();
            _targetContext.Setup(x => x.FindByApprenticeshipId(ApprenticeshipId)).ReturnsAsync((ApprenticeFeedbackTarget)null);

            await sut.Handle(Command(), CancellationToken.None);

            _transactionContext.Verify(x => x.AddFeedbackTransaction(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<DateTime?>()), Times.Never);
        }

        [Test]
        public async Task And_TransactionExists_Then_DoesNotCreateTransaction()
        {
            var sut = CreateValidSut();
            _targetContext.Setup(x => x.FindByApprenticeshipId(ApprenticeshipId)).ReturnsAsync(new ApprenticeFeedbackTarget { Id = _targetId });
            _transactionContext.Setup(x => x.HasTransaction(_targetId, TemplateName)).ReturnsAsync(true);

            await sut.Handle(Command(), CancellationToken.None);

            _transactionContext.Verify(x => x.AddFeedbackTransaction(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<DateTime?>()), Times.Never);
        }

        [Test]
        public async Task And_NoExistingTransaction_Then_CreateTransactionWithConfiguredTemplate()
        {
            var sut = CreateValidSut();
            _targetContext.Setup(x => x.FindByApprenticeshipId(ApprenticeshipId)).ReturnsAsync(new ApprenticeFeedbackTarget { Id = _targetId });
            _transactionContext.Setup(x => x.HasTransaction(_targetId, TemplateName)).ReturnsAsync(false);

            await sut.Handle(Command(), CancellationToken.None);

            _transactionContext.Verify(x => x.AddFeedbackTransaction(_targetId, TemplateName, _now, _now), Times.Once);
        }

        [Test]
        public void And_RepositoryThrows_Then_ExceptionIsRethrown()
        {
            var sut = CreateValidSut();
            _targetContext.Setup(x => x.FindByApprenticeshipId(ApprenticeshipId)).ThrowsAsync(new InvalidOperationException("boom"));

            Func<Task> act = () => sut.Handle(Command(), CancellationToken.None);

            act.Should().ThrowAsync<InvalidOperationException>().GetAwaiter().GetResult();
        }

        [TestCase(null)]
        [TestCase("")]
        public async Task And_OutcomeTemplateNameMissing_Then_Throws(string name)
        {
            // Arrange
            var _sut = CreateSut(name, new NotificationTemplate
            {
                TemplateName = TemplateName,
                TemplateId = Guid.NewGuid()
            });

            _targetContext
                .Setup(x => x.FindByApprenticeshipId(ApprenticeshipId))
                .ReturnsAsync(new ApprenticeFeedbackTarget { Id = _targetId });

            // Act
            Func<Task> act = () => _sut.Handle(Command(), CancellationToken.None);

            // Assert
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("ApprenticeshipOutcomeTemplateName is not configured");

            _targetContext.Verify(
                x => x.FindByApprenticeshipId(ApprenticeshipId),
                Times.Once);
        }
    }
}
