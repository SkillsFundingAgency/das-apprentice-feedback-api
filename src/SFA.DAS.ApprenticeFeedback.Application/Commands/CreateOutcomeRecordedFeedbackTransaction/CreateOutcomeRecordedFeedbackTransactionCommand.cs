using MediatR;

namespace SFA.DAS.ApprenticeFeedback.Application.Commands.CreateOutcomeRecordedFeedbackTransaction
{
    public class CreateOutcomeRecordedFeedbackTransactionCommand : IRequest
    {
        public long ApprenticeshipId { get; set; }
    }
}
