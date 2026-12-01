package main

import (
	"context"
	"database/sql"
	"fmt"
	"math/rand/v2"

	"github.com/heroiclabs/nakama-common/api"
	"github.com/heroiclabs/nakama-common/runtime"
)

var prefixes = []string{
	"Brave", "Swift", "Clever", "Mighty", "Silent", "Lucky", "Fuzzy", "Cosmic",
	"Rapid", "Gentle", "Wild", "Sunny", "Frosty", "Crimson", "Golden", "Nimble",
	"Jolly", "Mystic", "Rusty", "Stormy", "Tiny", "Bold", "Sleepy",
}

var suffixes = []string{
	"Falcon", "Otter", "Badger", "Comet", "Panda", "Walrus", "Tiger", "Lynx",
	"Pickle", "Rocket", "Wizard", "Goblin", "Pigeon", "Dragon", "Biscuit", "Robot",
	"Narwhal", "Penguin", "Koala", "Ferret", "Yeti", "Gecko", "Moose", "Phoenix",
}

const (
	usernameSuffixMin  = 100000
	usernameSuffixSpan = 900000
	usernameMaxTries   = 10
)

func randomUsername() string {
	return fmt.Sprintf("%s%s%d",
		prefixes[rand.IntN(len(prefixes))],
		suffixes[rand.IntN(len(suffixes))],
		rand.IntN(usernameSuffixSpan)+usernameSuffixMin,
	)
}

func uniqueUsername(ctx context.Context, logger runtime.Logger, nk runtime.NakamaModule) string {
	candidate := randomUsername()
	for i := 0; i < usernameMaxTries; i++ {
		users, err := nk.UsersGetUsername(ctx, []string{candidate})
		if err != nil {
			logger.Warn("username lookup failed, using %q unchecked: %v", candidate, err)
			return candidate
		}
		if len(users) == 0 {
			return candidate
		}
		logger.Info("generated username %q already taken, retrying", candidate)
		candidate = randomUsername()
	}
	logger.Warn("no free username after %d tries, using %q unchecked", usernameMaxTries, candidate)
	return candidate
}

func registerUsernames(initializer runtime.Initializer) error {
	type (
		ctxT = context.Context
		logT = runtime.Logger
		nkT  = runtime.NakamaModule
	)

	hooks := []error{
		initializer.RegisterBeforeAuthenticateDevice(func(ctx ctxT, logger logT, _ *sql.DB, nk nkT, in *api.AuthenticateDeviceRequest) (*api.AuthenticateDeviceRequest, error) {
			in.Username = uniqueUsername(ctx, logger, nk)
			return in, nil
		}),
		initializer.RegisterBeforeAuthenticateEmail(func(ctx ctxT, logger logT, _ *sql.DB, nk nkT, in *api.AuthenticateEmailRequest) (*api.AuthenticateEmailRequest, error) {
			in.Username = uniqueUsername(ctx, logger, nk)
			return in, nil
		}),
		initializer.RegisterBeforeAuthenticateCustom(func(ctx ctxT, logger logT, _ *sql.DB, nk nkT, in *api.AuthenticateCustomRequest) (*api.AuthenticateCustomRequest, error) {
			in.Username = uniqueUsername(ctx, logger, nk)
			return in, nil
		}),
		initializer.RegisterBeforeAuthenticateApple(func(ctx ctxT, logger logT, _ *sql.DB, nk nkT, in *api.AuthenticateAppleRequest) (*api.AuthenticateAppleRequest, error) {
			in.Username = uniqueUsername(ctx, logger, nk)
			return in, nil
		}),
		initializer.RegisterBeforeAuthenticateGoogle(func(ctx ctxT, logger logT, _ *sql.DB, nk nkT, in *api.AuthenticateGoogleRequest) (*api.AuthenticateGoogleRequest, error) {
			in.Username = uniqueUsername(ctx, logger, nk)
			return in, nil
		}),
		initializer.RegisterBeforeAuthenticateFacebook(func(ctx ctxT, logger logT, _ *sql.DB, nk nkT, in *api.AuthenticateFacebookRequest) (*api.AuthenticateFacebookRequest, error) {
			in.Username = uniqueUsername(ctx, logger, nk)
			return in, nil
		}),
		initializer.RegisterBeforeAuthenticateSteam(func(ctx ctxT, logger logT, _ *sql.DB, nk nkT, in *api.AuthenticateSteamRequest) (*api.AuthenticateSteamRequest, error) {
			in.Username = uniqueUsername(ctx, logger, nk)
			return in, nil
		}),
		initializer.RegisterBeforeAuthenticateGameCenter(func(ctx ctxT, logger logT, _ *sql.DB, nk nkT, in *api.AuthenticateGameCenterRequest) (*api.AuthenticateGameCenterRequest, error) {
			in.Username = uniqueUsername(ctx, logger, nk)
			return in, nil
		}),
	}
	for _, err := range hooks {
		if err != nil {
			return err
		}
	}
	return nil
}
