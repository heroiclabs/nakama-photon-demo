using System;
using Nakama;
using NakamaFriends;
using TMPro;
using UnityEngine;

public class FriendEntry : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text mutualStatusText;
    [SerializeField] private GameObject friendButton;
    [SerializeField] private GameObject unfriendButton;
    [SerializeField] private GameObject joinGameButton;
    [SerializeField] private TMP_Text friendButtonText;

    private FriendsList _friendsList;
    private IApiFriend _friend;
    private string _sessionName;
    private string _status = string.Empty;

    private const string InGamePrefix = "In Game:";

    public void Init(FriendsList friendsList, IApiFriend friend)
    {
        _friendsList = friendsList;
        _friend = friend;

        nameText.text = _friend.User.Username;
        statusText.text = ((FriendsList.FriendState)_friend.State).ToString();
        friendButton.SetActive(_friend.State == (int)FriendsList.FriendState.InviteReceived);
    }

    public async void FriendButtonClicked()
    {
        try
        {
            var friendsToAdd = new[] { _friend.User.Username };
            var session = NakamaSingleton.Instance.Session;
            await NakamaSingleton.Instance.Client.AddFriendsAsync(session, null, friendsToAdd);
            _ = _friendsList.UpdateFriendsList();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    public async void UnfriendButtonClicked()
    {
        try
        {
            var session = NakamaSingleton.Instance.Session;
            await NakamaSingleton.Instance.Client.DeleteFriendsAsync(session, new[] { _friend.User.Id });
            await _friendsList.UpdateFriendsList();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    public void RefreshJoinButton()
    {
        // Only "In Game" entries depend on local state. Skipping the rest also avoids
        // writing "Offline" onto entries that never had a presence status (e.g. pending invites).
        if (_status.StartsWith(InGamePrefix))
        {
            SetStatus(_status);
        }
    }

    public void SetStatus(string newStatus)
    {
        _status = newStatus ?? string.Empty;
        joinGameButton.SetActive(false);
        _sessionName = string.Empty;

        if (string.IsNullOrEmpty(_status))
        {
            mutualStatusText.text = "Offline";
            return;
        }

        if (_status.StartsWith(InGamePrefix))
        {
            if (_friendsList.gameMenu._runnerInstance == null)
            {
                _sessionName = _status.Substring(InGamePrefix.Length);
                joinGameButton.SetActive(true);
            }

            mutualStatusText.text = "In Game";
            return;
        }

        mutualStatusText.text = _status;
    }

    public async void JoinButtonClicked()
    {
        try
        {
            await _friendsList.JoinGame(_sessionName);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }
}
