package main

import (
	"context"
	"database/sql"
	"encoding/json"
	"github.com/gofrs/uuid/v5"
	"github.com/golang-jwt/jwt/v5"
	"github.com/heroiclabs/nakama-common/runtime"
	"time"
)

type photonAuthResponse struct {
	ResultCode int    `json:"ResultCode"`
	Message    string `json:"Message,omitempty"`
	UserId     string `json:"UserId,omitempty"`
}

type SessionTokenClaims struct {
	TokenId   string            `json:"tid,omitempty"`
	UserId    string            `json:"uid,omitempty"`
	Username  string            `json:"usn,omitempty"`
	Vars      map[string]string `json:"vrs,omitempty"`
	ExpiresAt int64             `json:"exp,omitempty"`
	IssuedAt  int64             `json:"iat,omitempty"`
}

var CachedConfig runtime.Config

func registerAuth(initializer runtime.Initializer) error {
	var err error
	CachedConfig, err = initializer.GetConfig()
	if err != nil {
		return err
	}
	return initializer.RegisterRpc("photon_auth", photonAuth)
}

func photonAuth(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, payload string) (string, error) {
	params, _ := ctx.Value(runtime.RUNTIME_CTX_QUERY_PARAMS).(map[string][]string)
	paramKeys := make([]string, 0, len(params))
	for k := range params {
		paramKeys = append(paramKeys, k)
	}
	logger.Info("photon_auth: called, query params=%v, payload length=%d", paramKeys, len(payload))

	token := ""
	if values := params["token"]; len(values) > 0 {
		token = values[0]
	}
	logger.Info("photon_auth: token length=%d", len(token))

	if token == "" {
		return photonReply(photonAuthResponse{ResultCode: 2, Message: "token is required"})
	}

	_, username, _, _, _, _, ok := parseToken([]byte(CachedConfig.GetSession().GetEncryptionKey()), token, logger)
	if !ok {
		logger.Warn("photon_auth: rejected, failed to parse token")
		return photonReply(photonAuthResponse{ResultCode: 2, Message: "failed to parse token"})
	}

	logger.Info("photon_auth: success, username=%s", username)
	return photonReply(photonAuthResponse{ResultCode: 1, UserId: username})
}

func photonReply(r photonAuthResponse) (string, error) {
	b, err := json.Marshal(r)
	if err != nil {
		return "", err
	}
	return string(b), nil
}

func (s *SessionTokenClaims) GetExpirationTime() (*jwt.NumericDate, error) {
	return jwt.NewNumericDate(time.Unix(s.ExpiresAt, 0)), nil
}
func (s *SessionTokenClaims) GetNotBefore() (*jwt.NumericDate, error) {
	return nil, nil
}
func (s *SessionTokenClaims) GetIssuedAt() (*jwt.NumericDate, error) {
	return jwt.NewNumericDate(time.Unix(s.IssuedAt, 0)), nil
}
func (s *SessionTokenClaims) GetAudience() (jwt.ClaimStrings, error) {
	return []string{}, nil
}
func (s *SessionTokenClaims) GetIssuer() (string, error) {
	return "", nil
}
func (s *SessionTokenClaims) GetSubject() (string, error) {
	return "", nil
}

func parseToken(hmacSecretByte []byte, tokenString string, logger runtime.Logger) (userID uuid.UUID, username string, vars map[string]string, exp int64, tokenId string, issuedAt int64, ok bool) {
	jwtToken, err := jwt.ParseWithClaims(tokenString, &SessionTokenClaims{}, func(token *jwt.Token) (interface{}, error) {
		return hmacSecretByte, nil
	}, jwt.WithExpirationRequired(), jwt.WithValidMethods([]string{"HS256"}))
	if err != nil {
		logger.Info("failed step 1: %v", err)
		return
	}
	claims, claimsOK := jwtToken.Claims.(*SessionTokenClaims)
	if !claimsOK || !jwtToken.Valid {
		logger.Info("failed step 2")
		return
	}
	userID, err = uuid.FromString(claims.UserId)
	if err != nil {
		logger.Info("failed step 3")
		return
	}
	return userID, claims.Username, claims.Vars, claims.ExpiresAt, claims.TokenId, claims.IssuedAt, true
}
