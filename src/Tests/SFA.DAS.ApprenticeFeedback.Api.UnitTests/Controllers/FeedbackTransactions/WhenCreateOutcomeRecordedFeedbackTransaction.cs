using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using SFA.DAS.ApprenticeFeedback.Api.Controllers;
using SFA.DAS.ApprenticeFeedback.Api.TaskQueue;
using SFA.DAS.ApprenticeFeedback.Application.Commands.CreateOutcomeRecordedFeedbackTransaction;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SFA.DAS.ApprenticeFeedback.Api.UnitTests.Controllers.FeedbackTransaction
{
    public class WhenCreateOutcomeRecordedFeedbackTransaction
    {
        private FeedbackTransactionController _sut;
        private Mock<IMediator> _mediator;

        [SetUp]
        public void Setup()
        {
            _mediator = new Mock<IMediator>();
            _sut = new FeedbackTransactionController(_mediator.Object, Mock.Of<IBackgroundTaskQueue>(), Mock.Of<ILogger<FeedbackTransactionController>>());
        }

        [Test]
        public async Task And_CommandIsSuccessful_Then_ReturnNoContent()
        {
            var result = await _sut.CreateOutcomeRecordedFeedbackTransaction(new CreateOutcomeRecordedFeedbackTransactionCommand { ApprenticeshipId = 1 });
            result.Should().BeOfType<NoContentResult>();
        }

        [Test]
        public async Task And_ConfigInvalid_Then_ReturnInternalServerError()
        {
            // Arrange
            var command = new CreateOutcomeRecordedFeedbackTransactionCommand
            {
                ApprenticeshipId = 1
            };

            _mediator
                .Setup(s => s.Send(command, It.IsAny<CancellationToken>()))
                .Returns(Task.FromException(
                    new InvalidOperationException("ApprenticeshipOutcomeTemplateName is not configured")));

            // Act
            var result = await _sut.CreateOutcomeRecordedFeedbackTransaction(command);

            // Assert
            result.Should().BeOfType<ObjectResult>()
                .Which.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        }
    }
}
