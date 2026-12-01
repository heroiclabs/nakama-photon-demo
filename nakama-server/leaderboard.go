package main

import (
	"context"
	"database/sql"

	"github.com/heroiclabs/nakama-common/api"
	"github.com/heroiclabs/nakama-common/runtime"
)

const (
	platformerBoard = "platformer_times"
	minPlausibleMs  = 3000 // Faster than this is not reachable, so reject it.
)

func registerLeaderboard(ctx context.Context, logger runtime.Logger, nk runtime.NakamaModule, initializer runtime.Initializer) error {
	if err := nk.LeaderboardCreate(ctx, platformerBoard, false, "asc", "best", "", nil, true); err != nil {
		logger.Warn("LeaderboardCreate: %v", err) // Also fires on restarts if it already exists.
	}
	return initializer.RegisterBeforeWriteLeaderboardRecord(beforeWriteLeaderboardRecord)
}

func beforeWriteLeaderboardRecord(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, in *api.WriteLeaderboardRecordRequest) (*api.WriteLeaderboardRecordRequest, error) {
	if in.GetLeaderboardId() != platformerBoard {
		return in, nil
	}
	if in.GetRecord().GetScore() < minPlausibleMs {
		return nil, runtime.NewError("time not plausible", 3)
	}
	in.GetRecord().Operator = api.Operator_BEST // Make sure that players can't change the operator in their request.
	return in, nil
}
