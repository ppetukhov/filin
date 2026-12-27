using Filin;

using LibraryLoans.ReadModels;

namespace LibraryLoans.Projectors;

[ChainedProjector("RenewLoanStateProjector")]
[ChainStage(1, typeof(CopyLoanStateProjector), nameof(RenewLoanState.Copy))]
[ChainStageTag(1, "copy")]
[ChainStage(2, typeof(MemberStatusStateProjector), nameof(RenewLoanState.Member))]
[ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyLoanState.BorrowerId))]
[ChainStage(3, typeof(ReserveBookStateProjector), nameof(RenewLoanState.Book))]
[ChainStageTag(3, "book", FromStage = 1, FromState = nameof(CopyLoanState.BookId))]
sealed partial class RenewLoanStateProjector : IChainedProjector<RenewLoanState>;
