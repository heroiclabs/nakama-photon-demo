package main

import (
	"context"
	"database/sql"

	"github.com/heroiclabs/nakama-common/api"
	"github.com/heroiclabs/nakama-common/runtime"
)

const friendRemovedCode = 100

func InitModule(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, initializer runtime.Initializer) error {
	if err := registerUsernames(initializer); err != nil {
		return err
	}
	logger.Info("Random usernames loaded.")
	if err := initializer.RegisterAfterDeleteFriends(afterDeleteFriends); err != nil {
		return err
	}
	logger.Info("Friends module loaded.")
	if err := registerLeaderboard(ctx, logger, nk, initializer); err != nil {
		return err
	}
	logger.Info("Leaderboard module loaded.")
	if err := registerAuth(initializer); err != nil {
		return err
	}
	logger.Info("Photon auth RPC loaded.")

	if err := initializer.RegisterBeforeUpdateAccount(func(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, in *api.UpdateAccountRequest) (*api.UpdateAccountRequest, error) {
		return nil, runtime.NewError("account updates are disabled", 7) // 7 = PERMISSION_DENIED
	}); err != nil {
		return err
	}

	return nil
}

func afterDeleteFriends(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, in *api.DeleteFriendsRequest) error {
	userID, _ := ctx.Value(runtime.RUNTIME_CTX_USER_ID).(string)

	for _, id := range in.GetIds() {
		content := map[string]interface{}{"userId": userID}
		if err := nk.NotificationSend(ctx, id, "Friend Removed", content, friendRemovedCode, "", false); err != nil {
			logger.Warn("Could not notify %s: %v", id, err)
		}
	}
	return nil
}
